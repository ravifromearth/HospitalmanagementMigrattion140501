using HospitalManagement.Application.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Interfaces
{
    /// <summary>
    /// Service interface for Appointment operations
    /// </summary>
    public interface IAppointmentService
    {
        /// <summary>
        /// Gets an appointment by ID
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>Appointment DTO or null</returns>
        Task<AppointmentDto> GetAppointmentByIdAsync(int id);

        /// <summary>
        /// Gets an appointment with treatment by ID
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>Appointment with treatment DTO or null</returns>
        Task<AppointmentWithTreatmentDto> GetAppointmentWithTreatmentByIdAsync(int id);

        /// <summary>
        /// Gets an appointment with bill by ID
        /// </summary>
        /// <param name="id">Appointment ID</param>
        /// <returns>Appointment with bill DTO or null</returns>
        Task<AppointmentWithBillDto> GetAppointmentWithBillByIdAsync(int id);

        /// <summary>
        /// Gets all available slots for a doctor
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <param name="patientId">Patient ID</param>
        /// <returns>List of available appointment slots</returns>
        Task<IEnumerable<AppointmentSlotDto>> GetAvailableSlotsAsync(int doctorId, int patientId);

        /// <summary>
        /// Creates a new appointment
        /// </summary>
        /// <param name="appointmentDto">Appointment data to create</param>
        /// <returns>Created appointment ID</returns>
        Task<int> CreateAppointmentAsync(CreateAppointmentDto appointmentDto);

        /// <summary>
        /// Updates an appointment status
        /// </summary>
        /// <param name="appointmentDto">Appointment data to update</param>
        /// <returns>True if updated successfully</returns>
        Task<bool> UpdateAppointmentStatusAsync(UpdateAppointmentDto appointmentDto);

        /// <summary>
        /// Deletes an appointment
        /// </summary>
        /// <param name="id">Appointment ID to delete</param>
        /// <returns>True if deleted successfully</returns>
        Task<bool> DeleteAppointmentAsync(int id);

        /// <summary>
        /// Gets all appointments for a patient
        /// </summary>
        /// <param name="patientId">Patient ID</param>
        /// <param name="status">Optional status filter</param>
        /// <returns>List of appointment DTOs</returns>
        Task<IEnumerable<AppointmentDto>> GetAppointmentsByPatientAsync(int patientId, string status = "");

        /// <summary>
        /// Gets all appointments for a doctor
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <param name="status">Optional status filter</param>
        /// <returns>List of appointment DTOs</returns>
        Task<IEnumerable<AppointmentDto>> GetAppointmentsByDoctorAsync(int doctorId, string status = "");

        /// <summary>
        /// Adds feedback for an appointment
        /// </summary>
        /// <param name="appointmentId">Appointment ID</param>
        /// <returns>True if feedback added successfully</returns>
        Task<bool> AddFeedbackAsync(int appointmentId);

        /// <summary>
        /// Gets pending feedback appointments for a patient
        /// </summary>
        /// <param name="patientId">Patient ID</param>
        /// <returns>List of appointment DTOs</returns>
        Task<IEnumerable<AppointmentDto>> GetPendingFeedbackAppointmentsAsync(int patientId);
    }

    /// <summary>
    /// DTO for available appointment slots
    /// </summary>
    public class AppointmentSlotDto
    {
        public int SlotId { get; set; }
        public string TimeSlot { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
    }
}