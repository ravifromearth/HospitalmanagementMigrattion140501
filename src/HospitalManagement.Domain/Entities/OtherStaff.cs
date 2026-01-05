using System;

namespace HospitalManagement.Domain.Entities
{
    public class OtherStaff
    {
        public int StaffId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public char Gender { get; set; }
        public string Address { get; set; } = string.Empty;
        public DateTime BirthDate { get; set; }
        public decimal Salary { get; set; }
        public string Qualification { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
    }
}