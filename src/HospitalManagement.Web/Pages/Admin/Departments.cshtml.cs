using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class DepartmentsModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public DepartmentsModel(HospitalDbContext context)
        {
            _context = context;
        }

        public IList<DepartmentViewModel> Departments { get; set; } = new List<DepartmentViewModel>();

        public class DepartmentViewModel
        {
            public int DeptNo { get; set; }
            public string DeptName { get; set; } = string.Empty;
            public string? Description { get; set; }
            public int DoctorCount { get; set; }
        }

        public async Task OnGetAsync()
        {
            Departments = await _context.Departments
                .Include(d => d.Doctors)
                .Select(d => new DepartmentViewModel
                {
                    DeptNo = d.DeptNo,
                    DeptName = d.DeptName,
                    Description = d.Description,
                    DoctorCount = d.Doctors.Count
                })
                .ToListAsync();
        }
    }
}

