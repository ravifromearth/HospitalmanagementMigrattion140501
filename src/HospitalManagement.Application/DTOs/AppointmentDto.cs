using System;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Application.DTOs
{
    /// <summary>
    /// DTO for Appointment entity
    /// </summary>
    public class AppointmentDto
    {
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsFeedbackGiven { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO for creating a new Appointment
    /// </summary>
    public class CreateAppointmentDto
    {
        [Required]
        public int PatientId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime AppointmentDate { get; set; }
    }

    /// <summary>
    /// DTO for updating an Appointment
    /// </summary>
    public class UpdateAppointmentDto
    {
        public int AppointmentId { get; set; }

        [Required]
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for Appointment with treatment history
    /// </summary>
    public class AppointmentWithTreatmentDto
    {
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsFeedbackGiven { get; set; }
        public int? TreatmentHistoryId { get; set; }
        public string Disease { get; set; } = string.Empty;
        public string Progress { get; set; } = string.Empty;
        public string Prescription { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO for Appointment with bill
    /// </summary>
    public class AppointmentWithBillDto
    {
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? BillId { get; set; }
        public decimal Amount { get; set; }
        public bool IsPaid { get; set; }
        public DateTime? BillDate { get; set; }
    }
}