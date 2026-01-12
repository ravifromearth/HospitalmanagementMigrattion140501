using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using HospitalManagement.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HospitalManagement.Web.Pages.Patient
{
    [Authorize(Roles = "Patient")]
    public class DashboardModel : PageModel
    {
        private readonly HospitalDbContext _context;
        private readonly IProfileImageService _profileImageService;

        public DashboardModel(
            HospitalDbContext context,
            IProfileImageService profileImageService)
        {
            _context = context;
            _profileImageService = profileImageService;
        }

        public PatientViewModel Patient { get; set; } = new();
        public AppointmentViewModel? CurrentAppointment { get; set; }
        public List<BillViewModel> RecentBills { get; set; } = new();
        public string ProfileImageUrl { get; set; } = string.Empty;

        public class PatientViewModel
        {
            public int PatientID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public string? Address { get; set; }
            public DateOnly BirthDate { get; set; }
            public string Gender { get; set; } = string.Empty;
            public int Age => DateTime.Today.Year - BirthDate.Year - 
                (DateTime.Today.DayOfYear < BirthDate.DayOfYear ? 1 : 0);
        }

        public class AppointmentViewModel
        {
            public int AppointID { get; set; }
            public string DoctorName { get; set; } = string.Empty;
            public DateTime? AppointmentDate { get; set; }
            public string Status { get; set; } = string.Empty;
        }

        public class BillViewModel
        {
            public DateTime BillDate { get; set; }
            public string DoctorName { get; set; } = string.Empty;
            public double Amount { get; set; }
            public bool IsPaid { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            // Get patient ID from claims - use LoginId claim
            var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            
            if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var patientId))
            {
                return RedirectToPage("/Account/Login");
            }

            // Get patient information
            var patient = await _context.Patients
                .Where(p => p.PatientID == patientId)
                .Select(p => new PatientViewModel
                {
                    PatientID = p.PatientID,
                    Name = p.Name,
                    Phone = p.Phone,
                    Address = p.Address,
                    BirthDate = p.BirthDate,
                    Gender = p.Gender
                })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return NotFound();
            }

            Patient = patient;

            // Get email from LoginTable
            var login = await _context.LoginTables.FindAsync(patientId);
            if (login != null)
            {
                Patient.Email = login.Email;
            }

            // Get profile image
            var profileImage = await _profileImageService.GetProfileImageAsync(patientId);
            ProfileImageUrl = profileImage?.PreSignedUrl ?? AvatarHelper.GetAvatarUrl(null, patientId);

            // Get current/pending appointment
            CurrentAppointment = await _context.Appointments
                .Where(a => a.PatientID == patientId && 
                           (a.Appointment_Status == 0 || a.Appointment_Status == 1))
                .OrderByDescending(a => a.Date)
                .Select(a => new AppointmentViewModel
                {
                    AppointID = a.AppointID,
                    DoctorName = a.Doctor != null ? a.Doctor.Name : "Unknown",
                    AppointmentDate = a.Date,
                    Status = a.Appointment_Status == 0 ? "Pending" : "Approved"
                })
                .FirstOrDefaultAsync();

            // Get recent bills from completed appointments
            RecentBills = await _context.Appointments
                .Where(a => a.PatientID == patientId && 
                           a.Appointment_Status == 2 && 
                           a.Bill_Amount != null)
                .OrderByDescending(a => a.Date)
                .Take(5)
                .Select(a => new BillViewModel
                {
                    BillDate = a.Date ?? DateTime.MinValue,
                    DoctorName = a.Doctor != null ? a.Doctor.Name : "Unknown",
                    Amount = a.Bill_Amount ?? 0,
                    IsPaid = a.Bill_Status == "Paid"
                })
                .ToListAsync();

            return Page();
        }
    }
}
