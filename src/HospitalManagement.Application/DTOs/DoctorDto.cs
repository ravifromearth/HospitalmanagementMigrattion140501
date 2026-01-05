using System;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Application.DTOs
{
    /// <summary>
    /// DTO for Doctor entity
    /// </summary>
    public class DoctorDto
    {
        public int DoctorId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [StringLength(1)]
        public string Gender { get; set; } = string.Empty;

        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int Experience { get; set; }
        public decimal Salary { get; set; }
        public decimal ChargesPerVisit { get; set; }

        [StringLength(200)]
        public string Qualification { get; set; } = string.Empty;

        [StringLength(100)]
        public string Specialization { get; set; } = string.Empty;

        public float ReputationIndex { get; set; }
        public int PatientsTreated { get; set; }
        public int Age { get; set; }
    }

    /// <summary>
    /// DTO for creating a new Doctor
    /// </summary>
    public class CreateDoctorDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Password { get; set; } = string.Empty;

        [Phone]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Required]
        [StringLength(1)]
        public string Gender { get; set; } = string.Empty;

        [Required]
        public int DepartmentId { get; set; }

        public int Experience { get; set; }
        public decimal Salary { get; set; }
        public decimal ChargesPerVisit { get; set; }

        [StringLength(200)]
        public string Qualification { get; set; } = string.Empty;

        [StringLength(100)]
        public string Specialization { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for updating a Doctor
    /// </summary>
    public class UpdateDoctorDto
    {
        public int DoctorId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Phone]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        public int DepartmentId { get; set; }
        public decimal ChargesPerVisit { get; set; }

        [StringLength(200)]
        public string Qualification { get; set; } = string.Empty;

        [StringLength(100)]
        public string Specialization { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for Doctor profile information
    /// </summary>
    public class DoctorProfileDto
    {
        public int DoctorId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public decimal ChargesPerVisit { get; set; }
        public float ReputationIndex { get; set; }
        public int PatientsTreated { get; set; }
        public string Qualification { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public int Experience { get; set; }
        public int Age { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
    }
}