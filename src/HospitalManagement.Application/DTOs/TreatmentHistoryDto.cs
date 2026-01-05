using System;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Application.DTOs
{
    /// <summary>
    /// DTO for TreatmentHistory entity
    /// </summary>
    public class TreatmentHistoryDto
    {
        public int TreatmentHistoryId { get; set; }
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;

        [StringLength(100)]
        public string Disease { get; set; } = string.Empty;

        [StringLength(200)]
        public string Progress { get; set; } = string.Empty;

        [StringLength(500)]
        public string Prescription { get; set; } = string.Empty;

        public DateTime TreatmentDate { get; set; }
    }

    /// <summary>
    /// DTO for creating a new TreatmentHistory
    /// </summary>
    public class CreateTreatmentHistoryDto
    {
        [Required]
        public int AppointmentId { get; set; }

        [Required]
        public int PatientId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        [StringLength(100)]
        public string Disease { get; set; } = string.Empty;

        [StringLength(200)]
        public string Progress { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Prescription { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for updating a TreatmentHistory
    /// </summary>
    public class UpdateTreatmentHistoryDto
    {
        public int TreatmentHistoryId { get; set; }

        [StringLength(100)]
        public string Disease { get; set; } = string.Empty;

        [StringLength(200)]
        public string Progress { get; set; } = string.Empty;

        [StringLength(500)]
        public string Prescription { get; set; } = string.Empty;
    }
}