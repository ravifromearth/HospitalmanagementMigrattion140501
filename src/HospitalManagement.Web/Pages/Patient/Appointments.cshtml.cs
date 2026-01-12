using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Pages.Patient
{
    [Authorize(Roles = "Patient")]
    public class AppointmentsModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public AppointmentsModel(HospitalDbContext context)
        {
            _context = context;
        }

        public List<AppointmentViewModel> PendingAppointments { get; set; } = new();
        public List<AppointmentViewModel> ApprovedAppointments { get; set; } = new();
        public List<AppointmentViewModel> CompletedAppointments { get; set; } = new();

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class AppointmentViewModel
        {
            public int AppointID { get; set; }
            public string DoctorName { get; set; } = string.Empty;
            public string? DoctorSpecialization { get; set; }
            public string DepartmentName { get; set; } = string.Empty;
            public DateTime? AppointmentDate { get; set; }
            public int Status { get; set; }
            public string StatusText => Status switch
            {
                0 => "Pending",
                1 => "Approved",
                2 => "Completed",
                3 => "Cancelled",
                _ => "Unknown"
            };
            public double? BillAmount { get; set; }
            public string? BillStatus { get; set; }
            public string? Disease { get; set; }
            public string? Prescription { get; set; }
            public bool HasNotification { get; set; }
        }

        public async Task OnGetAsync()
        {
            // Get patient ID from LoginId claim (Patient's LoginID = PatientID)
            var loginIdClaim = User.FindFirst("LoginId") 
                            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out int patientId))
            {
                return;
            }

            var appointments = await _context.Appointments
                .Include(a => a.Doctor)
                    .ThenInclude(d => d!.DeptNoNavigation)
                .Where(a => a.PatientID == patientId)
                .OrderByDescending(a => a.Date)
                .Select(a => new AppointmentViewModel
                {
                    AppointID = a.AppointID,
                    DoctorName = a.Doctor != null ? a.Doctor.Name : "Unknown",
                    DoctorSpecialization = a.Doctor != null ? a.Doctor.Specialization : null,
                    DepartmentName = a.Doctor != null && a.Doctor.DeptNoNavigation != null 
                        ? a.Doctor.DeptNoNavigation.DeptName : "Unknown",
                    AppointmentDate = a.Date,
                    Status = a.Appointment_Status ?? 0,
                    BillAmount = a.Bill_Amount,
                    BillStatus = a.Bill_Status,
                    Disease = a.Disease,
                    Prescription = a.Prescription,
                    HasNotification = a.PatientNotification == 1
                })
                .ToListAsync();

            PendingAppointments = appointments.Where(a => a.Status == 0).ToList();
            ApprovedAppointments = appointments.Where(a => a.Status == 1).ToList();
            CompletedAppointments = appointments.Where(a => a.Status == 2).ToList();

            // Clear patient notifications
            var notifiedAppointments = await _context.Appointments
                .Where(a => a.PatientID == patientId && a.PatientNotification == 1)
                .ToListAsync();

            foreach (var appointment in notifiedAppointments)
            {
                appointment.PatientNotification = 0;
            }
            await _context.SaveChangesAsync();
        }

        public async Task<IActionResult> OnPostCancelAsync(int appointId)
        {
            // Get patient ID from LoginId claim
            var loginIdClaim = User.FindFirst("LoginId") 
                            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out int patientId))
            {
                return RedirectToPage("/Account/Login");
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointID == appointId && a.PatientID == patientId);

            if (appointment == null)
            {
                ErrorMessage = "Appointment not found.";
                return RedirectToPage();
            }

            if (appointment.Appointment_Status != 0)
            {
                ErrorMessage = "Only pending appointments can be cancelled.";
                return RedirectToPage();
            }

            // Delete the appointment
            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();

            SuccessMessage = "Appointment cancelled successfully.";
            return RedirectToPage();
        }
    }
}

