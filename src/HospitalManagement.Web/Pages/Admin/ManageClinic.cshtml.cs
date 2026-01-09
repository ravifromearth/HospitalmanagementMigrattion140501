using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class ManageClinicModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public ManageClinicModel(HospitalDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public string ViewType { get; set; } = "doctors";

        public IList<DoctorViewModel> Doctors { get; set; } = new List<DoctorViewModel>();
        public IList<StaffViewModel> Staff { get; set; } = new List<StaffViewModel>();

        public class DoctorViewModel
        {
            public int DoctorID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Phone { get; set; }
            public string? Address { get; set; }
            public string? Specialization { get; set; }
            public string DepartmentName { get; set; } = string.Empty;
            public string Qualification { get; set; } = string.Empty;
            public int? Experience { get; set; }
            public double ChargesPerVisit { get; set; }
            public double? Salary { get; set; }
            public int PatientsTreated { get; set; }
            public double? ReputeIndex { get; set; }
            public bool IsActive { get; set; }
            public string Gender { get; set; } = string.Empty;
            public DateOnly BirthDate { get; set; }
        }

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
            if (ViewType == "doctors")
            {
                Doctors = await _context.Doctors
                    .Include(d => d.DeptNoNavigation)
                    .Select(d => new DoctorViewModel
                    {
                        DoctorID = d.DoctorID,
                        Name = d.Name,
                        Phone = d.Phone,
                        Address = d.Address,
                        Specialization = d.Specialization,
                        DepartmentName = d.DeptNoNavigation.DeptName,
                        Qualification = d.Qualification,
                        Experience = d.Work_Experience,
                        ChargesPerVisit = d.Charges_Per_Visit,
                        Salary = d.MonthlySalary,
                        PatientsTreated = d.Patients_Treated,
                        ReputeIndex = d.ReputeIndex,
                        IsActive = d.status == 1,
                        Gender = d.Gender,
                        BirthDate = d.BirthDate
                    })
                    .ToListAsync();
            }
            else if (ViewType == "staff" || ViewType == "otherstaff")
            {
                Staff = await _context.OtherStaffs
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
}

