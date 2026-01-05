using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Application.DTOs
{
    /// <summary>
    /// DTO for Department entity
    /// </summary>
    public class DepartmentDto
    {
        public int DepartmentId { get; set; }

        [Required]
        [StringLength(100)]
        public string DeptName { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        public int DoctorCount { get; set; }
    }

    /// <summary>
    /// DTO for creating a new Department
    /// </summary>
    public class CreateDepartmentDto
    {
        [Required]
        [StringLength(100)]
        public string DeptName { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for updating a Department
    /// </summary>
    public class UpdateDepartmentDto
    {
        public int DepartmentId { get; set; }

        [Required]
        [StringLength(100)]
        public string DeptName { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;
    }
}