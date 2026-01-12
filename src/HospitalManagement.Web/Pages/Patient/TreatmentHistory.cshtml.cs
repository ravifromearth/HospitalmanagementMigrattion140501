using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HospitalManagement.Web.Pages.Patient;

[Authorize(Policy = "PatientOnly")]
public class TreatmentHistoryModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly ILogger<TreatmentHistoryModel> _logger;

    public TreatmentHistoryModel(HospitalDbContext context, ILogger<TreatmentHistoryModel> logger)
    {
        _context = context;
        _logger = logger;
    }

    public string PatientName { get; set; } = string.Empty;
    public List<TreatmentRecord> TreatmentRecords { get; set; } = new();

    public class TreatmentRecord
    {
        public int AppointmentId { get; set; }
        public DateTime? Date { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string? Department { get; set; }
        public string? Disease { get; set; }
        public string? Progress { get; set; }
        public string? Prescription { get; set; }
        public double? BillAmount { get; set; }
        public string? BillStatus { get; set; }
        public int? Status { get; set; }
        public string StatusText => Status switch
        {
            0 => "Pending",
            1 => "Approved",
            2 => "Completed",
            3 => "Cancelled",
            _ => "Unknown"
        };
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var patientId))
        {
            return RedirectToPage("/Account/Login");
        }

        // Get patient info
        var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientID == patientId);
        if (patient == null)
        {
            return RedirectToPage("/Account/Login");
        }

        PatientName = patient.Name;

        // Get all treatment records (completed appointments)
        TreatmentRecords = await _context.Appointments
            .Include(a => a.Doctor)
                .ThenInclude(d => d!.DeptNoNavigation)
            .Where(a => a.PatientID == patientId && a.Appointment_Status == 2) // Only completed
            .OrderByDescending(a => a.Date)
            .Select(a => new TreatmentRecord
            {
                AppointmentId = a.AppointID,
                Date = a.Date,
                DoctorName = a.Doctor != null ? a.Doctor.Name : "Unknown",
                Department = a.Doctor != null && a.Doctor.DeptNoNavigation != null 
                    ? a.Doctor.DeptNoNavigation.DeptName : null,
                Disease = a.Disease,
                Progress = a.Progress,
                Prescription = a.Prescription,
                BillAmount = a.Bill_Amount,
                BillStatus = a.Bill_Status,
                Status = a.Appointment_Status
            })
            .ToListAsync();

        return Page();
    }
}
