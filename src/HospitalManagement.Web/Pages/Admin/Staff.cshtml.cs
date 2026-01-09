using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class StaffModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public StaffModel(HospitalDbContext context)
        {
            _context = context;
        }

        public IList<StaffViewModel> StaffList { get; set; } = new List<StaffViewModel>();

        public class StaffViewModel
        {
            public int StaffID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Phone { get; set; }
            public string? Address { get; set; }
            public string Designation { get; set; } = string.Empty;
            public string Gender { get; set; } = string.Empty;
            public DateOnly? BirthDate { get; set; }
            public string? Qualification { get; set; }
            public double? Salary { get; set; }
        }

        public async Task OnGetAsync()
        {
            StaffList = await _context.OtherStaffs
                .Select(s => new StaffViewModel
                {
                    StaffID = s.StaffID,
                    Name = s.Name,
                    Phone = s.Phone,
                    Address = s.Address,
                    Designation = s.Designation,
                    Gender = s.Gender,
                    BirthDate = s.BirthDate,
                    Qualification = s.Highest_Qualification,
                    Salary = s.Salary
                })
                .ToListAsync();
        }
    }
}

