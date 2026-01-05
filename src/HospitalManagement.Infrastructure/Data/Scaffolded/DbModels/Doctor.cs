using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

[Table("Doctor")]
public partial class Doctor
{
    [Key]
    public int DoctorID { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string Name { get; set; } = null!;

    [StringLength(11)]
    [Unicode(false)]
    public string? Phone { get; set; }

    [StringLength(40)]
    [Unicode(false)]
    public string? Address { get; set; }

    public DateOnly BirthDate { get; set; }

    [StringLength(1)]
    [Unicode(false)]
    public string Gender { get; set; } = null!;

    public int DeptNo { get; set; }

    public double Charges_Per_Visit { get; set; }

    public double? MonthlySalary { get; set; }

    public double? ReputeIndex { get; set; }

    public int Patients_Treated { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string Qualification { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string? Specialization { get; set; }

    public int? Work_Experience { get; set; }

    public int status { get; set; }

    [InverseProperty("Doctor")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [ForeignKey("DeptNo")]
    [InverseProperty("Doctors")]
    public virtual Department DeptNoNavigation { get; set; } = null!;
}
