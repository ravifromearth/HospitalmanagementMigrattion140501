using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using HospitalManagement.Infrastructure.Services.S3;
using HospitalManagement.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Web.Pages.Admin;

[Authorize(Roles = "Admin")]
public class EditDoctorModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<EditDoctorModel> _logger;

    public EditDoctorModel(
        HospitalDbContext context,
        IProfileImageService profileImageService,
        ILogger<EditDoctorModel> logger)
    {
        _context = context;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    [BindProperty]
    public DoctorInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? ProfileImage { get; set; }

    public string? CurrentProfileImageUrl { get; set; }
    public string? DefaultAvatarUrl { get; set; }
    public SelectList? Departments { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public class DoctorInput
    {
        public int DoctorID { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Full Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(11)]
        [Phone]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }

        [StringLength(40)]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Required]
        [Display(Name = "Birth Date")]
        public DateTime BirthDate { get; set; }

        [Required]
        [Display(Name = "Gender")]
        public string Gender { get; set; } = "M";

        [Required]
        [Display(Name = "Department")]
        public int DeptNo { get; set; }

        [Required]
        [Display(Name = "Charges Per Visit")]
        public double ChargesPerVisit { get; set; }

        [Display(Name = "Monthly Salary")]
        public double? MonthlySalary { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Qualification")]
        public string Qualification { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Specialization")]
        public string? Specialization { get; set; }

        [Display(Name = "Work Experience (Years)")]
        public int? WorkExperience { get; set; }

        [Display(Name = "Status")]
        public bool IsActive { get; set; } = true;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var doctor = await _context.Doctors
            .Include(d => d.DeptNoNavigation)
            .FirstOrDefaultAsync(d => d.DoctorID == id);

        if (doctor == null)
        {
            return NotFound();
        }

        Input = new DoctorInput
        {
            DoctorID = doctor.DoctorID,
            Name = doctor.Name,
            Phone = doctor.Phone,
            Address = doctor.Address,
            BirthDate = doctor.BirthDate.ToDateTime(TimeOnly.MinValue),
            Gender = doctor.Gender ?? "M",
            DeptNo = doctor.DeptNo,
            ChargesPerVisit = doctor.Charges_Per_Visit,
            MonthlySalary = doctor.MonthlySalary,
            Qualification = doctor.Qualification ?? "",
            Specialization = doctor.Specialization,
            WorkExperience = doctor.Work_Experience,
            IsActive = doctor.status == 1
        };

        // Get profile image
        var profileImage = await _profileImageService.GetProfileImageAsync(id);
        CurrentProfileImageUrl = profileImage?.PreSignedUrl;
        DefaultAvatarUrl = AvatarHelper.GetAvatarUrl(null, id);

        await LoadDepartmentsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync();
            DefaultAvatarUrl = AvatarHelper.GetAvatarUrl(null, Input.DoctorID);
            return Page();
        }

        // Validate profile image if provided
        if (ProfileImage != null)
        {
            if (ProfileImage.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("ProfileImage", "Profile image must be less than 5MB.");
                await LoadDepartmentsAsync();
                return Page();
            }

            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(ProfileImage.ContentType.ToLower()))
            {
                ModelState.AddModelError("ProfileImage", "Please upload a valid image.");
                await LoadDepartmentsAsync();
                return Page();
            }
        }

        try
        {
            var doctor = await _context.Doctors.FindAsync(Input.DoctorID);
            if (doctor == null)
            {
                return NotFound();
            }

            // Update doctor details
            doctor.Name = Input.Name;
            doctor.Phone = Input.Phone;
            doctor.Address = Input.Address;
            doctor.BirthDate = DateOnly.FromDateTime(Input.BirthDate);
            doctor.Gender = Input.Gender;
            doctor.DeptNo = Input.DeptNo;
            doctor.Charges_Per_Visit = Input.ChargesPerVisit;
            doctor.MonthlySalary = Input.MonthlySalary;
            doctor.Qualification = Input.Qualification;
            doctor.Specialization = Input.Specialization;
            doctor.Work_Experience = Input.WorkExperience;
            doctor.status = Input.IsActive ? 1 : 0;

            await _context.SaveChangesAsync();

            // Upload profile image if provided
            if (ProfileImage != null && ProfileImage.Length > 0)
            {
                using var stream = ProfileImage.OpenReadStream();
                var uploadResult = await _profileImageService.UploadProfileImageAsync(
                    stream,
                    ProfileImage.FileName,
                    ProfileImage.ContentType,
                    Input.DoctorID,
                    UserType.Doctor);

                if (uploadResult != null)
                {
                    _logger.LogInformation(
                        "Profile image updated for doctor {Name}: {Size} bytes",
                        Input.Name, uploadResult.FileSizeBytes);
                }
            }

            SuccessMessage = $"Doctor '{Input.Name}' has been updated successfully!";
            return RedirectToPage("/Admin/ManageClinic", new { viewType = "doctors" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating doctor {Id}", Input.DoctorID);
            ErrorMessage = $"Error updating doctor: {ex.Message}";
            await LoadDepartmentsAsync();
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
            _logger.LogError(ex, "Error deleting profile image for doctor {Id}", id);
            ErrorMessage = "Error deleting profile image.";
        }

        return RedirectToPage(new { id });
    }

    private async Task LoadDepartmentsAsync()
    {
        var departments = await _context.Departments.ToListAsync();
        Departments = new SelectList(departments, "DeptNo", "DeptName");
    }
}
