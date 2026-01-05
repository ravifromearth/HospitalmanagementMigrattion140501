using HospitalManagement.Application.DTOs;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Interfaces
{
    /// <summary>
    /// Service interface for authentication operations
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Authenticates a user and generates a token
        /// </summary>
        /// <param name="loginDto">Login credentials</param>
        /// <returns>Login response with token and user information</returns>
        Task<LoginResponseDto> LoginAsync(LoginDto loginDto);

        /// <summary>
        /// Registers a new patient user
        /// </summary>
        /// <param name="registerDto">Registration data</param>
        /// <returns>True if registration is successful</returns>
        Task<bool> RegisterAsync(RegisterDto registerDto);

        /// <summary>
        /// Refreshes an authentication token
        /// </summary>
        /// <param name="tokenDto">Token refresh data</param>
        /// <returns>New token response</returns>
        Task<LoginResponseDto> RefreshTokenAsync(TokenRefreshDto tokenDto);

        /// <summary>
        /// Validates if an email already exists
        /// </summary>
        /// <param name="email">Email to check</param>
        /// <returns>True if email exists</returns>
        Task<bool> EmailExistsAsync(string email);

        /// <summary>
        /// Gets the user type based on email
        /// </summary>
        /// <param name="email">User email</param>
        /// <returns>User type (1: Patient, 2: Doctor, 3: Admin) or 0 if not found</returns>
        Task<int> GetUserTypeAsync(string email);
    }
}