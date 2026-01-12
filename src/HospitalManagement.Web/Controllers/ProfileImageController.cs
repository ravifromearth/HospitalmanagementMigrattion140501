using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HospitalManagement.Web.Controllers;

/// <summary>
/// API Controller for managing user profile images
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProfileImageController : ControllerBase
{
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<ProfileImageController> _logger;

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private const long MaxFileSize = 5 * 1024 * 1024; // 5 MB

    public ProfileImageController(
        IProfileImageService profileImageService,
        ILogger<ProfileImageController> logger)
    {
        _profileImageService = profileImageService;
        _logger = logger;
    }

    /// <summary>
    /// Upload a profile image for the current user
    /// </summary>
    [HttpPost("upload")]
    [Authorize]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No file uploaded" });

            // Validate file size
            if (file.Length > MaxFileSize)
                return BadRequest(new { error = $"File size exceeds maximum allowed size of {MaxFileSize / 1024 / 1024} MB" });

            // Validate file extension
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return BadRequest(new { error = $"Invalid file type. Allowed types: {string.Join(", ", AllowedExtensions)}" });

            // Get current user's LoginID from claims
            var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var loginId))
                return Unauthorized(new { error = "User not authenticated" });

            // Determine user type from role
            var userType = GetUserTypeFromClaims();

            using var stream = file.OpenReadStream();
            var result = await _profileImageService.UploadProfileImageAsync(
                stream,
                file.FileName,
                file.ContentType,
                loginId,
                userType);

            if (result == null)
                return StatusCode(500, new { error = "Failed to upload profile image" });

            _logger.LogInformation("Profile image uploaded successfully for LoginID: {LoginId}", loginId);

            return Ok(new
            {
                success = true,
                imageId = result.ImageId,
                fileName = result.FileName,
                preSignedUrl = result.PreSignedUrl
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile image");
            return StatusCode(500, new { error = "An error occurred while uploading the profile image" });
        }
    }

    /// <summary>
    /// Upload a profile image for a specific user (Admin only)
    /// </summary>
    [HttpPost("upload/{loginId}")]
    [Authorize(Policy = "AdminOnly")]
    [RequestSizeLimit(MaxFileSize)]
    public async Task<IActionResult> UploadForUser(int loginId, IFormFile file, [FromQuery] string userType = "Patient")
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No file uploaded" });

            // Validate file size
            if (file.Length > MaxFileSize)
                return BadRequest(new { error = $"File size exceeds maximum allowed size of {MaxFileSize / 1024 / 1024} MB" });

            // Validate file extension
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return BadRequest(new { error = $"Invalid file type. Allowed types: {string.Join(", ", AllowedExtensions)}" });

            // Parse user type
            if (!Enum.TryParse<UserType>(userType, true, out var parsedUserType))
                parsedUserType = UserType.Patient;

            using var stream = file.OpenReadStream();
            var result = await _profileImageService.UploadProfileImageAsync(
                stream,
                file.FileName,
                file.ContentType,
                loginId,
                parsedUserType);

            if (result == null)
                return StatusCode(500, new { error = "Failed to upload profile image" });

            _logger.LogInformation("Admin uploaded profile image for LoginID: {LoginId}", loginId);

            return Ok(new
            {
                success = true,
                imageId = result.ImageId,
                fileName = result.FileName,
                preSignedUrl = result.PreSignedUrl
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile image for user {LoginId}", loginId);
            return StatusCode(500, new { error = "An error occurred while uploading the profile image" });
        }
    }

    /// <summary>
    /// Get the current user's profile image
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMyProfileImage()
    {
        try
        {
            var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var loginId))
                return Unauthorized(new { error = "User not authenticated" });

            var profileImage = await _profileImageService.GetProfileImageAsync(loginId);
            
            if (profileImage == null)
                return NotFound(new { error = "No profile image found" });

            return Ok(profileImage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile image");
            return StatusCode(500, new { error = "An error occurred while retrieving the profile image" });
        }
    }

    /// <summary>
    /// Get profile image for a specific user
    /// </summary>
    [HttpGet("{loginId}")]
    [Authorize]
    public async Task<IActionResult> GetProfileImage(int loginId)
    {
        try
        {
            var profileImage = await _profileImageService.GetProfileImageAsync(loginId);
            
            if (profileImage == null)
                return NotFound(new { error = "No profile image found for this user" });

            return Ok(profileImage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile image for LoginID: {LoginId}", loginId);
            return StatusCode(500, new { error = "An error occurred while retrieving the profile image" });
        }
    }

    /// <summary>
    /// Get profile image URL only (for embedding in pages)
    /// </summary>
    [HttpGet("{loginId}/url")]
    [AllowAnonymous] // Allow anonymous for displaying in public pages
    public async Task<IActionResult> GetProfileImageUrl(int loginId, [FromQuery] int expirationMinutes = 60)
    {
        try
        {
            var profileImage = await _profileImageService.GetProfileImageAsync(loginId, expirationMinutes);
            
            if (profileImage == null)
                return NotFound(new { url = "/images/default-avatar.png" }); // Return default avatar

            return Ok(new { url = profileImage.PreSignedUrl });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile image URL for LoginID: {LoginId}", loginId);
            return Ok(new { url = "/images/default-avatar.png" }); // Return default on error
        }
    }

    /// <summary>
    /// Download profile image as file
    /// </summary>
    [HttpGet("{loginId}/download")]
    [Authorize]
    public async Task<IActionResult> DownloadProfileImage(int loginId)
    {
        try
        {
            var result = await _profileImageService.DownloadProfileImageAsync(loginId);
            
            if (result == null || result.Value.stream == null)
                return NotFound(new { error = "No profile image found" });

            return File(result.Value.stream, result.Value.contentType ?? "application/octet-stream", result.Value.fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading profile image for LoginID: {LoginId}", loginId);
            return StatusCode(500, new { error = "An error occurred while downloading the profile image" });
        }
    }

    /// <summary>
    /// Delete the current user's profile image
    /// </summary>
    [HttpDelete("me")]
    [Authorize]
    public async Task<IActionResult> DeleteMyProfileImage()
    {
        try
        {
            var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var loginId))
                return Unauthorized(new { error = "User not authenticated" });

            var result = await _profileImageService.DeleteProfileImageAsync(loginId);
            
            if (!result)
                return NotFound(new { error = "No profile image found to delete" });

            return Ok(new { success = true, message = "Profile image deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile image");
            return StatusCode(500, new { error = "An error occurred while deleting the profile image" });
        }
    }

    /// <summary>
    /// Delete profile image for a specific user (Admin only)
    /// </summary>
    [HttpDelete("{loginId}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteProfileImage(int loginId)
    {
        try
        {
            var result = await _profileImageService.DeleteProfileImageAsync(loginId);
            
            if (!result)
                return NotFound(new { error = "No profile image found to delete" });

            _logger.LogInformation("Admin deleted profile image for LoginID: {LoginId}", loginId);
            return Ok(new { success = true, message = "Profile image deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile image for LoginID: {LoginId}", loginId);
            return StatusCode(500, new { error = "An error occurred while deleting the profile image" });
        }
    }

    private UserType GetUserTypeFromClaims()
    {
        if (User.IsInRole("Admin")) return UserType.Admin;
        if (User.IsInRole("Doctor")) return UserType.Doctor;
        return UserType.Patient;
    }
}
