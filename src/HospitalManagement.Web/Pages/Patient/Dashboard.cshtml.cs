using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Pages.Patient
{
    [Authorize(Roles = "Patient")]
    public class DashboardModel : PageModel
    {
        private readonly IPatientService _patientService;

        public DashboardModel(IPatientService patientService)
        {
            _patientService = patientService;
        }

        public PatientDto Patient { get; set; } = null!;
        public AppointmentDto? CurrentAppointment { get; set; }
        public List<BillDto> RecentBills { get; set; } = new List<BillDto>();

        public async Task<IActionResult> OnGetAsync()
        {
            // Get patient ID from claims (try multiple claim names for compatibility)
            var patientIdClaim = User.Claims.FirstOrDefault(c => c.Type == "patient_id")
                              ?? User.Claims.FirstOrDefault(c => c.Type == "uid")
                              ?? User.Claims.FirstOrDefault(c => c.Type == "PatientId");
            
            if (patientIdClaim == null || !int.TryParse(patientIdClaim.Value, out var patientId))
            {
                return RedirectToPage("/Account/Login");
            }

            // Get patient information
            Patient = await _patientService.GetPatientByIdAsync(patientId);
            if (Patient == null)
            {
                return NotFound();
            }

            // Get current appointment
            CurrentAppointment = await _patientService.GetCurrentAppointmentAsync(patientId);

            // Get recent bills (limited to 5)
            var billHistory = await _patientService.GetBillHistoryAsync(patientId);
            RecentBills = billHistory.OrderByDescending(b => b.BillDate).Take(5).ToList();

            return Page();
        }
    }
}