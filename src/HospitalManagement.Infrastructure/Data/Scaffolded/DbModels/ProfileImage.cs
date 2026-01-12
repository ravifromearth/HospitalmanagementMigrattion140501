using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

[Table("ProfileImages")]
[Index("LoginID", Name = "IX_ProfileImages_LoginID")]
public partial class ProfileImage
{
    [Key]
    public int ImageID { get; set; }

    public int LoginID { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string S3BucketName { get; set; } = null!;

    [StringLength(500)]
    [Unicode(false)]
    public string S3Key { get; set; } = null!;

    [StringLength(255)]
    [Unicode(false)]
    public string FileName { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string FileExtension { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string ContentType { get; set; } = null!;

    public long FileSizeBytes { get; set; }

    [StringLength(1000)]
    [Unicode(false)]
    public string? S3Url { get; set; }

    public DateTime UploadedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool IsActive { get; set; }

    [ForeignKey("LoginID")]
    [InverseProperty("ProfileImages")]
    public virtual LoginTable Login { get; set; } = null!;
}
