using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using HospitalManagement.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Web.Pages.Admin;

[Authorize(Roles = "Admin")]
public class EditPatientModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<EditPatientModel> _logger;

    public EditPatientModel(
        HospitalDbContext context,
        IProfileImageService profileImageService,
        ILogger<EditPatientModel> logger)
    {
        _context = context;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    [BindProperty]
    public PatientInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? ProfileImage { get; set; }

    public string? CurrentProfileImageUrl { get; set; }
    public string? DefaultAvatarUrl { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public class PatientInput
    {
        public int PatientID { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Full Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(11)]
        [Phone]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }

        [StringLength(50)]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Display(Name = "Birth Date")]
        public DateTime? BirthDate { get; set; }

        [Required]
        [Display(Name = "Gender")]
        public string Gender { get; set; } = "M";
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var patient = await _context.Patients.FindAsync(id);

        if (patient == null)
        {
            return NotFound();
        }

        Input = new PatientInput
        {
            PatientID = patient.PatientID,
            Name = patient.Name,
            Phone = patient.Phone,
            Address = patient.Address,
            BirthDate = patient.BirthDate.ToDateTime(TimeOnly.MinValue),
            Gender = patient.Gender ?? "M"
        };

        // Get profile image
        var profileImage = await _profileImageService.GetProfileImageAsync(id);
        CurrentProfileImageUrl = profileImage?.PreSignedUrl;
        DefaultAvatarUrl = AvatarHelper.GetAvatarUrl(null, id);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            DefaultAvatarUrl = AvatarHelper.GetAvatarUrl(null, Input.PatientID);
            return Page();
        }

        // Validate profile image if provided
        if (ProfileImage != null)
        {
            if (ProfileImage.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("ProfileImage", "Profile image must be less than 5MB.");
                return Page();
            }

            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(ProfileImage.ContentType.ToLower()))
            {
                ModelState.AddModelError("ProfileImage", "Please upload a valid image.");
                return Page();
            }
        }

        try
        {
            var patient = await _context.Patients.FindAsync(Input.PatientID);
            if (patient == null)
            {
                return NotFound();
            }

            // Update patient details
            patient.Name = Input.Name;
            patient.Phone = Input.Phone;
            patient.Address = Input.Address;
            patient.BirthDate = Input.BirthDate.HasValue ? DateOnly.FromDateTime(Input.BirthDate.Value) : patient.BirthDate;
            patient.Gender = Input.Gender;

            await _context.SaveChangesAsync();

            // Upload profile image if provided
            if (ProfileImage != null && ProfileImage.Length > 0)
            {
                using var stream = ProfileImage.OpenReadStream();
                var uploadResult = await _profileImageService.UploadProfileImageAsync(
                    stream,
                    ProfileImage.FileName,
                    ProfileImage.ContentType,
                    Input.PatientID,
                    UserType.Patient);

                if (uploadResult != null)
                {
                    _logger.LogInformation(
                        "Profile image updated for patient {Name}: {Size} bytes",
                        Input.Name, uploadResult.FileSizeBytes);
                }
            }

            SuccessMessage = $"Patient '{Input.Name}' has been updated successfully!";
            return RedirectToPage("/Admin/ManageClinic", new { viewType = "patients" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating patient {Id}", Input.PatientID);
            ErrorMessage = $"Error updating patient: {ex.Message}";
            return Page();
        }
    }

    public async Task<IActionResult> OnPostDeleteImageAsync(int id)
    {
        try
        {
            var result = await _profileImageService.DeleteProfileImageAsync(id);
            if (result)
            {
                SuccessMessage = "Profile image deleted successfully!";
            }
            else
            {
                ErrorMessage = "No profile image found to delete.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile image for patient {Id}", id);
            ErrorMessage = "Error deleting profile image.";
        }

        return RedirectToPage(new { id });
    }
}
