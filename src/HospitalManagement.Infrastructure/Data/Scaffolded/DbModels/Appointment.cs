using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

[Table("Appointment")]
public partial class Appointment
{
    [Key]
    public int AppointID { get; set; }

    public int? DoctorID { get; set; }

    public int? PatientID { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? Date { get; set; }

    public int? Appointment_Status { get; set; }

    public double? Bill_Amount { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string? Bill_Status { get; set; }

    public int? DoctorNotification { get; set; }

    public int? PatientNotification { get; set; }

    public int? FeedbackStatus { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Disease { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Progress { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? Prescription { get; set; }

    [ForeignKey("DoctorID")]
    [InverseProperty("Appointments")]
    public virtual Doctor? Doctor { get; set; }

    [ForeignKey("PatientID")]
    [InverseProperty("Appointments")]
    public virtual Patient? Patient { get; set; }
}
