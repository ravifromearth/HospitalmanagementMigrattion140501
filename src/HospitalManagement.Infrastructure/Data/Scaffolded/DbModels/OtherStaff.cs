using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

[Table("OtherStaff")]
public partial class OtherStaff
{
    [Key]
    public int StaffID { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string Name { get; set; } = null!;

    [StringLength(11)]
    [Unicode(false)]
    public string? Phone { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string? Address { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Designation { get; set; } = null!;

    [StringLength(1)]
    [Unicode(false)]
    public string Gender { get; set; } = null!;

    public DateOnly? BirthDate { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? Highest_Qualification { get; set; }

    public double? Salary { get; set; }
}
