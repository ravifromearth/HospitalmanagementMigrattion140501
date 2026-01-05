using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

[Table("Department")]
[Index("DeptName", Name = "UQ__Departme__5E508265EDF3290E", IsUnique = true)]
public partial class Department
{
    [Key]
    public int DeptNo { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string DeptName { get; set; } = null!;

    [StringLength(1000)]
    [Unicode(false)]
    public string? Description { get; set; }

    [InverseProperty("DeptNoNavigation")]
    public virtual ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
}
