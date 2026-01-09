using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace HospitalManagement.Infrastructure.Services
{
    /// <summary>
    /// Authentication service implementation using the scaffolded LoginTable.
    /// 
    /// WHY: Replaces ASP.NET Identity-based AuthService to use the existing LoginTable 
    /// from the scaffolded database instead of Identity tables.
    /// 
    /// WHAT: Implements IAuthService interface from Application layer using:
    /// - LoginTable for user credentials and type
    /// - Patient/Doctor tables for user profile data
    /// - JWT tokens for stateless authentication
    /// 
    /// HOW: 
    /// - Login: Validates credentials against LoginTable, generates JWT token
    /// - Register: Creates LoginTable entry and associated Patient record
    /// - RefreshToken: Validates and regenerates JWT tokens
    /// 
    /// WHERE: Infrastructure layer - Services folder
    /// 
    /// NOTE: The existing database stores passwords in plain text (not hashed).
    /// For production, consider adding password hashing.
    /// </summary>
    public class LoginTableAuthService : IAuthService
    {
        private readonly HospitalDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IPatientService _patientService;

        // In-memory storage for refresh tokens (in production, use database or cache)
        private static readonly Dictionary<string, (string RefreshToken, DateTime Expiry, int LoginId)> _refreshTokens = new();

        public LoginTableAuthService(
            HospitalDbContext context,
            IConfiguration configuration,
            IPatientService patientService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _patientService = patientService ?? throw new ArgumentNullException(nameof(patientService));
        }

        /// <inheritdoc/>
        public async Task<LoginResponseDto> LoginAsync(LoginDto loginDto)
        {
            if (loginDto == null)
                throw new ArgumentNullException(nameof(loginDto));

            // Find user in LoginTable by email
            var loginEntry = await _context.LoginTables
                .FirstOrDefaultAsync(l => l.Email == loginDto.Email);

            if (loginEntry == null)
                throw new InvalidOperationException("User not found");

            // Validate password (note: database stores plain text passwords)
            if (loginEntry.Password != loginDto.Password)
                throw new InvalidOperationException("Invalid password");

            // Get user details based on type
            var (name, userId) = await GetUserDetailsAsync(loginEntry);

            // Generate tokens
            var jwtToken = CreateJwtToken(loginEntry, name, userId);
            var refreshToken = GenerateRefreshToken();

            // Store refresh token
            var refreshExpiry = DateTime.Now.AddDays(
                Convert.ToDouble(_configuration["JwtSettings:RefreshTokenDurationInDays"] ?? "7"));
            _refreshTokens[loginEntry.Email] = (refreshToken, refreshExpiry, loginEntry.LoginID);

            return new LoginResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(jwtToken),
                RefreshToken = refreshToken,
                UserId = userId,
                UserType = loginEntry.Type,
                Name = name,
                Email = loginEntry.Email
            };
        }

        /// <inheritdoc/>
        public async Task<bool> RegisterAsync(RegisterDto registerDto)
        {
            if (registerDto == null)
                throw new ArgumentNullException(nameof(registerDto));

            if (registerDto.Password != registerDto.ConfirmPassword)
                throw new InvalidOperationException("Password and confirm password do not match");

            // Check if email already exists
            var existingUser = await _context.LoginTables
                .FirstOrDefaultAsync(l => l.Email == registerDto.Email);

            if (existingUser != null)
                throw new InvalidOperationException($"User with email {registerDto.Email} already exists");

            // Parse birth date
            if (!DateTime.TryParse(registerDto.BirthDate, out var birthDate))
                throw new InvalidOperationException("Invalid birth date format");

            // Parse gender
            var gender = registerDto.Gender.FirstOrDefault();
            if (gender != 'M' && gender != 'F')
                throw new InvalidOperationException("Invalid gender. Must be 'M' or 'F'");

            // Get next LoginID (in production, this should be handled by database auto-increment or sequence)
            var maxLoginId = await _context.LoginTables.MaxAsync(l => (int?)l.LoginID) ?? 0;
            var newLoginId = maxLoginId + 1;

            // Create LoginTable entry first
            var loginEntry = new LoginTable
            {
                //LoginID = newLoginId,
                Email = registerDto.Email,
                Password = registerDto.Password, // Note: storing plain text as per existing DB design
                Type = 1 // Patient
            };

            _context.LoginTables.Add(loginEntry);
            await _context.SaveChangesAsync();

            // Create Patient record linked to LoginTable
            var patient = new Patient
            {
                PatientID = newLoginId, // PatientID matches LoginID (FK relationship)
                Name = registerDto.Name,
                Phone = registerDto.Phone,
                Address = registerDto.Address,
                BirthDate = DateOnly.FromDateTime(birthDate),
                Gender = gender.ToString()
            };

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();

            return true;
        }

        /// <inheritdoc/>
        public async Task<LoginResponseDto> RefreshTokenAsync(TokenRefreshDto tokenDto)
        {
            if (tokenDto == null)
                throw new ArgumentNullException(nameof(tokenDto));

            var principal = GetPrincipalFromExpiredToken(tokenDto.Token);
            if (principal == null)
                throw new SecurityTokenException("Invalid token");

            var email = principal.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrEmpty(email))
                throw new SecurityTokenException("Invalid token");

            // Validate refresh token
            if (!_refreshTokens.TryGetValue(email, out var storedToken) ||
                storedToken.RefreshToken != tokenDto.RefreshToken ||
                storedToken.Expiry <= DateTime.Now)
            {
                throw new SecurityTokenException("Invalid token or refresh token");
            }

            // Get login entry
            var loginEntry = await _context.LoginTables
                .FirstOrDefaultAsync(l => l.Email == email);

            if (loginEntry == null)
                throw new SecurityTokenException("User not found");

            // Get user details
            var (name, userId) = await GetUserDetailsAsync(loginEntry);

            // Generate new tokens
            var jwtToken = CreateJwtToken(loginEntry, name, userId);
            var refreshToken = GenerateRefreshToken();

            // Update stored refresh token
            var refreshExpiry = DateTime.Now.AddDays(
                Convert.ToDouble(_configuration["JwtSettings:RefreshTokenDurationInDays"] ?? "7"));
            _refreshTokens[email] = (refreshToken, refreshExpiry, loginEntry.LoginID);

            return new LoginResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(jwtToken),
                RefreshToken = refreshToken,
                UserId = userId,
                UserType = loginEntry.Type,
                Name = name,
                Email = loginEntry.Email
            };
        }

        /// <inheritdoc/>
        public async Task<bool> EmailExistsAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email cannot be null or empty", nameof(email));

            return await _context.LoginTables.AnyAsync(l => l.Email == email);
        }

        /// <inheritdoc/>
        public async Task<int> GetUserTypeAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email cannot be null or empty", nameof(email));

            var loginEntry = await _context.LoginTables
                .FirstOrDefaultAsync(l => l.Email == email);

            return loginEntry?.Type ?? 0;
        }

        /// <summary>
        /// Gets user details (name and entity ID) based on user type
        /// </summary>
        private async Task<(string Name, int UserId)> GetUserDetailsAsync(LoginTable loginEntry)
        {
            switch (loginEntry.Type)
            {
                case 1: // Patient
                    var patient = await _context.Patients
                        .FirstOrDefaultAsync(p => p.PatientID == loginEntry.LoginID);
                    return (patient?.Name ?? "Patient", loginEntry.LoginID);

                case 2: // Doctor
                    var doctor = await _context.Doctors
                        .FirstOrDefaultAsync(d => d.DoctorID == loginEntry.LoginID);
                    return (doctor?.Name ?? "Doctor", loginEntry.LoginID);

                case 3: // Admin
                    return ("Administrator", loginEntry.LoginID);

                default:
                    return ("User", loginEntry.LoginID);
            }
        }

        /// <summary>
        /// Creates a JWT token for the authenticated user
        /// </summary>
        private JwtSecurityToken CreateJwtToken(LoginTable loginEntry, string name, int userId)
        {
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, loginEntry.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, loginEntry.Email),
                new Claim("uid", loginEntry.LoginID.ToString()),
                new Claim("user_type", loginEntry.Type.ToString()),
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Email, loginEntry.Email)
            };

            // Add role claim based on user type
            var role = loginEntry.Type switch
            {
                1 => "Patient",
                2 => "Doctor",
                3 => "Admin",
                _ => "User"
            };
            claims.Add(new Claim(ClaimTypes.Role, role));

            // Add entity-specific claims
            switch (loginEntry.Type)
            {
                case 1:
                    claims.Add(new Claim("patient_id", userId.ToString()));
                    break;
                case 2:
                    claims.Add(new Claim("doctor_id", userId.ToString()));
                    break;
                case 3:
                    claims.Add(new Claim("staff_id", userId.ToString()));
                    break;
            }

            var secret = _configuration["JwtSettings:Secret"];
            if (string.IsNullOrEmpty(secret))
                throw new InvalidOperationException("JWT Secret is not configured");

            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);

            var jwtSecurityToken = new JwtSecurityToken(
                issuer: _configuration["JwtSettings:Issuer"],
                audience: _configuration["JwtSettings:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(
                    Convert.ToDouble(_configuration["JwtSettings:DurationInMinutes"] ?? "60")),
                signingCredentials: signingCredentials);

            return jwtSecurityToken;
        }

        /// <summary>
        /// Generates a cryptographically secure refresh token
        /// </summary>
        private static string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        /// <summary>
        /// Extracts claims from an expired JWT token
        /// </summary>
        private ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
        {
            var secret = _configuration["JwtSettings:Secret"];
            if (string.IsNullOrEmpty(secret))
                return null;

            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = false
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out var securityToken);

            if (securityToken is not JwtSecurityToken jwtSecurityToken ||
                !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                throw new SecurityTokenException("Invalid token");
            }

            return principal;
        }
    }
}

