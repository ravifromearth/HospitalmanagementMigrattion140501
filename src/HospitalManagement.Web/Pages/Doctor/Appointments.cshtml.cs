using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HospitalManagement.Web.Pages.Doctor;

[Authorize(Policy = "DoctorOnly")]
public class AppointmentsModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly ILogger<AppointmentsModel> _logger;

    public AppointmentsModel(HospitalDbContext context, ILogger<AppointmentsModel> logger)
    {
        _context = context;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)]
    public string Filter { get; set; } = "all";

    public List<AppointmentViewModel> Appointments { get; set; } = new();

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
            0 => "bg-warning text-dark",
            1 => "bg-primary",
            2 => "bg-success",
            3 => "bg-danger",
            _ => "bg-secondary"
        };
        public string? Disease { get; set; }
        public double? BillAmount { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var doctorId))
        {
            return RedirectToPage("/Account/Login");
        }

        var query = _context.Appointments
            .Include(a => a.Patient)
            .Where(a => a.DoctorID == doctorId);

        // Apply filter
        query = Filter.ToLower() switch
        {
            "pending" => query.Where(a => a.Appointment_Status == 0),
            "approved" => query.Where(a => a.Appointment_Status == 1),
            "completed" => query.Where(a => a.Appointment_Status == 2),
            "cancelled" => query.Where(a => a.Appointment_Status == 3),
            "today" => query.Where(a => a.Date != null && a.Date.Value.Date == DateTime.Today),
            _ => query
        };

        Appointments = await query
            .OrderByDescending(a => a.Date)
            .Select(a => new AppointmentViewModel
            {
                AppointmentId = a.AppointID,
                PatientId = a.PatientID,
                PatientName = a.Patient != null ? a.Patient.Name : "Unknown",
                PatientPhone = a.Patient != null ? a.Patient.Phone : null,
                Date = a.Date,
                Status = a.Appointment_Status,
                Disease = a.Disease,
                BillAmount = a.Bill_Amount
            })
            .ToListAsync();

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

        if (appointment != null)
        {
            appointment.Appointment_Status = 1;
            appointment.PatientNotification = 1;
            await _context.SaveChangesAsync();
            SuccessMessage = "Appointment approved!";
        }

        return RedirectToPage(new { Filter });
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

        if (appointment != null)
        {
            appointment.Appointment_Status = 3;
            appointment.PatientNotification = 1;
            await _context.SaveChangesAsync();
            SuccessMessage = "Appointment cancelled.";
        }

        return RedirectToPage(new { Filter });
    }
}
