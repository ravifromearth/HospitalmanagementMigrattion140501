using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Services
{
    /// <summary>
    /// Implementation of the Auth service
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly IPatientService _patientService;
        private readonly IDoctorService _doctorService;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration,
            IPatientService patientService,
            IDoctorService doctorService)
        {
            _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
            _roleManager = roleManager ?? throw new ArgumentNullException(nameof(roleManager));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _patientService = patientService ?? throw new ArgumentNullException(nameof(patientService));
            _doctorService = doctorService ?? throw new ArgumentNullException(nameof(doctorService));
        }

        /// <inheritdoc/>
        public async Task<LoginResponseDto> LoginAsync(LoginDto loginDto)
        {
            if (loginDto == null)
                throw new ArgumentNullException(nameof(loginDto));

            var user = await _userManager.FindByEmailAsync(loginDto.Email);

            if (user == null)
                throw new InvalidOperationException("User not found");

            var result = await _userManager.CheckPasswordAsync(user, loginDto.Password);

            if (!result)
                throw new InvalidOperationException("Invalid password");

            var jwtSecurityToken = await CreateJwtToken(user);
            var refreshToken = GenerateRefreshToken();

            // Save refresh token
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.Now.AddDays(
                Convert.ToDouble(_configuration["JwtSettings:RefreshTokenDurationInDays"] ?? "7"));

            await _userManager.UpdateAsync(user);

            var name = user.FirstName;
            if (!string.IsNullOrEmpty(user.LastName))
                name += $" {user.LastName}";

            return new LoginResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken),
                RefreshToken = refreshToken,
                UserId = GetUserIdByType(user),
                UserType = user.UserType,
                Name = name,
                Email = user.Email
            };
        }

        /// <inheritdoc/>
        public async Task<bool> RegisterAsync(RegisterDto registerDto)
        {
            if (registerDto == null)
                throw new ArgumentNullException(nameof(registerDto));

            if (registerDto.Password != registerDto.ConfirmPassword)
                throw new InvalidOperationException("Password and confirm password do not match");

            var existingUser = await _userManager.FindByEmailAsync(registerDto.Email);
            if (existingUser != null)
                throw new InvalidOperationException($"User with email {registerDto.Email} already exists");

            // Parse birth date
            if (!DateTime.TryParse(registerDto.BirthDate, out var birthDate))
                throw new InvalidOperationException("Invalid birth date format");

            // Parse gender (assuming it comes as "M" or "F")
            var gender = registerDto.Gender.FirstOrDefault();
            if (gender != 'M' && gender != 'F')
                throw new InvalidOperationException("Invalid gender. Must be 'M' or 'F'");

            // Create patient
            var createPatientDto = new CreatePatientDto
            {
                Name = registerDto.Name,
                Email = registerDto.Email,
                Password = registerDto.Password,
                Phone = registerDto.Phone,
                Address = registerDto.Address,
                BirthDate = birthDate,
                Gender = gender.ToString()
            };

            var patientId = await _patientService.CreatePatientAsync(createPatientDto);

            // Create identity user
            var nameArray = registerDto.Name.Split(' ', 2);
            var firstName = nameArray[0];
            var lastName = nameArray.Length > 1 ? nameArray[1] : string.Empty;

            var user = new ApplicationUser
            {
                UserName = registerDto.Email,
                Email = registerDto.Email,
                FirstName = firstName,
                LastName = lastName,
                PatientId = patientId,
                UserType = 1 // Patient
            };

            var result = await _userManager.CreateAsync(user, registerDto.Password);

            if (!result.Succeeded)
                throw new InvalidOperationException($"Failed to create user: {string.Join(", ", result.Errors.Select(e => e.Description))}");

            // Assign role
            if (!await _roleManager.RoleExistsAsync("Patient"))
                await _roleManager.CreateAsync(new IdentityRole("Patient"));

            await _userManager.AddToRoleAsync(user, "Patient");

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

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || user.RefreshToken != tokenDto.RefreshToken ||
                user.RefreshTokenExpiryTime <= DateTime.Now)
                throw new SecurityTokenException("Invalid token or refresh token");

            var jwtSecurityToken = await CreateJwtToken(user);
            var refreshToken = GenerateRefreshToken();

            // Update refresh token
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.Now.AddDays(
                Convert.ToDouble(_configuration["JwtSettings:RefreshTokenDurationInDays"] ?? "7"));

            await _userManager.UpdateAsync(user);

            var name = user.FirstName;
            if (!string.IsNullOrEmpty(user.LastName))
                name += $" {user.LastName}";

            return new LoginResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken),
                RefreshToken = refreshToken,
                UserId = GetUserIdByType(user),
                UserType = user.UserType,
                Name = name,
                Email = user.Email
            };
        }

        /// <inheritdoc/>
        public async Task<bool> EmailExistsAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email cannot be null or empty", nameof(email));

            var user = await _userManager.FindByEmailAsync(email);
            return user != null;
        }

        /// <inheritdoc/>
        public async Task<int> GetUserTypeAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email cannot be null or empty", nameof(email));

            var user = await _userManager.FindByEmailAsync(email);
            return user?.UserType ?? 0;
        }

        private int GetUserIdByType(ApplicationUser user)
        {
            return user.UserType switch
            {
                1 => user.PatientId ?? 0,
                2 => user.DoctorId ?? 0,
                3 => user.StaffId ?? 0,
                _ => 0
            };
        }

        private async Task<JwtSecurityToken> CreateJwtToken(ApplicationUser user)
        {
            var userClaims = await _userManager.GetClaimsAsync(user);
            var roles = await _userManager.GetRolesAsync(user);

            var roleClaims = roles.Select(r => new Claim(ClaimTypes.Role, r)).ToList();

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("uid", user.Id),
                new Claim("user_type", user.UserType.ToString())
            };

            if (user.UserType == 1 && user.PatientId.HasValue)
                claims.Add(new Claim("patient_id", user.PatientId.Value.ToString()));
            else if (user.UserType == 2 && user.DoctorId.HasValue)
                claims.Add(new Claim("doctor_id", user.DoctorId.Value.ToString()));
            else if (user.UserType == 3 && user.StaffId.HasValue)
                claims.Add(new Claim("staff_id", user.StaffId.Value.ToString()));

            claims.AddRange(userClaims);
            claims.AddRange(roleClaims);

            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JwtSettings:Secret"]));
            var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);

            var jwtSecurityToken = new JwtSecurityToken(
                issuer: _configuration["JwtSettings:Issuer"],
                audience: _configuration["JwtSettings:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(Convert.ToDouble(_configuration["JwtSettings:DurationInMinutes"] ?? "60")),
                signingCredentials: signingCredentials);

            return jwtSecurityToken;
        }

        private static string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
        {
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JwtSettings:Secret"])),
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = false
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out var securityToken);

            if (securityToken is not JwtSecurityToken jwtSecurityToken ||
                !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                throw new SecurityTokenException("Invalid token");

            return principal;
        }
    }
}