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

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        // Selected item for viewing details
        public DoctorViewModel? SelectedDoctor { get; set; }
        public PatientViewModel? SelectedPatient { get; set; }
        public StaffViewModel? SelectedStaff { get; set; }

        public IList<DoctorViewModel> Doctors { get; set; } = new List<DoctorViewModel>();
        public IList<StaffViewModel> Staff { get; set; } = new List<StaffViewModel>();
        public IList<PatientViewModel> Patients { get; set; } = new List<PatientViewModel>();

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

        public class PatientViewModel
        {
            public int PatientID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Phone { get; set; }
            public string? Address { get; set; }
            public string Gender { get; set; } = string.Empty;
            public DateOnly? BirthDate { get; set; }
            public string? Email { get; set; }
        }

        public async Task OnGetAsync(int? selectId = null)
        {
            await LoadDataAsync();

            // If a specific item is selected, load its details
            if (selectId.HasValue)
            {
                if (ViewType == "doctors")
                {
                    SelectedDoctor = Doctors.FirstOrDefault(d => d.DoctorID == selectId);
                }
                else if (ViewType == "patients")
                {
                    SelectedPatient = Patients.FirstOrDefault(p => p.PatientID == selectId);
                }
                else if (ViewType == "staff")
                {
                    SelectedStaff = Staff.FirstOrDefault(s => s.StaffID == selectId);
                }
            }
        }

        public async Task<IActionResult> OnPostDeleteDoctorAsync(int id)
        {
            try
            {
                var doctor = await _context.Doctors.FindAsync(id);
                if (doctor == null)
                {
                    ErrorMessage = "Doctor not found.";
                    return RedirectToPage(new { viewType = "doctors" });
                }

                // Check for active appointments
                var hasAppointments = await _context.Appointments
                    .AnyAsync(a => a.DoctorID == id && (a.Appointment_Status == 0 || a.Appointment_Status == 1));

                if (hasAppointments)
                {
                    ErrorMessage = "Cannot delete doctor with pending or active appointments.";
                    return RedirectToPage(new { viewType = "doctors" });
                }

                // Delete from LoginTable as well
                var login = await _context.LoginTables.FindAsync(id);
                if (login != null)
                {
                    _context.LoginTables.Remove(login);
                }

                _context.Doctors.Remove(doctor);
                await _context.SaveChangesAsync();

                SuccessMessage = $"Doctor '{doctor.Name}' has been deleted successfully.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error deleting doctor: {ex.Message}";
            }

            return RedirectToPage(new { viewType = "doctors" });
        }

        public async Task<IActionResult> OnPostDeletePatientAsync(int id)
        {
            try
            {
                var patient = await _context.Patients.FindAsync(id);
                if (patient == null)
                {
                    ErrorMessage = "Patient not found.";
                    return RedirectToPage(new { viewType = "patients" });
                }

                // Check for active appointments
                var hasAppointments = await _context.Appointments
                    .AnyAsync(a => a.PatientID == id && (a.Appointment_Status == 0 || a.Appointment_Status == 1));

                if (hasAppointments)
                {
                    ErrorMessage = "Cannot delete patient with pending or active appointments.";
                    return RedirectToPage(new { viewType = "patients" });
                }

                // Delete from LoginTable as well
                var login = await _context.LoginTables.FindAsync(id);
                if (login != null)
                {
                    _context.LoginTables.Remove(login);
                }

                _context.Patients.Remove(patient);
                await _context.SaveChangesAsync();

                SuccessMessage = $"Patient '{patient.Name}' has been deleted successfully.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error deleting patient: {ex.Message}";
            }

            return RedirectToPage(new { viewType = "patients" });
        }

        public async Task<IActionResult> OnPostDeleteStaffAsync(int id)
        {
            try
            {
                var staff = await _context.OtherStaffs.FindAsync(id);
                if (staff == null)
                {
                    ErrorMessage = "Staff member not found.";
                    return RedirectToPage(new { viewType = "staff" });
                }

                _context.OtherStaffs.Remove(staff);
                await _context.SaveChangesAsync();

                SuccessMessage = $"Staff member '{staff.Name}' has been deleted successfully.";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error deleting staff: {ex.Message}";
            }

            return RedirectToPage(new { viewType = "staff" });
        }

        private async Task LoadDataAsync()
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
            else if (ViewType == "patients")
            {
                var patients = await _context.Patients.ToListAsync();
                var logins = await _context.LoginTables.Where(l => l.Type == 1).ToListAsync();

                Patients = patients.Select(p => new PatientViewModel
                {
                    PatientID = p.PatientID,
                    Name = p.Name,
                    Phone = p.Phone,
                    Address = p.Address,
                    Gender = p.Gender,
                    BirthDate = p.BirthDate,
                    Email = logins.FirstOrDefault(l => l.LoginID == p.PatientID)?.Email
                }).ToList();
            }
            else if (ViewType == "staff")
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
