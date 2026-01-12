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

                var doctorName = doctor.Name;

                // Soft delete - update status to 0 (inactive)
                // Database triggers prevent hard delete
                await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE Doctor SET status = 0 WHERE DoctorID = {0}", id);

                SuccessMessage = $"Doctor '{doctorName}' has been deactivated successfully.";
            }
            catch (Exception ex)
            {
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                ErrorMessage = $"Error deactivating doctor: {errorMsg}";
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

                var patientName = patient.Name;

                // Use a transaction to ensure all-or-nothing deletion
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Delete in correct order to handle FK constraints
                    // 1. ProfileImages (references LoginTable)
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM ProfileImages WHERE LoginID = {0}", id);
                    
                    // 2. Appointments (references Patient)
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM Appointment WHERE PatientID = {0}", id);
                    
                    // 3. Patient (references LoginTable)
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM Patient WHERE PatientID = {0}", id);
                    
                    // 4. LoginTable
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM LoginTable WHERE LoginID = {0}", id);

                    await transaction.CommitAsync();
                    SuccessMessage = $"Patient '{patientName}' has been deleted successfully.";
                }
                catch (Exception innerEx)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Transaction failed: {innerEx.Message}", innerEx);
                }
            }
            catch (Exception ex)
            {
                // Get inner exception message if available
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                ErrorMessage = $"Error deleting patient: {errorMsg}";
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

                var staffName = staff.Name;

                // Use raw SQL to delete (staff don't have login accounts)
                await _context.Database.ExecuteSqlRawAsync(
                    "DELETE FROM OtherStaff WHERE StaffID = {0}", id);

                SuccessMessage = $"Staff member '{staffName}' has been deleted successfully.";
            }
            catch (Exception ex)
            {
                // Get inner exception message if available
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                ErrorMessage = $"Error deleting staff: {errorMsg}";
            }

            return RedirectToPage(new { viewType = "staff" });
        }

        private async Task LoadDataAsync()
        {
            if (ViewType == "doctors")
            {
                Doctors = await _context.Doctors
                    .Include(d => d.DeptNoNavigation)
                    .Where(d => d.status == 1) // Only show active doctors
                    .Select(d => new DoctorViewModel
                    {
                        DoctorID = d.DoctorID,
                        Name = d.Name,
                        Phone = d.Phone,
                        Address = d.Address,
                        Specialization = d.Specialization,
                        DepartmentName = d.DeptNoNavigation != null ? d.DeptNoNavigation.DeptName : "N/A",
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
