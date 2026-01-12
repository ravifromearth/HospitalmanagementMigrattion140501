using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Web.Pages.Admin;

[Authorize(Roles = "Admin")]
public class EditStaffModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly ILogger<EditStaffModel> _logger;

    public EditStaffModel(
        HospitalDbContext context,
        ILogger<EditStaffModel> logger)
    {
        _context = context;
        _logger = logger;
    }

    [BindProperty]
    public StaffInput Input { get; set; } = new();

    public string? DefaultAvatarUrl { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public class StaffInput
    {
        public int StaffID { get; set; }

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

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var staff = await _context.OtherStaffs.FindAsync(id);

        if (staff == null)
        {
            return NotFound();
        }

        Input = new StaffInput
        {
            StaffID = staff.StaffID,
            Name = staff.Name,
            Phone = staff.Phone,
            Address = staff.Address,
            Designation = staff.Designation ?? "",
            Gender = staff.Gender ?? "M",
            BirthDate = staff.BirthDate?.ToDateTime(TimeOnly.MinValue),
            Qualification = staff.Highest_Qualification,
            Salary = staff.Salary
        };

        DefaultAvatarUrl = AvatarHelper.GetAvatarUrl(null, id);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            DefaultAvatarUrl = AvatarHelper.GetAvatarUrl(null, Input.StaffID);
            return Page();
        }

        try
        {
            var staff = await _context.OtherStaffs.FindAsync(Input.StaffID);
            if (staff == null)
            {
                return NotFound();
            }

            // Update staff details
            staff.Name = Input.Name;
            staff.Phone = Input.Phone;
            staff.Address = Input.Address;
            staff.Designation = Input.Designation;
            staff.Gender = Input.Gender;
            staff.BirthDate = Input.BirthDate.HasValue ? DateOnly.FromDateTime(Input.BirthDate.Value) : null;
            staff.Highest_Qualification = Input.Qualification;
            staff.Salary = Input.Salary;

            await _context.SaveChangesAsync();

            SuccessMessage = $"Staff '{Input.Name}' has been updated successfully!";
            return RedirectToPage("/Admin/ManageClinic", new { viewType = "staff" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating staff {Id}", Input.StaffID);
            ErrorMessage = $"Error updating staff: {ex.Message}";
            return Page();
        }
    }
}
