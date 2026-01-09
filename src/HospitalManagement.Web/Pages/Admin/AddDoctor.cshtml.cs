using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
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

        public AddDoctorModel(HospitalDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public DoctorInput Input { get; set; } = new();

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

                // Get next IDs
                var maxLoginId = await _context.LoginTables.MaxAsync(l => (int?)l.LoginID) ?? 0;
                var newId = maxLoginId + 1;

                // Create LoginTable entry
                var loginEntry = new LoginTable
                {
                    //LoginID = newId,
                    Email = Input.Email,
                    Password = Input.Password,
                    Type = 2 // Doctor
                };

                _context.LoginTables.Add(loginEntry);
                await _context.SaveChangesAsync();

                // Create Doctor entry
                var doctor = new Doctor
                {
                    DoctorID = newId,
                    Name = Input.Name,
                    Phone = Input.Phone,
                    Address = Input.Address,
                    BirthDate = DateOnly.FromDateTime(Input.BirthDate),
                    Gender = Input.Gender,
                    DeptNo = Input.DeptNo,
                    Charges_Per_Visit = Input.ChargesPerVisit,
                    MonthlySalary = Input.MonthlySalary,
                    Qualification = Input.Qualification,
                    Specialization = Input.Specialization,
                    Work_Experience = Input.WorkExperience,
                    Patients_Treated = 0,
                    ReputeIndex = 0,
                    status = 1 // Active
                };

                _context.Doctors.Add(doctor);
                await _context.SaveChangesAsync();

                SuccessMessage = $"Doctor '{Input.Name}' has been added successfully!";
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

