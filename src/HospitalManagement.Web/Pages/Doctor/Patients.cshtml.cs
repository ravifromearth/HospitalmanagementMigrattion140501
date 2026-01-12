using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HospitalManagement.Web.Pages.Doctor;

[Authorize(Policy = "DoctorOnly")]
public class PatientsModel : PageModel
{
    private readonly HospitalDbContext _context;
    private readonly IProfileImageService _profileImageService;
    private readonly ILogger<PatientsModel> _logger;

    public PatientsModel(
        HospitalDbContext context,
        IProfileImageService profileImageService,
        ILogger<PatientsModel> logger)
    {
        _context = context;
        _profileImageService = profileImageService;
        _logger = logger;
    }

    public List<PatientViewModel> Patients { get; set; } = new();

    public class PatientViewModel
    {
        public int PatientId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Gender { get; set; }
        public int? Age { get; set; }
        public int AppointmentCount { get; set; }
        public DateTime? LastVisit { get; set; }
        public string? ProfileImageUrl { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var loginIdClaim = User.FindFirst("LoginId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
        if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out var doctorId))
        {
            return RedirectToPage("/Account/Login");
        }

        // Get all unique patients who have had appointments with this doctor
        var patientIds = await _context.Appointments
            .Where(a => a.DoctorID == doctorId && a.PatientID.HasValue)
            .Select(a => a.PatientID!.Value)
            .Distinct()
            .ToListAsync();

        var patientsData = new List<PatientViewModel>();

        foreach (var patientId in patientIds)
        {
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.PatientID == patientId);
            if (patient == null) continue;

            var appointments = await _context.Appointments
                .Where(a => a.DoctorID == doctorId && a.PatientID == patientId)
                .ToListAsync();

            var profileImage = await _profileImageService.GetProfileImageAsync(patientId);

            patientsData.Add(new PatientViewModel
            {
                PatientId = patientId,
                Name = patient.Name,
                Phone = patient.Phone,
                Gender = patient.Gender == "M" ? "Male" : patient.Gender == "F" ? "Female" : patient.Gender,
                Age = DateTime.Today.Year - patient.BirthDate.Year,
                AppointmentCount = appointments.Count,
                LastVisit = appointments.OrderByDescending(a => a.Date).FirstOrDefault()?.Date,
                ProfileImageUrl = profileImage?.PreSignedUrl
            });
        }

        Patients = patientsData.OrderByDescending(p => p.LastVisit).ToList();

        return Page();
    }
}
