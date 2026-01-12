using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

[Table("LoginTable")]
[Index("Email", Name = "UQ__LoginTab__A9D105348E5C82A5", IsUnique = true)]
public partial class LoginTable
{
    [Key]
    public int LoginID { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string Password { get; set; } = null!;

    [StringLength(30)]
    [Unicode(false)]
    public string Email { get; set; } = null!;

    public int Type { get; set; }

    [InverseProperty("PatientNavigation")]
    public virtual Patient? Patient { get; set; }

    [InverseProperty("Login")]
    public virtual ICollection<ProfileImage> ProfileImages { get; set; } = new List<ProfileImage>();
}
