using System;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Application.DTOs
{
    /// <summary>
    /// DTO for OtherStaff entity
    /// </summary>
    public class OtherStaffDto
    {
        public int StaffId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Phone]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(1)]
        public string Gender { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        public decimal Salary { get; set; }

        [StringLength(200)]
        public string Qualification { get; set; } = string.Empty;

        [StringLength(100)]
        public string Designation { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for creating a new OtherStaff
    /// </summary>
    public class CreateOtherStaffDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [StringLength(1)]
        public string Gender { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Required]
        [Range(0, 9999999.99)]
        public decimal Salary { get; set; }

        [StringLength(200)]
        public string Qualification { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Designation { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for updating an OtherStaff
    /// </summary>
    public class UpdateOtherStaffDto
    {
        public int StaffId { get; set; }

        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Phone]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [Range(0, 9999999.99)]
        public decimal Salary { get; set; }

        [StringLength(200)]
        public string Qualification { get; set; } = string.Empty;

        [StringLength(100)]
        public string Designation { get; set; } = string.Empty;
    }
}