using System;

namespace HospitalManagement.Domain.Entities
{
    public class Appointment
    {
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty; // e.g., "Pending", "Approved", "Completed", "Canceled"
        public bool IsFeedbackGiven { get; set; } = false;
        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public virtual Patient Patient { get; set; } = null!;
        public virtual Doctor Doctor { get; set; } = null!;
        public virtual TreatmentHistory? TreatmentHistory { get; set; }
        public virtual Bill? Bill { get; set; }
    }
}