using HospitalManagement.Application.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Interfaces
{
    /// <summary>
    /// Service interface for Admin operations
    /// </summary>
    public interface IAdminService
    {
        /// <summary>
        /// Gets dashboard statistics
        /// </summary>
        /// <returns>Dashboard statistics</returns>
        Task<DashboardStatsDto> GetDashboardStatsAsync();

        /// <summary>
        /// Gets all departments
        /// </summary>
        /// <returns>List of department DTOs</returns>
        Task<IEnumerable<DepartmentDto>> GetAllDepartmentsAsync();

        /// <summary>
        /// Gets a department by ID
        /// </summary>
        /// <param name="id">Department ID</param>
        /// <returns>Department DTO or null</returns>
        Task<DepartmentDto> GetDepartmentByIdAsync(int id);

        /// <summary>
        /// Creates a new department
        /// </summary>
        /// <param name="departmentDto">Department data to create</param>
        /// <returns>Created department ID</returns>
        Task<int> CreateDepartmentAsync(CreateDepartmentDto departmentDto);

        /// <summary>
        /// Updates a department
        /// </summary>
        /// <param name="departmentDto">Department data to update</param>
        /// <returns>True if updated successfully</returns>
        Task<bool> UpdateDepartmentAsync(UpdateDepartmentDto departmentDto);

        /// <summary>
        /// Deletes a department
        /// </summary>
        /// <param name="id">Department ID to delete</param>
        /// <returns>True if deleted successfully</returns>
        Task<bool> DeleteDepartmentAsync(int id);

        /// <summary>
        /// Gets all other staff
        /// </summary>
        /// <param name="searchQuery">Optional search query to filter staff</param>
        /// <returns>List of other staff DTOs</returns>
        Task<IEnumerable<OtherStaffDto>> GetAllStaffAsync(string searchQuery = "");

        /// <summary>
        /// Gets an other staff by ID
        /// </summary>
        /// <param name="id">Staff ID</param>
        /// <returns>Other staff DTO or null</returns>
        Task<OtherStaffDto> GetStaffByIdAsync(int id);

        /// <summary>
        /// Creates a new other staff
        /// </summary>
        /// <param name="staffDto">Other staff data to create</param>
        /// <returns>Created staff ID</returns>
        Task<int> CreateStaffAsync(CreateOtherStaffDto staffDto);

        /// <summary>
        /// Updates an other staff
        /// </summary>
        /// <param name="staffDto">Other staff data to update</param>
        /// <returns>True if updated successfully</returns>
        Task<bool> UpdateStaffAsync(UpdateOtherStaffDto staffDto);

        /// <summary>
        /// Deletes an other staff
        /// </summary>
        /// <param name="id">Staff ID to delete</param>
        /// <returns>True if deleted successfully</returns>
        Task<bool> DeleteStaffAsync(int id);

        /// <summary>
        /// Gets all appointments
        /// </summary>
        /// <param name="status">Optional status filter</param>
        /// <returns>List of appointment DTOs</returns>
        Task<IEnumerable<AppointmentDto>> GetAllAppointmentsAsync(string status = "");

        /// <summary>
        /// Gets all bills
        /// </summary>
        /// <param name="isPaid">Optional payment status filter</param>
        /// <returns>List of bill DTOs</returns>
        Task<IEnumerable<BillDto>> GetAllBillsAsync(bool? isPaid = null);
    }

    /// <summary>
    /// DTO for dashboard statistics
    /// </summary>
    public class DashboardStatsDto
    {
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int TotalAppointments { get; set; }
        public decimal TotalIncome { get; set; }
        public int PendingAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public List<DepartmentStatsDto> DepartmentStats { get; set; } = new List<DepartmentStatsDto>();
    }

    /// <summary>
    /// DTO for department statistics
    /// </summary>
    public class DepartmentStatsDto
    {
        public string DepartmentName { get; set; } = string.Empty;
        public int DoctorCount { get; set; }
        public int AppointmentCount { get; set; }
    }
}