using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Controllers
{
    /// <summary>
    /// Controller for appointment operations
    /// </summary>
    [Authorize]
    public class AppointmentsController : ApiControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        /// <summary>
        /// Get appointment by ID
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>Appointment details</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<AppointmentDto>> Get(int id)
        {
            var appointment = await _appointmentService.GetAppointmentByIdAsync(id);

            if (appointment == null)
            {
                return NotFound();
            }

            return Ok(appointment);
        }

        /// <summary>
        /// Get appointment with treatment by ID
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>Appointment with treatment details</returns>
        [HttpGet("{id}/with-treatment")]
        public async Task<ActionResult<AppointmentWithTreatmentDto>> GetWithTreatment(int id)
        {
            var appointment = await _appointmentService.GetAppointmentWithTreatmentByIdAsync(id);

            if (appointment == null)
            {
                return NotFound();
            }

            return Ok(appointment);
        }

        /// <summary>
        /// Get appointment with bill by ID
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>Appointment with bill details</returns>
        [HttpGet("{id}/with-bill")]
        public async Task<ActionResult<AppointmentWithBillDto>> GetWithBill(int id)
        {
            var appointment = await _appointmentService.GetAppointmentWithBillByIdAsync(id);

            if (appointment == null)
            {
                return NotFound();
            }

            return Ok(appointment);
        }

        /// <summary>
        /// Get available appointment slots for a doctor
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <param name="patientId">Patient ID</param>
        /// <returns>List of available slots</returns>
        [HttpGet("available-slots")]
        public async Task<ActionResult<IEnumerable<AppointmentSlotDto>>> GetAvailableSlots([FromQuery] int doctorId, [FromQuery] int patientId)
        {
            var slots = await _appointmentService.GetAvailableSlotsAsync(doctorId, patientId);
            return Ok(slots);
        }

        /// <summary>
        /// Create a new appointment
        /// </summary>
        /// <param name="appointmentDto">Appointment data</param>
        /// <returns>Created appointment ID</returns>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAppointmentDto appointmentDto)
        {
            var id = await _appointmentService.CreateAppointmentAsync(appointmentDto);
            return CreatedAtAction(nameof(Get), new { id }, new { id });
        }

        /// <summary>
        /// Update appointment status
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <param name="appointmentDto">Appointment data</param>
        /// <returns>No content</returns>
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateAppointmentDto appointmentDto)
        {
            if (id != appointmentDto.AppointmentId)
            {
                return BadRequest();
            }

            var result = await _appointmentService.UpdateAppointmentStatusAsync(appointmentDto);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Delete an appointment
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>No content</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _appointmentService.DeleteAppointmentAsync(id);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Get appointments by patient
        /// </summary>
        /// <param name="patientId">Patient ID</param>
        /// <param name="status">Optional status filter</param>
        /// <returns>List of appointments</returns>
        [HttpGet("by-patient/{patientId}")]
        public async Task<ActionResult<IEnumerable<AppointmentDto>>> GetByPatient(int patientId, [FromQuery] string status = "")
        {
            var appointments = await _appointmentService.GetAppointmentsByPatientAsync(patientId, status);
            return Ok(appointments);
        }

        /// <summary>
        /// Get appointments by doctor
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <param name="status">Optional status filter</param>
        /// <returns>List of appointments</returns>
        [HttpGet("by-doctor/{doctorId}")]
        public async Task<ActionResult<IEnumerable<AppointmentDto>>> GetByDoctor(int doctorId, [FromQuery] string status = "")
        {
            var appointments = await _appointmentService.GetAppointmentsByDoctorAsync(doctorId, status);
            return Ok(appointments);
        }

        /// <summary>
        /// Add feedback for an appointment
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>Success message</returns>
        [HttpPost("{id}/feedback")]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> AddFeedback(int id)
        {
            var result = await _appointmentService.AddFeedbackAsync(id);

            if (!result)
            {
                return NotFound();
            }

            return Ok(new { message = "Feedback added successfully" });
        }

        /// <summary>
        /// Get pending feedback appointments for a patient
        /// </summary>
        /// <param name="patientId">Patient ID</param>
        /// <returns>List of pending feedback appointments</returns>
        [HttpGet("pending-feedback/patient/{patientId}")]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<IEnumerable<AppointmentDto>>> GetPendingFeedback(int patientId)
        {
            var appointments = await _appointmentService.GetPendingFeedbackAppointmentsAsync(patientId);
            return Ok(appointments);
        }
    }
}