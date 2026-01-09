using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class AddStaffModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public AddStaffModel(HospitalDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public StaffInput Input { get; set; } = new();

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class StaffInput
        {
            [Required]
            [StringLength(30)]
            [Display(Name = "Full Name")]
            public string Name { get; set; } = string.Empty;

            [StringLength(11)]
            [Phone]
            [Display(Name = "Phone")]
            public string? Phone { get; set; }

            [StringLength(30)]
            [Display(Name = "Address")]
            public string? Address { get; set; }

            [Required]
            [StringLength(15)]
            [Display(Name = "Designation")]
            public string Designation { get; set; } = string.Empty;

            [Required]
            [Display(Name = "Gender")]
            public string Gender { get; set; } = "M";

            [Display(Name = "Birth Date")]
            public DateTime? BirthDate { get; set; }

            [StringLength(50)]
            [Display(Name = "Highest Qualification")]
            public string? Qualification { get; set; }

            [Display(Name = "Salary")]
            public double? Salary { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                // Get next StaffID
                var maxStaffId = await _context.OtherStaffs.MaxAsync(s => (int?)s.StaffID) ?? 0;
                var newId = maxStaffId + 1;

                // Create Staff entry
                var staff = new OtherStaff
                {
                    //StaffID = newId,
                    Name = Input.Name,
                    Phone = Input.Phone,
                    Address = Input.Address,
                    Designation = Input.Designation,
                    Gender = Input.Gender,
                    BirthDate = Input.BirthDate.HasValue ? DateOnly.FromDateTime(Input.BirthDate.Value) : null,
                    Highest_Qualification = Input.Qualification,
                    Salary = Input.Salary
                };

                _context.OtherStaffs.Add(staff);
                await _context.SaveChangesAsync();

                SuccessMessage = $"Staff member '{Input.Name}' has been added successfully!";
                return RedirectToPage("/Admin/ManageClinic", new { viewType = "staff" });
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error adding staff: {ex.Message}";
                return Page();
            }
        }
    }
}

