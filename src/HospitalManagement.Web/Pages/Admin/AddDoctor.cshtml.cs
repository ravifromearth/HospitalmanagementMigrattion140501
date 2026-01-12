using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class AddDoctorModel : PageModel
    {
        private readonly HospitalDbContext _context;
        private readonly IProfileImageService _profileImageService;
        private readonly ILogger<AddDoctorModel> _logger;

        public AddDoctorModel(
            HospitalDbContext context,
            IProfileImageService profileImageService,
            ILogger<AddDoctorModel> logger)
        {
            _context = context;
            _profileImageService = profileImageService;
            _logger = logger;
        }

        [BindProperty]
        public DoctorInput Input { get; set; } = new();

        [BindProperty]
        public IFormFile? ProfileImage { get; set; }

        public SelectList? Departments { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class DoctorInput
        {
            [Required]
            [StringLength(30)]
            [Display(Name = "Full Name")]
            public string Name { get; set; } = string.Empty;

            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Required]
            [StringLength(20, MinimumLength = 6)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [StringLength(11)]
            [Phone]
            [Display(Name = "Phone")]
            public string? Phone { get; set; }

            [StringLength(40)]
            [Display(Name = "Address")]
            public string? Address { get; set; }

            [Required]
            [Display(Name = "Birth Date")]
            public DateTime BirthDate { get; set; } = DateTime.Today.AddYears(-30);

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
        }

        public async Task OnGetAsync()
        {
            await LoadDepartmentsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadDepartmentsAsync();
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
                    ModelState.AddModelError("ProfileImage", "Please upload a valid image (JPEG, PNG, GIF, or WebP).");
                    await LoadDepartmentsAsync();
                    return Page();
                }
            }

            try
            {
                // Check if email already exists
                var existingLogin = await _context.LoginTables
                    .FirstOrDefaultAsync(l => l.Email == Input.Email);

                if (existingLogin != null)
                {
                    ErrorMessage = "Email already exists in the system.";
                    await LoadDepartmentsAsync();
                    return Page();
                }

                // Use ADO.NET to insert LoginTable and get the generated ID
                var loginId = 0;
                using (var command = _context.Database.GetDbConnection().CreateCommand())
                {
                    command.CommandText = "INSERT INTO LoginTable (Password, Email, Type) VALUES (@Password, @Email, @Type); SELECT CAST(SCOPE_IDENTITY() AS INT);";
                    
                    var passwordParam = command.CreateParameter();
                    passwordParam.ParameterName = "@Password";
                    passwordParam.Value = Input.Password;
                    command.Parameters.Add(passwordParam);
                    
                    var emailParam = command.CreateParameter();
                    emailParam.ParameterName = "@Email";
                    emailParam.Value = Input.Email;
                    command.Parameters.Add(emailParam);
                    
                    var typeParam = command.CreateParameter();
                    typeParam.ParameterName = "@Type";
                    typeParam.Value = 2; // Doctor type
                    command.Parameters.Add(typeParam);
                    
                    await _context.Database.OpenConnectionAsync();
                    try
                    {
                        var result = await command.ExecuteScalarAsync();
                        loginId = result != null ? Convert.ToInt32(result) : 0;
                    }
                    finally
                    {
                        await _context.Database.CloseConnectionAsync();
                    }
                }

                if (loginId == 0)
                {
                    ErrorMessage = "Failed to create login account.";
                    await LoadDepartmentsAsync();
                    return Page();
                }

                // Create Doctor entry using the same ID as LoginID
                var doctorSql = @"
                    INSERT INTO Doctor (DoctorID, Name, Phone, Address, BirthDate, Gender, DeptNo, 
                                       Charges_Per_Visit, MonthlySalary, Qualification, Specialization, 
                                       Work_Experience, Patients_Treated, ReputeIndex, status)
                    VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, {9}, {10}, {11}, {12}, {13}, {14})";

                await _context.Database.ExecuteSqlRawAsync(doctorSql,
                    loginId,
                    Input.Name,
                    Input.Phone ?? (object)DBNull.Value,
                    Input.Address ?? (object)DBNull.Value,
                    DateOnly.FromDateTime(Input.BirthDate),
                    Input.Gender,
                    Input.DeptNo,
                    Input.ChargesPerVisit,
                    Input.MonthlySalary ?? (object)DBNull.Value,
                    Input.Qualification,
                    Input.Specialization ?? (object)DBNull.Value,
                    Input.WorkExperience ?? (object)DBNull.Value,
                    0, // Patients_Treated
                    0.0, // ReputeIndex
                    1); // status = Active

                // Upload profile image if provided
                if (ProfileImage != null && ProfileImage.Length > 0)
                {
                    try
                    {
                        using var stream = ProfileImage.OpenReadStream();
                        var uploadResult = await _profileImageService.UploadProfileImageAsync(
                            stream,
                            ProfileImage.FileName,
                            ProfileImage.ContentType,
                            loginId,
                            UserType.Doctor);

                        if (uploadResult != null)
                        {
                            _logger.LogInformation(
                                "Profile image uploaded for doctor {Name}: converted to WebP, {Size} bytes",
                                Input.Name, uploadResult.FileSizeBytes);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error uploading profile image for doctor {Name}", Input.Name);
                        // Don't fail if image upload fails
                    }
                }

                SuccessMessage = $"Doctor '{Input.Name}' has been added successfully! Login ID: {loginId}";
                return RedirectToPage("/Admin/ManageClinic", new { viewType = "doctors" });
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error adding doctor: {ex.Message}";
                await LoadDepartmentsAsync();
                return Page();
            }
        }

        private async Task LoadDepartmentsAsync()
        {
            var departments = await _context.Departments.ToListAsync();
            Departments = new SelectList(departments, "DeptNo", "DeptName");
        }
    }
}
