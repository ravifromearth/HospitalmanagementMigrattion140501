using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class DoctorsModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public DoctorsModel(HospitalDbContext context)
        {
            _context = context;
        }

        public IList<DoctorViewModel> Doctors { get; set; } = new List<DoctorViewModel>();

        public class DoctorViewModel
        {
            public int DoctorID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Phone { get; set; }
            public string? Specialization { get; set; }
            public string DepartmentName { get; set; } = string.Empty;
            public string Qualification { get; set; } = string.Empty;
            public int? Experience { get; set; }
            public double ChargesPerVisit { get; set; }
            public int PatientsTreated { get; set; }
            public double? ReputeIndex { get; set; }
            public bool IsActive { get; set; }
        }

        public async Task OnGetAsync()
        {
            Doctors = await _context.Doctors
                .Include(d => d.DeptNoNavigation)
                .Select(d => new DoctorViewModel
                {
                    DoctorID = d.DoctorID,
                    Name = d.Name,
                    Phone = d.Phone,
                    Specialization = d.Specialization,
                    DepartmentName = d.DeptNoNavigation.DeptName,
                    Qualification = d.Qualification,
                    Experience = d.Work_Experience,
                    ChargesPerVisit = d.Charges_Per_Visit,
                    PatientsTreated = d.Patients_Treated,
                    ReputeIndex = d.ReputeIndex,
                    IsActive = d.status == 1
                })
                .ToListAsync();
        }
    }
}

