using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Controllers
{
    /// <summary>
    /// Controller for admin operations
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : ApiControllerBase
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        /// <summary>
        /// Get dashboard statistics
        /// </summary>
        /// <returns>Dashboard statistics</returns>
        [HttpGet("dashboard")]
        public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats()
        {
            var stats = await _adminService.GetDashboardStatsAsync();
            return Ok(stats);
        }

        /// <summary>
        /// Get all departments
        /// </summary>
        /// <returns>List of departments</returns>
        [HttpGet("departments")]
        public async Task<ActionResult<IEnumerable<DepartmentDto>>> GetAllDepartments()
        {
            var departments = await _adminService.GetAllDepartmentsAsync();
            return Ok(departments);
        }

        /// <summary>
        /// Get department by ID
        /// </summary>
        /// <param name="id">Department ID</param>
        /// <returns>Department details</returns>
        [HttpGet("departments/{id}")]
        public async Task<ActionResult<DepartmentDto>> GetDepartment(int id)
        {
            var department = await _adminService.GetDepartmentByIdAsync(id);

            if (department == null)
            {
                return NotFound();
            }

            return Ok(department);
        }

        /// <summary>
        /// Create a new department
        /// </summary>
        /// <param name="departmentDto">Department data</param>
        /// <returns>Created department ID</returns>
        [HttpPost("departments")]
        public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentDto departmentDto)
        {
            var id = await _adminService.CreateDepartmentAsync(departmentDto);
            return CreatedAtAction(nameof(GetDepartment), new { id }, new { id });
        }

        /// <summary>
        /// Update a department
        /// </summary>
        /// <param name="id">Department ID</param>
        /// <param name="departmentDto">Department data</param>
        /// <returns>No content</returns>
        [HttpPut("departments/{id}")]
        public async Task<IActionResult> UpdateDepartment(int id, [FromBody] UpdateDepartmentDto departmentDto)
        {
            if (id != departmentDto.DepartmentId)
            {
                return BadRequest();
            }

            var result = await _adminService.UpdateDepartmentAsync(departmentDto);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Delete a department
        /// </summary>
        /// <param name="id">Department ID</param>
        /// <returns>No content</returns>
        [HttpDelete("departments/{id}")]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            var result = await _adminService.DeleteDepartmentAsync(id);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Get all staff
        /// </summary>
        /// <param name="searchQuery">Optional search query</param>
        /// <returns>List of staff</returns>
        [HttpGet("staff")]
        public async Task<ActionResult<IEnumerable<OtherStaffDto>>> GetAllStaff([FromQuery] string searchQuery = "")
        {
            var staff = await _adminService.GetAllStaffAsync(searchQuery);
            return Ok(staff);
        }

        /// <summary>
        /// Get staff by ID
        /// </summary>
        /// <param name="id">Staff ID</param>
        /// <returns>Staff details</returns>
        [HttpGet("staff/{id}")]
        public async Task<ActionResult<OtherStaffDto>> GetStaff(int id)
        {
            var staff = await _adminService.GetStaffByIdAsync(id);

            if (staff == null)
            {
                return NotFound();
            }

            return Ok(staff);
        }

        /// <summary>
        /// Create a new staff
        /// </summary>
        /// <param name="staffDto">Staff data</param>
        /// <returns>Created staff ID</returns>
        [HttpPost("staff")]
        public async Task<IActionResult> CreateStaff([FromBody] CreateOtherStaffDto staffDto)
        {
            var id = await _adminService.CreateStaffAsync(staffDto);
            return CreatedAtAction(nameof(GetStaff), new { id }, new { id });
        }

        /// <summary>
        /// Update a staff
        /// </summary>
        /// <param name="id">Staff ID</param>
        /// <param name="staffDto">Staff data</param>
        /// <returns>No content</returns>
        [HttpPut("staff/{id}")]
        public async Task<IActionResult> UpdateStaff(int id, [FromBody] UpdateOtherStaffDto staffDto)
        {
            if (id != staffDto.StaffId)
            {
                return BadRequest();
            }

            var result = await _adminService.UpdateStaffAsync(staffDto);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Delete a staff
        /// </summary>
        /// <param name="id">Staff ID</param>
        /// <returns>No content</returns>
        [HttpDelete("staff/{id}")]
        public async Task<IActionResult> DeleteStaff(int id)
        {
            var result = await _adminService.DeleteStaffAsync(id);

            if (!result)
            {
                return NotFound();
            }

            return NoContent();
        }

        /// <summary>
        /// Get all appointments
        /// </summary>
        /// <param name="status">Optional status filter</param>
        /// <returns>List of appointments</returns>
        [HttpGet("appointments")]
        public async Task<ActionResult<IEnumerable<AppointmentDto>>> GetAllAppointments([FromQuery] string status = "")
        {
            var appointments = await _adminService.GetAllAppointmentsAsync(status);
            return Ok(appointments);
        }

        /// <summary>
        /// Get all bills
        /// </summary>
        /// <param name="isPaid">Optional payment status filter</param>
        /// <returns>List of bills</returns>
        [HttpGet("bills")]
        public async Task<ActionResult<IEnumerable<BillDto>>> GetAllBills([FromQuery] bool? isPaid = null)
        {
            var bills = await _adminService.GetAllBillsAsync(isPaid);
            return Ok(bills);
        }
    }
}