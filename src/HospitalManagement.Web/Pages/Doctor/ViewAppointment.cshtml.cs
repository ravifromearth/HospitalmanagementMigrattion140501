using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HospitalManagement.Web.Pages.Doctor;

[Authorize(Policy = "DoctorOnly")]
public class ViewAppointmentModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<ViewAppointmentModel> _logger;

    public ViewAppointmentModel(
        HospitalDbContext context,
        IProfileImageService profileImageService,
        ILogger<ViewAppointmentModel> logger)
    {
        _context = context;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    public int AppointmentId { get; set; }
    public DateTime? AppointmentDate { get; set; }
    public int? AppointmentStatus { get; set; }
    public string? Disease { get; set; }
    public string? Progress { get; set; }
    public string? Prescription { get; set; }
    public double? BillAmount { get; set; }
    public string? BillStatus { get; set; }

    // Patient Info
    public int? PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string? PatientPhone { get; set; }
    public string? PatientAddress { get; set; }
    public string? PatientGender { get; set; }
    public DateOnly? PatientBirthDate { get; set; }
    public string? PatientProfileImageUrl { get; set; }

    // Patient History
    public List<PatientHistoryItem> PatientHistory { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    // Form binding
    [BindProperty]
    public TreatmentInput Treatment { get; set; } = new();

    public class TreatmentInput
    {
        public int AppointmentId { get; set; }
        public string? Disease { get; set; }
        public string? Progress { get; set; }
        public string? Prescription { get; set; }
        public double? BillAmount { get; set; }
    }

    public class PatientHistoryItem
    {
        public int AppointmentId { get; set; }
        public DateTime? Date { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string? Disease { get; set; }
        public string? Progress { get; set; }
        public string? Prescription { get; set; }
        public double? BillAmount { get; set; }
        public int? Status { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var doctorId))
        {
            return RedirectToPage("/Account/Login");
        }

        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.AppointID == id && a.DoctorID == doctorId);

        if (appointment == null)
        {
            ErrorMessage = "Appointment not found.";
            return RedirectToPage("/Doctor/Dashboard");
        }

        // Load appointment details
        AppointmentId = appointment.AppointID;
        AppointmentDate = appointment.Date;
        AppointmentStatus = appointment.Appointment_Status;
        Disease = appointment.Disease;
        Progress = appointment.Progress;
        Prescription = appointment.Prescription;
        BillAmount = appointment.Bill_Amount;
        BillStatus = appointment.Bill_Status;

        // Load patient details
        if (appointment.Patient != null)
        {
            PatientId = appointment.PatientID;
            PatientName = appointment.Patient.Name;
            PatientPhone = appointment.Patient.Phone;
            PatientAddress = appointment.Patient.Address;
            PatientGender = appointment.Patient.Gender == "M" ? "Male" : 
                           appointment.Patient.Gender == "F" ? "Female" : appointment.Patient.Gender;
            PatientBirthDate = appointment.Patient.BirthDate;

            // Get patient profile image
            if (appointment.PatientID.HasValue)
            {
                var profileImage = await _profileImageService.GetProfileImageAsync(appointment.PatientID.Value);
                PatientProfileImageUrl = profileImage?.PreSignedUrl;
            }

            // Load patient history (all past appointments)
            PatientHistory = await _context.Appointments
                .Include(a => a.Doctor)
                .Where(a => a.PatientID == appointment.PatientID && a.AppointID != id)
                .OrderByDescending(a => a.Date)
                .Take(10)
                .Select(a => new PatientHistoryItem
                {
                    AppointmentId = a.AppointID,
                    Date = a.Date,
                    DoctorName = a.Doctor != null ? a.Doctor.Name : "Unknown",
                    Disease = a.Disease,
                    Progress = a.Progress,
                    Prescription = a.Prescription,
                    BillAmount = a.Bill_Amount,
                    Status = a.Appointment_Status
                })
                .ToListAsync();
        }

        // Pre-fill treatment form
        Treatment = new TreatmentInput
        {
            AppointmentId = id,
            Disease = Disease,
            Progress = Progress,
            Prescription = Prescription,
            BillAmount = BillAmount
        };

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
            return RedirectToPage("/Doctor/Dashboard");
        }

        appointment.Appointment_Status = 1; // Approved
        appointment.PatientNotification = 1;

        await _context.SaveChangesAsync();
        SuccessMessage = "Appointment approved successfully!";

        return RedirectToPage(new { id = appointmentId });
    }

    public async Task<IActionResult> OnPostSaveTreatmentAsync()
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var doctorId))
        {
            return RedirectToPage("/Account/Login");
        }

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.AppointID == Treatment.AppointmentId && a.DoctorID == doctorId);

        if (appointment == null)
        {
            ErrorMessage = "Appointment not found.";
            return RedirectToPage("/Doctor/Dashboard");
        }

        // Update treatment details
        appointment.Disease = Treatment.Disease;
        appointment.Progress = Treatment.Progress;
        appointment.Prescription = Treatment.Prescription;
        appointment.Bill_Amount = Treatment.BillAmount;
        appointment.Bill_Status = Treatment.BillAmount > 0 ? "Pending" : null;
        appointment.PatientNotification = 1;

        await _context.SaveChangesAsync();
        SuccessMessage = "Treatment details saved successfully!";
        _logger.LogInformation("Doctor {DoctorId} saved treatment for appointment {AppointmentId}", doctorId, Treatment.AppointmentId);

        return RedirectToPage(new { id = Treatment.AppointmentId });
    }

    public async Task<IActionResult> OnPostCompleteAsync(int appointmentId)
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
            return RedirectToPage("/Doctor/Dashboard");
        }

        appointment.Appointment_Status = 2; // Completed
        appointment.PatientNotification = 1;
        
        // Update doctor's patients treated count
        var doctor = await _context.Doctors.FindAsync(doctorId);
        if (doctor != null)
        {
            doctor.Patients_Treated++;
        }

        await _context.SaveChangesAsync();
        SuccessMessage = "Appointment marked as completed!";
        _logger.LogInformation("Doctor {DoctorId} completed appointment {AppointmentId}", doctorId, appointmentId);

        return RedirectToPage("/Doctor/Dashboard");
    }
}
