using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Web.Pages.Patient
{
    [Authorize(Roles = "Patient")]
    public class TakeAppointmentModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public TakeAppointmentModel(HospitalDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public int? SelectedDepartment { get; set; }

        [BindProperty]
        public AppointmentInput Input { get; set; } = new();

        public List<DepartmentViewModel> Departments { get; set; } = new();
        public List<DoctorViewModel> Doctors { get; set; } = new();

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class DepartmentViewModel
        {
            public int DeptNo { get; set; }
            public string DeptName { get; set; } = string.Empty;
            public string? Description { get; set; }
            public int DoctorCount { get; set; }
        }

        public class DoctorViewModel
        {
            public int DoctorID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Specialization { get; set; }
            public string Qualification { get; set; } = string.Empty;
            public int? WorkExperience { get; set; }
            public double ChargesPerVisit { get; set; }
            public double? ReputeIndex { get; set; }
            public int PatientsTreated { get; set; }
        }

        public class AppointmentInput
        {
            [Required]
            [Display(Name = "Doctor")]
            public int DoctorID { get; set; }

            [Required]
            [Display(Name = "Appointment Date & Time")]
            public DateTime AppointmentDateTime { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(9);
        }

        public async Task OnGetAsync()
        {
            await LoadDepartmentsAsync();

            if (SelectedDepartment.HasValue)
            {
                await LoadDoctorsAsync(SelectedDepartment.Value);
            }
        }

        public async Task<IActionResult> OnPostSelectDepartmentAsync(int deptNo)
        {
            return RedirectToPage(new { SelectedDepartment = deptNo });
        }

        public async Task<IActionResult> OnPostBookAppointmentAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadDepartmentsAsync();
                if (SelectedDepartment.HasValue)
                {
                    await LoadDoctorsAsync(SelectedDepartment.Value);
                }
                return Page();
            }

            try
            {
                // Get current patient ID from claims (try multiple claim names for compatibility)
                var userIdClaim = User.FindFirst("patient_id")?.Value 
                               ?? User.FindFirst("uid")?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int patientId))
                {
                    ErrorMessage = "Unable to identify patient. Please log in again.";
                    return RedirectToPage("/Account/Login");
                }

                // Check if patient already has a pending appointment with this doctor
                var existingAppointment = await _context.Appointments
                    .FirstOrDefaultAsync(a => a.PatientID == patientId 
                                           && a.DoctorID == Input.DoctorID 
                                           && a.Appointment_Status == 0);

                if (existingAppointment != null)
                {
                    ErrorMessage = "You already have a pending appointment with this doctor.";
                    await LoadDepartmentsAsync();
                    if (SelectedDepartment.HasValue)
                    {
                        await LoadDoctorsAsync(SelectedDepartment.Value);
                    }
                    return Page();
                }

                // Validate appointment date (must be in the future)
                if (Input.AppointmentDateTime <= DateTime.Now)
                {
                    ErrorMessage = "Appointment date must be in the future.";
                    await LoadDepartmentsAsync();
                    if (SelectedDepartment.HasValue)
                    {
                        await LoadDoctorsAsync(SelectedDepartment.Value);
                    }
                    return Page();
                }

                // Create new appointment - let the database generate AppointID
                var appointment = new Appointment
                {
                    DoctorID = Input.DoctorID,
                    PatientID = patientId,
                    Date = Input.AppointmentDateTime,
                    Appointment_Status = 0, // Pending
                    Bill_Status = "Unpaid",
                    DoctorNotification = 1, // New notification for doctor
                    PatientNotification = 0,
                    FeedbackStatus = 0
                };

                // Use raw SQL to insert and let DB handle identity
                await _context.Database.ExecuteSqlRawAsync(
                    @"INSERT INTO Appointment (DoctorID, PatientID, Date, Appointment_Status, Bill_Status, DoctorNotification, PatientNotification, FeedbackStatus) 
                      VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7})",
                    Input.DoctorID, patientId, Input.AppointmentDateTime, 0, "Unpaid", 1, 0, 0);

                // Get doctor name for success message
                var doctor = await _context.Doctors.FindAsync(Input.DoctorID);
                SuccessMessage = $"Appointment request sent to Dr. {doctor?.Name ?? "Doctor"} for {Input.AppointmentDateTime:MMM dd, yyyy h:mm tt}. Waiting for approval.";

                return RedirectToPage("/Patient/Appointments");
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error booking appointment: {ex.Message}";
                await LoadDepartmentsAsync();
                if (SelectedDepartment.HasValue)
                {
                    await LoadDoctorsAsync(SelectedDepartment.Value);
                }
                return Page();
            }
        }

        private async Task LoadDepartmentsAsync()
        {
            Departments = await _context.Departments
                .Select(d => new DepartmentViewModel
                {
                    DeptNo = d.DeptNo,
                    DeptName = d.DeptName,
                    Description = d.Description,
                    DoctorCount = d.Doctors.Count(doc => doc.status == 1)
                })
                .ToListAsync();
        }

        private async Task LoadDoctorsAsync(int deptNo)
        {
            Doctors = await _context.Doctors
                .Where(d => d.DeptNo == deptNo && d.status == 1)
                .Select(d => new DoctorViewModel
                {
                    DoctorID = d.DoctorID,
                    Name = d.Name,
                    Specialization = d.Specialization,
                    Qualification = d.Qualification,
                    WorkExperience = d.Work_Experience,
                    ChargesPerVisit = d.Charges_Per_Visit,
                    ReputeIndex = d.ReputeIndex,
                    PatientsTreated = d.Patients_Treated
                })
                .ToListAsync();
        }
    }
}

