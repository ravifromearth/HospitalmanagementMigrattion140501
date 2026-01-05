using System;
using System.Collections.Generic;

namespace HospitalManagement.Domain.Entities
{
    public class Doctor
    {
        public int DoctorId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public DateTime BirthDate { get; set; }
        public char Gender { get; set; }
        public int DepartmentId { get; set; }
        public int Experience { get; set; }
        public decimal Salary { get; set; }
        public decimal ChargesPerVisit { get; set; }
        public string Qualification { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public float ReputationIndex { get; set; }
        public int PatientsTreated { get; set; }
        public bool Status { get; set; } = true;

        // Navigation properties
        public virtual Department Department { get; set; } = null!;
        public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public virtual ICollection<TreatmentHistory> TreatmentHistories { get; set; } = new List<TreatmentHistory>();
        public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();
    }
}