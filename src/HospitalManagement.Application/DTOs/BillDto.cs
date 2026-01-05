using System;
using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Application.DTOs
{
    /// <summary>
    /// DTO for Bill entity
    /// </summary>
    public class BillDto
    {
        public int BillId { get; set; }
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public bool IsPaid { get; set; }
        public DateTime BillDate { get; set; }
    }

    /// <summary>
    /// DTO for creating a new Bill
    /// </summary>
    public class CreateBillDto
    {
        [Required]
        public int AppointmentId { get; set; }

        [Required]
        public int PatientId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        [Range(0, 9999999.99)]
        public decimal Amount { get; set; }

        public bool IsPaid { get; set; }
    }

    /// <summary>
    /// DTO for updating a Bill payment status
    /// </summary>
    public class UpdateBillPaymentDto
    {
        public int BillId { get; set; }
        public bool IsPaid { get; set; }
    }
}