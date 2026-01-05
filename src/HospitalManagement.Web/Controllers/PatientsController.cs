using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Controllers
{
    /// <summary>
    /// Controller for patient operations
    /// </summary>
    [Authorize]
    public class PatientsController : ApiControllerBase
    {
        private readonly IPatientService _patientService;

        public PatientsController(IPatientService patientService)
        {
            _patientService = patientService;
        }

        /// <summary>
        /// Get all patients
        /// </summary>
        /// <param name="searchQuery">Optional search query</param>
        /// <returns>List of patients</returns>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<PatientDto>>> GetAll([FromQuery] string searchQuery = "")
        {
            var patients = await _patientService.GetAllPatientsAsync(searchQuery);
            return Ok(patients);
        }

        /// <summary>
        /// Get patient by ID
        /// </summary>
        /// <param name="id">Patient ID</param>
        /// <returns>Patient details</returns>
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Doctor,Patient")]
        public async Task<ActionResult<PatientDto>> Get(int id)
        {
            var patient = await _patientService.GetPatientByIdAsync(id);

            if (patient == null)
            {
                return NotFound();
            }

            return Ok(patient);
        }

        /// <summary>
        /// Create a new patient
        /// </summary>
        /// <param name="patientDto">Patient data</param>
        /// <returns>Created patient ID</returns>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Create([FromBody] CreatePatientDto patientDto)
        {
            var id = await _patientService.CreatePatientAsync(patientDto);
            return CreatedAtAction(nameof(Get), new { id }, new { id });
        }

        /// <summary>
        /// Update a patient
        /// </summary>
        /// <param name="id">Patient ID</param>
        /// <param name="patientDto">Patient data</param>
        /// <returns>No content</returns>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Patient")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePatientDto patientDto)
        {
            if (id != patientDto.PatientId)
            {
                return BadRequest();
            }

            var result = await _patientService.UpdatePatientAsync(patientDto);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Delete a patient
        /// </summary>
        /// <param name="id">Patient ID</param>
        /// <returns>No content</returns>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _patientService.DeletePatientAsync(id);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Get patient's current appointment
        /// </summary>
        /// <param name="id">Patient ID</param>
        /// <returns>Current appointment</returns>
        [HttpGet("{id}/current-appointment")]
        [Authorize(Roles = "Admin,Doctor,Patient")]
        public async Task<ActionResult<AppointmentDto>> GetCurrentAppointment(int id)
        {
            var appointment = await _patientService.GetCurrentAppointmentAsync(id);
            return Ok(appointment);
        }

        /// <summary>
        /// Get patient's treatment history
        /// </summary>
        /// <param name="id">Patient ID</param>
        /// <returns>Treatment history</returns>
        [HttpGet("{id}/treatment-history")]
        [Authorize(Roles = "Admin,Doctor,Patient")]
        public async Task<ActionResult<IEnumerable<TreatmentHistoryDto>>> GetTreatmentHistory(int id)
        {
            var history = await _patientService.GetTreatmentHistoryAsync(id);
            return Ok(history);
        }

        /// <summary>
        /// Get patient's bill history
        /// </summary>
        /// <param name="id">Patient ID</param>
        /// <returns>Bill history</returns>
        [HttpGet("{id}/bill-history")]
        [Authorize(Roles = "Admin,Doctor,Patient")]
        public async Task<ActionResult<IEnumerable<BillDto>>> GetBillHistory(int id)
        {
            var bills = await _patientService.GetBillHistoryAsync(id);
            return Ok(bills);
        }
    }
}