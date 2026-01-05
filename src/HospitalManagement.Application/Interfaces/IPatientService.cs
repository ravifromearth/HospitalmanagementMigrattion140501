using HospitalManagement.Application.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Interfaces
{
    /// <summary>
    /// Service interface for Patient operations
    /// </summary>
    public interface IPatientService
    {
        /// <summary>
        /// Gets all patients
        /// </summary>
        /// <param name="searchQuery">Optional search query to filter patients</param>
        /// <returns>List of patient DTOs</returns>
        Task<IEnumerable<PatientDto>> GetAllPatientsAsync(string searchQuery = "");

        /// <summary>
        /// Gets a patient by ID
        /// </summary>
        /// <param name="id">Patient ID</param>
        /// <returns>Patient DTO or null</returns>
        Task<PatientDto> GetPatientByIdAsync(int id);

        /// <summary>
        /// Gets a patient by email
        /// </summary>
        /// <param name="email">Patient email</param>
        /// <returns>Patient DTO or null</returns>
        Task<PatientDto> GetPatientByEmailAsync(string email);

        /// <summary>
        /// Creates a new patient
        /// </summary>
        /// <param name="patientDto">Patient data to create</param>
        /// <returns>Created patient ID</returns>
        Task<int> CreatePatientAsync(CreatePatientDto patientDto);

        /// <summary>
        /// Updates a patient
        /// </summary>
        /// <param name="patientDto">Patient data to update</param>
        /// <returns>True if updated successfully</returns>
        Task<bool> UpdatePatientAsync(UpdatePatientDto patientDto);

        /// <summary>
        /// Deletes a patient
        /// </summary>
        /// <param name="id">Patient ID to delete</param>
        /// <returns>True if deleted successfully</returns>
        Task<bool> DeletePatientAsync(int id);

        /// <summary>
        /// Gets patient's current appointment
        /// </summary>
        /// <param name="patientId">Patient ID</param>
        /// <returns>Appointment DTO or null</returns>
        Task<AppointmentDto> GetCurrentAppointmentAsync(int patientId);

        /// <summary>
        /// Gets patient's treatment history
        /// </summary>
        /// <param name="patientId">Patient ID</param>
        /// <returns>List of treatment history DTOs</returns>
        Task<IEnumerable<TreatmentHistoryDto>> GetTreatmentHistoryAsync(int patientId);

        /// <summary>
        /// Gets patient's bill history
        /// </summary>
        /// <param name="patientId">Patient ID</param>
        /// <returns>List of bill DTOs</returns>
        Task<IEnumerable<BillDto>> GetBillHistoryAsync(int patientId);
    }
}