using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Pages.Admin;

[Authorize(Roles = "Admin")]
public class ViewProfileModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<ViewProfileModel> _logger;

    public ViewProfileModel(
        HospitalDbContext context,
        IProfileImageService profileImageService,
        ILogger<ViewProfileModel> logger)
    {
        _context = context;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    public string UserType { get; set; } = string.Empty;
    public int UserId { get; set; }
    public int? LoginId { get; set; } // Actual LoginID for profile image upload
    public bool HasLogin { get; set; } // Whether user has a LoginTable entry
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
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
    public double? Salary { get; set; }
    public int? PatientsTreated { get; set; }
    public int? Status { get; set; }

    // Staff-specific
    public string? Designation { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(string type, int id)
    {
        if (string.IsNullOrEmpty(type) || id <= 0)
        {
            TempData["ErrorMessage"] = $"Invalid parameters: type={type}, id={id}";
            return RedirectToPage("/Admin/ManageClinic");
        }

        UserType = type.ToLower();
        UserId = id;

        try
        {
            switch (UserType)
            {
                case "doctor":
                    await LoadDoctorProfile(id);
                    break;
                case "patient":
                    await LoadPatientProfile(id);
                    break;
                case "staff":
                    await LoadStaffProfile(id);
                    break;
                default:
                    TempData["ErrorMessage"] = $"Unknown user type: {type}";
                    return RedirectToPage("/Admin/ManageClinic");
            }

            // Ensure we have a valid profile
            if (string.IsNullOrEmpty(UserName))
            {
                TempData["ErrorMessage"] = $"{type} with ID {id} not found in database.";
                return RedirectToPage("/Admin/ManageClinic");
            }

            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading profile for {Type} ID: {Id}", type, id);
            TempData["ErrorMessage"] = $"Error loading {type} profile: {ex.Message}";
            return RedirectToPage("/Admin/ManageClinic");
        }
    }

    private async Task LoadDoctorProfile(int doctorId)
    {
        var doctor = await _context.Doctors
            .Include(d => d.DeptNoNavigation)
            .FirstOrDefaultAsync(d => d.DoctorID == doctorId);

        if (doctor == null)
        {
            _logger.LogWarning("Doctor with ID {DoctorId} not found", doctorId);
            return;
        }

        // Try to get LoginID for doctor (they might have a login)
        // DoctorID should equal LoginID if created properly
        var login = await _context.LoginTables
            .FirstOrDefaultAsync(l => l.LoginID == doctorId && l.Type == 2);

        UserName = doctor.Name;
        Email = login?.Email;
        Phone = doctor.Phone;
        Address = doctor.Address;
        Gender = doctor.Gender == "M" ? "Male" : doctor.Gender == "F" ? "Female" : doctor.Gender;
        BirthDate = doctor.BirthDate;
        Department = doctor.DeptNoNavigation?.DeptName;
        Specialization = doctor.Specialization;
        Qualification = doctor.Qualification;
        Experience = doctor.Work_Experience;
        Charges = doctor.Charges_Per_Visit;
        Salary = doctor.MonthlySalary;
        PatientsTreated = doctor.Patients_Treated;
        Status = doctor.status;

        // Set login info for profile image upload
        HasLogin = login != null;
        LoginId = login?.LoginID;

        // Get profile image if login exists
        if (login != null)
        {
            var profileImage = await _profileImageService.GetProfileImageAsync(login.LoginID);
            ProfileImageUrl = profileImage?.PreSignedUrl;
        }
    }

    private async Task LoadPatientProfile(int patientId)
    {
        var patient = await _context.Patients
            .Include(p => p.PatientNavigation)
            .FirstOrDefaultAsync(p => p.PatientID == patientId);

        if (patient == null)
        {
            _logger.LogWarning("Patient with ID {PatientId} not found", patientId);
            return;
        }

        UserName = patient.Name;
        Email = patient.PatientNavigation?.Email;
        Phone = patient.Phone;
        Address = patient.Address;
        Gender = patient.Gender == "M" ? "Male" : patient.Gender == "F" ? "Female" : patient.Gender;
        BirthDate = patient.BirthDate;

        // For patients, PatientID = LoginID
        HasLogin = patient.PatientNavigation != null;
        LoginId = patientId;

        // Get profile image
        var profileImage = await _profileImageService.GetProfileImageAsync(patientId);
        ProfileImageUrl = profileImage?.PreSignedUrl;
    }

    private async Task LoadStaffProfile(int staffId)
    {
        var staff = await _context.OtherStaffs.FirstOrDefaultAsync(s => s.StaffID == staffId);

        if (staff == null)
        {
            _logger.LogWarning("Staff with ID {StaffId} not found", staffId);
            return;
        }

        UserName = staff.Name;
        Phone = staff.Phone;
        Address = staff.Address;
        Gender = staff.Gender == "M" ? "Male" : staff.Gender == "F" ? "Female" : staff.Gender;
        BirthDate = staff.BirthDate;
        Designation = staff.Designation;
        Qualification = staff.Highest_Qualification;
        Salary = staff.Salary;

        // Staff don't have login accounts, so no profile image upload
        HasLogin = false;
        LoginId = null;
    }

    public async Task<IActionResult> OnPostUploadImageAsync(int loginId, string userType, IFormFile profileImage)
    {
        if (profileImage == null || profileImage.Length == 0)
        {
            ErrorMessage = "Please select an image to upload.";
            return RedirectToPage(new { type = userType, id = loginId });
        }

        // Validate file size (5 MB max)
        if (profileImage.Length > 5 * 1024 * 1024)
        {
            ErrorMessage = "File size must be less than 5 MB.";
            return RedirectToPage(new { type = userType, id = loginId });
        }

        // Validate file type
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        var extension = Path.GetExtension(profileImage.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
        {
            ErrorMessage = "Invalid file type. Allowed: JPG, PNG, GIF, WebP.";
            return RedirectToPage(new { type = userType, id = loginId });
        }

        try
        {
            var parsedUserType = userType.ToLower() switch
            {
                "doctor" => Infrastructure.Services.S3.UserType.Doctor,
                "admin" => Infrastructure.Services.S3.UserType.Admin,
                _ => Infrastructure.Services.S3.UserType.Patient
            };

            using var stream = profileImage.OpenReadStream();
            var result = await _profileImageService.UploadProfileImageAsync(
                stream,
                profileImage.FileName,
                profileImage.ContentType,
                loginId,
                parsedUserType);

            if (result != null)
            {
                SuccessMessage = $"Profile image uploaded successfully! Size: {result.FileSizeBytes / 1024:N0} KB";
                _logger.LogInformation("Admin uploaded profile image for {UserType} LoginID: {LoginId}", userType, loginId);
            }
            else
            {
                ErrorMessage = "Failed to upload profile image. Check if user exists and ProfileImages table is set up.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile image for {UserType} ID: {LoginId}", userType, loginId);
            ErrorMessage = $"Upload error: {ex.Message}";
        }

        return RedirectToPage(new { type = userType, id = loginId });
    }
}
