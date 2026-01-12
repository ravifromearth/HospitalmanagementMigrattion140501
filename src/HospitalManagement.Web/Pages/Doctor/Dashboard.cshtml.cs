using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HospitalManagement.Web.Pages.Doctor;

[Authorize(Policy = "DoctorOnly")]
public class DashboardModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<DashboardModel> _logger;

    public DashboardModel(
        HospitalDbContext context,
        IProfileImageService profileImageService,
        ILogger<DashboardModel> logger)
    {
        _context = context;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? Specialization { get; set; }
    public string? ProfileImageUrl { get; set; }
    public int TotalPatients { get; set; }
    public int PendingAppointments { get; set; }
    public int TodayAppointments { get; set; }
    public int CompletedAppointments { get; set; }

    public List<AppointmentViewModel> PendingAppointmentsList { get; set; } = new();
    public List<AppointmentViewModel> TodayAppointmentsList { get; set; } = new();
    public List<AppointmentViewModel> RecentAppointments { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public class AppointmentViewModel
    {
        public int AppointmentId { get; set; }
        public int? PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string? PatientPhone { get; set; }
        public DateTime? Date { get; set; }
        public int? Status { get; set; }
        public string StatusText => Status switch
        {
            0 => "Pending",
            1 => "Approved",
            2 => "Completed",
            3 => "Cancelled",
            _ => "Unknown"
        };
        public string StatusBadgeClass => Status switch
        {
            0 => "bg-warning",
            1 => "bg-primary",
            2 => "bg-success",
            3 => "bg-danger",
            _ => "bg-secondary"
        };
        public string? Disease { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var doctorId))
        {
            return RedirectToPage("/Account/Login");
        }

        // Load doctor info
        var doctor = await _context.Doctors
            .Include(d => d.DeptNoNavigation)
            .FirstOrDefaultAsync(d => d.DoctorID == doctorId);

        if (doctor == null)
        {
            return RedirectToPage("/Account/Login");
        }

        DoctorId = doctorId;
        DoctorName = doctor.Name;
        Department = doctor.DeptNoNavigation?.DeptName;
        Specialization = doctor.Specialization;
        TotalPatients = doctor.Patients_Treated;

        // Get profile image
        var profileImage = await _profileImageService.GetProfileImageAsync(doctorId);
        ProfileImageUrl = profileImage?.PreSignedUrl;

        // Get appointments
        var today = DateTime.Today;
        var appointments = await _context.Appointments
            .Include(a => a.Patient)
            .Where(a => a.DoctorID == doctorId)
            .ToListAsync();

        PendingAppointments = appointments.Count(a => a.Appointment_Status == 0);
        TodayAppointments = appointments.Count(a => a.Date?.Date == today);
        CompletedAppointments = appointments.Count(a => a.Appointment_Status == 2);

        // Pending appointments for approval
        PendingAppointmentsList = appointments
            .Where(a => a.Appointment_Status == 0)
            .OrderBy(a => a.Date)
            .Take(10)
            .Select(a => new AppointmentViewModel
            {
                AppointmentId = a.AppointID,
                PatientId = a.PatientID,
                PatientName = a.Patient?.Name ?? "Unknown",
                PatientPhone = a.Patient?.Phone,
                Date = a.Date,
                Status = a.Appointment_Status,
                Disease = a.Disease
            })
            .ToList();

        // Today's appointments
        TodayAppointmentsList = appointments
            .Where(a => a.Date?.Date == today && a.Appointment_Status != 3)
            .OrderBy(a => a.Date)
            .Select(a => new AppointmentViewModel
            {
                AppointmentId = a.AppointID,
                PatientId = a.PatientID,
                PatientName = a.Patient?.Name ?? "Unknown",
                PatientPhone = a.Patient?.Phone,
                Date = a.Date,
                Status = a.Appointment_Status,
                Disease = a.Disease
            })
            .ToList();

        // Recent appointments (last 5 completed)
        RecentAppointments = appointments
            .Where(a => a.Appointment_Status == 2)
            .OrderByDescending(a => a.Date)
            .Take(5)
            .Select(a => new AppointmentViewModel
            {
                AppointmentId = a.AppointID,
                PatientId = a.PatientID,
                PatientName = a.Patient?.Name ?? "Unknown",
                PatientPhone = a.Patient?.Phone,
                Date = a.Date,
                Status = a.Appointment_Status,
                Disease = a.Disease
            })
            .ToList();

        return Page();
    }

    public async Task<IActionResult> OnPostApproveAsync(int appointmentId)
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var doctorId))
        {
            return RedirectToPage("/Account/Login");
        }

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.AppointID == appointmentId && a.DoctorID == doctorId);

        if (appointment == null)
        {
            ErrorMessage = "Appointment not found.";
            return RedirectToPage();
        }

        appointment.Appointment_Status = 1; // Approved
        appointment.DoctorNotification = 1;
        appointment.PatientNotification = 1;

        await _context.SaveChangesAsync();

        SuccessMessage = "Appointment approved successfully!";
        _logger.LogInformation("Doctor {DoctorId} approved appointment {AppointmentId}", doctorId, appointmentId);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(int appointmentId)
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var doctorId))
        {
            return RedirectToPage("/Account/Login");
        }

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.AppointID == appointmentId && a.DoctorID == doctorId);

        if (appointment == null)
        {
            ErrorMessage = "Appointment not found.";
            return RedirectToPage();
        }

        appointment.Appointment_Status = 3; // Cancelled/Rejected
        appointment.PatientNotification = 1;

        await _context.SaveChangesAsync();

        SuccessMessage = "Appointment rejected.";
        _logger.LogInformation("Doctor {DoctorId} rejected appointment {AppointmentId}", doctorId, appointmentId);

        return RedirectToPage();
    }
}
