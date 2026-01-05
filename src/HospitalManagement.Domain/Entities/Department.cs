using System.Collections.Generic;

namespace HospitalManagement.Domain.Entities
{
    public class Department
    {
        public int DepartmentId { get; set; }
        public string DeptName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        // Navigation properties
        public virtual ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
    }
}