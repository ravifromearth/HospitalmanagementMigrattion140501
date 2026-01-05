using System;

namespace HospitalManagement.Domain.Entities
{
    public class TreatmentHistory
    {
        public int TreatmentHistoryId { get; set; }
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public string Disease { get; set; } = string.Empty;
        public string Progress { get; set; } = string.Empty;
        public string Prescription { get; set; } = string.Empty;
        public DateTime TreatmentDate { get; set; }

        // Navigation properties
        public virtual Appointment Appointment { get; set; } = null!;
        public virtual Patient Patient { get; set; } = null!;
        public virtual Doctor Doctor { get; set; } = null!;
    }
}