using HospitalManagement.Application.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Interfaces
{
    /// <summary>
    /// Service interface for Doctor operations
    /// </summary>
    public interface IDoctorService
    {
        /// <summary>
        /// Gets all doctors
        /// </summary>
        /// <param name="searchQuery">Optional search query to filter doctors</param>
        /// <returns>List of doctor DTOs</returns>
        Task<IEnumerable<DoctorDto>> GetAllDoctorsAsync(string searchQuery = "");

        /// <summary>
        /// Gets doctors by department
        /// </summary>
        /// <param name="departmentName">Department name</param>
        /// <returns>List of doctor DTOs</returns>
        Task<IEnumerable<DoctorDto>> GetDoctorsByDepartmentAsync(string departmentName);

        /// <summary>
        /// Gets a doctor by ID
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>Doctor DTO or null</returns>
        Task<DoctorDto> GetDoctorByIdAsync(int id);

        /// <summary>
        /// Gets a doctor by email
        /// </summary>
        /// <param name="email">Doctor email</param>
        /// <returns>Doctor DTO or null</returns>
        Task<DoctorDto> GetDoctorByEmailAsync(string email);

        /// <summary>
        /// Gets a doctor's profile information
        /// </summary>
        /// <param name="id">Doctor ID</param>
        /// <returns>Doctor profile DTO or null</returns>
        Task<DoctorProfileDto> GetDoctorProfileAsync(int id);

        /// <summary>
        /// Creates a new doctor
        /// </summary>
        /// <param name="doctorDto">Doctor data to create</param>
        /// <returns>Created doctor ID</returns>
        Task<int> CreateDoctorAsync(CreateDoctorDto doctorDto);

        /// <summary>
        /// Updates a doctor
        /// </summary>
        /// <param name="doctorDto">Doctor data to update</param>
        /// <returns>True if updated successfully</returns>
        Task<bool> UpdateDoctorAsync(UpdateDoctorDto doctorDto);

        /// <summary>
        /// Deletes a doctor (sets status to inactive)
        /// </summary>
        /// <param name="id">Doctor ID to delete</param>
        /// <returns>True if deleted successfully</returns>
        Task<bool> DeleteDoctorAsync(int id);

        /// <summary>
        /// Gets pending appointments for a doctor
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <returns>List of appointment DTOs</returns>
        Task<IEnumerable<AppointmentDto>> GetPendingAppointmentsAsync(int doctorId);

        /// <summary>
        /// Gets today's appointments for a doctor
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <returns>List of appointment with treatment DTOs</returns>
        Task<IEnumerable<AppointmentWithTreatmentDto>> GetTodaysAppointmentsAsync(int doctorId);

        /// <summary>
        /// Updates the prescription for an appointment
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <param name="appointmentId">Appointment ID</param>
        /// <param name="treatmentHistoryDto">Treatment history data to update</param>
        /// <returns>True if updated successfully</returns>
        Task<bool> UpdatePrescriptionAsync(int doctorId, int appointmentId, UpdateTreatmentHistoryDto treatmentHistoryDto);

        /// <summary>
        /// Gets all patients treated by a doctor
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <returns>List of patient history DTOs</returns>
        Task<IEnumerable<TreatmentHistoryDto>> GetPatientHistoryAsync(int doctorId);

        /// <summary>
        /// Generates a bill for an appointment
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <param name="appointmentId">Appointment ID</param>
        /// <param name="amount">Bill amount</param>
        /// <returns>Created bill ID</returns>
        Task<int> GenerateBillAsync(int doctorId, int appointmentId, decimal amount);

        /// <summary>
        /// Updates a bill's payment status
        /// </summary>
        /// <param name="doctorId">Doctor ID</param>
        /// <param name="billId">Bill ID</param>
        /// <param name="isPaid">New payment status</param>
        /// <returns>True if updated successfully</returns>
        Task<bool> UpdateBillPaymentAsync(int doctorId, int billId, bool isPaid);
    }
}