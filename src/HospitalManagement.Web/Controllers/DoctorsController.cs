using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Controllers
{
    /// <summary>
    /// Controller for doctor operations
    /// </summary>
    [Authorize]
    public class DoctorsController : ApiControllerBase
    {
        private readonly IDoctorService _doctorService;

        public DoctorsController(IDoctorService doctorService)
        {
            _doctorService = doctorService;
        }

        /// <summary>
        /// Get all doctors
        /// </summary>
        /// <param name="searchQuery">Optional search query</param>
        /// <returns>List of doctors</returns>
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<DoctorDto>>> GetAll([FromQuery] string searchQuery = "")
        {
            var doctors = await _doctorService.GetAllDoctorsAsync(searchQuery);
            return Ok(doctors);
        }

        /// <summary>
        /// Get doctors by department
        /// </summary>
        /// <param name="departmentName">Department name</param>
        /// <returns>List of doctors</returns>
        [HttpGet("by-department/{departmentName}")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<DoctorDto>>> GetByDepartment(string departmentName)
        {
            var doctors = await _doctorService.GetDoctorsByDepartmentAsync(departmentName);
            return Ok(doctors);
        }

        /// <summary>
        /// Get doctor by ID
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>Doctor details</returns>
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<DoctorDto>> Get(int id)
        {
            var doctor = await _doctorService.GetDoctorByIdAsync(id);

            if (doctor == null)
            {
                return NotFound();
            }

            return Ok(doctor);
        }

        /// <summary>
        /// Get doctor's profile
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>Doctor profile</returns>
        [HttpGet("{id}/profile")]
        [AllowAnonymous]
        public async Task<ActionResult<DoctorProfileDto>> GetProfile(int id)
        {
            var profile = await _doctorService.GetDoctorProfileAsync(id);

            if (profile == null)
            {
                return NotFound();
            }

            return Ok(profile);
        }

        /// <summary>
        /// Create a new doctor
        /// </summary>
        /// <param name="doctorDto">Doctor data</param>
        /// <returns>Created doctor ID</returns>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] CreateDoctorDto doctorDto)
        {
            var id = await _doctorService.CreateDoctorAsync(doctorDto);
            return CreatedAtAction(nameof(Get), new { id }, new { id });
        }

        /// <summary>
        /// Update a doctor
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <param name="doctorDto">Doctor data</param>
        /// <returns>No content</returns>
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateDoctorDto doctorDto)
        {
            if (id != doctorDto.DoctorId)
            {
                return BadRequest();
            }

            var result = await _doctorService.UpdateDoctorAsync(doctorDto);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Delete a doctor
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>No content</returns>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _doctorService.DeleteDoctorAsync(id);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Get pending appointments for a doctor
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>List of pending appointments</returns>
        [HttpGet("{id}/pending-appointments")]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<ActionResult<IEnumerable<AppointmentDto>>> GetPendingAppointments(int id)
        {
            var appointments = await _doctorService.GetPendingAppointmentsAsync(id);
            return Ok(appointments);
        }

        /// <summary>
        /// Get today's appointments for a doctor
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>List of today's appointments</returns>
        [HttpGet("{id}/todays-appointments")]
        [Authorize(Roles = "Admin,Doctor")]
        public async Task<ActionResult<IEnumerable<AppointmentWithTreatmentDto>>> GetTodaysAppointments(int id)
        {
            var appointments = await _doctorService.GetTodaysAppointmentsAsync(id);
            return Ok(appointments);
        }

        /// <summary>
        /// Update prescription for an appointment
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <param name="appointmentId">Appointment ID</param>
        /// <param name="treatmentDto">Treatment data</param>
        /// <returns>No content</returns>
        [HttpPut("{id}/appointments/{appointmentId}/prescription")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> UpdatePrescription(int id, int appointmentId, [FromBody] UpdateTreatmentHistoryDto treatmentDto)
        {
            var result = await _doctorService.UpdatePrescriptionAsync(id, appointmentId, treatmentDto);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Get patient history for a doctor
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>List of patient treatment histories</returns>
        [HttpGet("{id}/patient-history")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<IEnumerable<TreatmentHistoryDto>>> GetPatientHistory(int id)
        {
            var history = await _doctorService.GetPatientHistoryAsync(id);
            return Ok(history);
        }

        /// <summary>
        /// Generate a bill for an appointment
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <param name="appointmentId">Appointment ID</param>
        /// <param name="amount">Bill amount</param>
        /// <returns>Created bill ID</returns>
        [HttpPost("{id}/appointments/{appointmentId}/bill")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> GenerateBill(int id, int appointmentId, [FromBody] decimal amount)
        {
            var billId = await _doctorService.GenerateBillAsync(id, appointmentId, amount);
            return Ok(new { billId });
        }

        /// <summary>
        /// Update bill payment status
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <param name="billId">Bill ID</param>
        /// <param name="isPaid">Payment status</param>
        /// <returns>No content</returns>
        [HttpPut("{id}/bills/{billId}/payment")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> UpdateBillPayment(int id, int billId, [FromBody] bool isPaid)
        {
            var result = await _doctorService.UpdateBillPaymentAsync(id, billId, isPaid);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}