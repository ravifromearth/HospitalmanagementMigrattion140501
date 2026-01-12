using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HospitalManagement.Web.Pages.Account;

[Authorize]
public class ProfileModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<ProfileModel> _logger;

    public ProfileModel(
        HospitalDbContext context,
        IProfileImageService profileImageService,
        ILogger<ProfileModel> logger)
    {
        _context = context;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int LoginId { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? ProfileImageUrl { get; set; }
    
    // Doctor-specific
    public string? Department { get; set; }
    public string? Specialization { get; set; }
    public string? Qualification { get; set; }
    public int? Experience { get; set; }
    public double? Charges { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var loginId))
        {
            return RedirectToPage("/Account/Login");
        }

        LoginId = loginId;
        Email = User.FindFirst(ClaimTypes.Email)?.Value ?? "";
        UserName = User.FindFirst(ClaimTypes.Name)?.Value ?? "";
        Role = User.FindFirst(ClaimTypes.Role)?.Value ?? "";

        // Get profile image
        var profileImage = await _profileImageService.GetProfileImageAsync(loginId);
        ProfileImageUrl = profileImage?.PreSignedUrl;

        // Load user-specific data based on role
        if (User.IsInRole("Patient"))
        {
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.PatientID == loginId);
            
            if (patient != null)
            {
                UserName = patient.Name;
                Phone = patient.Phone;
                Address = patient.Address;
                Gender = patient.Gender == "M" ? "Male" : patient.Gender == "F" ? "Female" : patient.Gender;
                BirthDate = patient.BirthDate;
            }
        }
        else if (User.IsInRole("Doctor"))
        {
            var doctor = await _context.Doctors
                .Include(d => d.DeptNoNavigation)
                .FirstOrDefaultAsync(d => d.DoctorID == loginId);
            
            if (doctor != null)
            {
                UserName = doctor.Name;
                Phone = doctor.Phone;
                Address = doctor.Address;
                Gender = doctor.Gender == "M" ? "Male" : doctor.Gender == "F" ? "Female" : doctor.Gender;
                BirthDate = doctor.BirthDate;
                Department = doctor.DeptNoNavigation?.DeptName;
                Specialization = doctor.Specialization;
                Qualification = doctor.Qualification;
                Experience = doctor.Work_Experience;
                Charges = doctor.Charges_Per_Visit;
            }
        }
        else if (User.IsInRole("Admin"))
        {
            // Admin may not have additional profile data
            var login = await _context.LoginTables.FirstOrDefaultAsync(l => l.LoginID == loginId);
            if (login != null)
            {
                Email = login.Email;
            }
        }

        return Page();
    }

    public async Task<IActionResult> OnPostUploadImageAsync(IFormFile profileImage)
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var loginId))
        {
            return RedirectToPage("/Account/Login");
        }

        if (profileImage == null || profileImage.Length == 0)
        {
            ErrorMessage = "Please select an image to upload.";
            return RedirectToPage();
        }

        // Validate file size (5 MB max)
        if (profileImage.Length > 5 * 1024 * 1024)
        {
            ErrorMessage = "File size must be less than 5 MB.";
            return RedirectToPage();
        }

        // Validate file type
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        var extension = Path.GetExtension(profileImage.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
        {
            ErrorMessage = "Invalid file type. Allowed: JPG, PNG, GIF, WebP.";
            return RedirectToPage();
        }

        try
        {
            var userType = User.IsInRole("Admin") ? UserType.Admin :
                          User.IsInRole("Doctor") ? UserType.Doctor :
                          UserType.Patient;

            _logger.LogInformation("Uploading profile image for LoginID: {LoginId}, UserType: {UserType}, File: {FileName}, Size: {Size} bytes",
                loginId, userType, profileImage.FileName, profileImage.Length);

            using var stream = profileImage.OpenReadStream();
            var result = await _profileImageService.UploadProfileImageAsync(
                stream,
                profileImage.FileName,
                profileImage.ContentType,
                loginId,
                userType);

            if (result != null)
            {
                SuccessMessage = $"Profile image uploaded! Converted to WebP ({result.FileSizeBytes / 1024:N0} KB)";
                _logger.LogInformation("Profile image uploaded for LoginID: {LoginId}, Size: {Size} bytes", loginId, result.FileSizeBytes);
            }
            else
            {
                _logger.LogWarning("Profile image upload returned null for LoginID: {LoginId}", loginId);
                ErrorMessage = "Failed to upload profile image. Check if the ProfileImages table exists and user is valid.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile image for LoginID: {LoginId}", loginId);
            ErrorMessage = $"Upload error: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteImageAsync()
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var loginId))
        {
            return RedirectToPage("/Account/Login");
        }

        try
        {
            var result = await _profileImageService.DeleteProfileImageAsync(loginId);
            
            if (result)
            {
                SuccessMessage = "Profile image deleted successfully!";
                _logger.LogInformation("Profile image deleted for LoginID: {LoginId}", loginId);
            }
            else
            {
                ErrorMessage = "No profile image found to delete.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile image for LoginID: {LoginId}", loginId);
            ErrorMessage = "An error occurred while deleting the image.";
        }

        return RedirectToPage();
    }
}
