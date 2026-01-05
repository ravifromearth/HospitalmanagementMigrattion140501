using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

[Table("Patient")]
public partial class Patient
{
    [Key]
    public int PatientID { get; set; }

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

    [InverseProperty("Patient")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [ForeignKey("PatientID")]
    [InverseProperty("Patient")]
    public virtual LoginTable PatientNavigation { get; set; } = null!;
}
