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
            _logger.LogWarning("Doctor not found for DoctorID: {DoctorID} (from LoginId claim)", doctorId);
            
            // Try to find doctor by LoginID if there's a mismatch
            var loginEntry = await _context.LoginTables.FirstOrDefaultAsync(l => l.LoginID == doctorId && l.Type == 2);
            if (loginEntry != null)
            {
                _logger.LogWarning("Found LoginTable entry but no matching Doctor record. LoginID: {LoginID}, Email: {Email}", 
                    loginEntry.LoginID, loginEntry.Email);
            }
            
            return RedirectToPage("/Account/Login");
        }
        
        _logger.LogInformation("Doctor found: DoctorID={DoctorID}, Name={Name}, LoginID from claim={LoginID}", 
            doctor.DoctorID, doctor.Name, doctorId);

        // Use the actual DoctorID from the database (in case LoginID != DoctorID)
        var actualDoctorId = doctor.DoctorID;
        if (actualDoctorId != doctorId)
        {
            _logger.LogWarning("DoctorID mismatch! LoginID from claim: {LoginID}, Actual DoctorID: {DoctorID}", 
                doctorId, actualDoctorId);
        }

        DoctorId = actualDoctorId; // Use actual DoctorID
        DoctorName = doctor.Name;
        Department = doctor.DeptNoNavigation?.DeptName;
        Specialization = doctor.Specialization;
        TotalPatients = doctor.Patients_Treated;

        // Get profile image (use LoginID for profile image lookup)
        var profileImage = await _profileImageService.GetProfileImageAsync(doctorId);
        ProfileImageUrl = profileImage?.PreSignedUrl;

        // Get appointments - use actual DoctorID from database
        var today = DateTime.Today;
        
        // Log for debugging
        _logger.LogInformation("Loading appointments for DoctorID: {DoctorID}, DoctorName: {DoctorName}", actualDoctorId, doctor.Name);
        
        var appointments = await _context.Appointments
            .Include(a => a.Patient)
            .Where(a => a.DoctorID == actualDoctorId)
            .ToListAsync();

        _logger.LogInformation("Found {Count} total appointments for DoctorID: {DoctorID}", appointments.Count, doctorId);
        _logger.LogInformation("Pending appointments: {PendingCount}, Today: {TodayCount}, Completed: {CompletedCount}",
            appointments.Count(a => a.Appointment_Status == 0),
            appointments.Count(a => a.Date?.Date == today),
            appointments.Count(a => a.Appointment_Status == 2));

        // Diagnostic: Check recent appointments for all doctors (for debugging)
        var recentAppointments = await _context.Appointments
            .Include(a => a.Doctor)
            .Include(a => a.Patient)
            .OrderByDescending(a => a.AppointID)
            .Take(10)
            .ToListAsync();
        
        _logger.LogInformation("Recent appointments (last 10):");
        foreach (var apt in recentAppointments)
        {
            _logger.LogInformation("  AppointID: {AppointID}, DoctorID: {DoctorID}, DoctorName: {DoctorName}, PatientID: {PatientID}, Status: {Status}, Date: {Date}",
                apt.AppointID, apt.DoctorID, apt.Doctor?.Name ?? "Unknown", apt.PatientID, apt.Appointment_Status, apt.Date);
        }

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
