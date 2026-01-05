using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Controllers
{
    /// <summary>
    /// Controller for authentication operations
    /// </summary>
    public class AuthController : ApiControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Login user
        /// </summary>
        /// <param name="loginDto">Login credentials</param>
        /// <returns>Login response with token and user information</returns>
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginDto loginDto)
        {
            var result = await _authService.LoginAsync(loginDto);

            if (result == null)
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            return Ok(result);
        }

        /// <summary>
        /// Register a new patient user
        /// </summary>
        /// <param name="registerDto">Registration data</param>
        /// <returns>Success message</returns>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            // Check if email already exists
            if (await _authService.EmailExistsAsync(registerDto.Email))
            {
                return BadRequest(new { message = "Email already exists" });
            }

            var result = await _authService.RegisterAsync(registerDto);

            if (!result)
            {
                return BadRequest(new { message = "Registration failed" });
            }

            return Ok(new { message = "Registration successful" });
        }

        /// <summary>
        /// Refresh authentication token
        /// </summary>
        /// <param name="tokenDto">Token refresh data</param>
        /// <returns>New token response</returns>
        [HttpPost("refresh-token")]
        public async Task<ActionResult<LoginResponseDto>> RefreshToken([FromBody] TokenRefreshDto tokenDto)
        {
            var result = await _authService.RefreshTokenAsync(tokenDto);

            if (result == null)
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            return Ok(result);
        }

        /// <summary>
        /// Check if email exists
        /// </summary>
        /// <param name="email">Email to check</param>
        /// <returns>True if email exists</returns>
        [HttpGet("email-exists")]
        public async Task<IActionResult> EmailExists([FromQuery] string email)
        {
            var exists = await _authService.EmailExistsAsync(email);
            return Ok(new { exists });
        }
    }
}