using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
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
        private readonly IS3StorageService _s3Service;
        private readonly ILogger<ManageClinicModel> _logger;

        public ManageClinicModel(
            HospitalDbContext context,
            IS3StorageService s3Service,
            ILogger<ManageClinicModel> logger)
        {
            _context = context;
            _s3Service = s3Service;
            _logger = logger;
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

                // Delete profile images from S3 before deleting from database
                await DeleteAllProfileImagesAsync(id);

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Remove profile images (DB) before login deletion
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM ProfileImages WHERE LoginID = {0}", id);

                    // Detach appointments from this doctor to preserve history
                    await _context.Database.ExecuteSqlRawAsync(
                        "UPDATE Appointment SET DoctorID = NULL WHERE DoctorID = {0}", id);

                    // Delete doctor record
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM Doctor WHERE DoctorID = {0}", id);

                    // Delete login record
                    await _context.Database.ExecuteSqlRawAsync(
                        "DELETE FROM LoginTable WHERE LoginID = {0}", id);

                    await transaction.CommitAsync();
                    SuccessMessage = $"Doctor '{doctorName}' has been deleted successfully.";
                }
                catch (Exception innerEx)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Transaction failed: {innerEx.Message}", innerEx);
                }
            }
            catch (Exception ex)
            {
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                ErrorMessage = $"Error deleting doctor: {errorMsg}";
                _logger.LogError(ex, "Error deleting doctor {DoctorID}", id);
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

                // Delete profile images from S3 before deleting from database
                await DeleteAllProfileImagesAsync(id);

                // Use a transaction to ensure all-or-nothing deletion
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Delete in correct order to handle FK constraints
                    // 1. ProfileImages (references LoginTable) - already deleted from S3 above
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
                _logger.LogError(ex, "Error deleting patient {PatientID}", id);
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

        /// <summary>
        /// Deletes all profile images from S3 for a given LoginID
        /// </summary>
        private async Task DeleteAllProfileImagesAsync(int loginId)
        {
            try
            {
                // Get all profile images (both active and inactive) for this user
                var profileImages = await _context.ProfileImages
                    .Where(p => p.LoginID == loginId)
                    .ToListAsync();

                if (!profileImages.Any())
                {
                    _logger.LogDebug("No profile images found for LoginID: {LoginID}", loginId);
                    return;
                }

                // Delete each image from S3
                foreach (var profileImage in profileImages)
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(profileImage.S3Key))
                        {
                            var deleted = await _s3Service.DeleteProfileImageAsync(profileImage.S3Key);
                            if (deleted)
                            {
                                _logger.LogInformation("Deleted profile image from S3. LoginID: {LoginID}, S3Key: {S3Key}", 
                                    loginId, profileImage.S3Key);
                            }
                            else
                            {
                                _logger.LogWarning("Failed to delete profile image from S3. LoginID: {LoginID}, S3Key: {S3Key}", 
                                    loginId, profileImage.S3Key);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log but don't fail - continue deleting other images
                        _logger.LogError(ex, "Error deleting profile image from S3. LoginID: {LoginID}, S3Key: {S3Key}", 
                            loginId, profileImage.S3Key);
                    }
                }

                _logger.LogInformation("Completed S3 cleanup for LoginID: {LoginID}. Deleted {Count} images", 
                    loginId, profileImages.Count);
            }
            catch (Exception ex)
            {
                // Log but don't fail the entire delete operation
                _logger.LogError(ex, "Error during S3 cleanup for LoginID: {LoginID}", loginId);
            }
        }
    }
}
