using System;
using System.Collections.Generic;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Scaffolded.Context;

public partial class HospitalDbContext : DbContext
{
    public HospitalDbContext(DbContextOptions<HospitalDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Appointment> Appointments { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<Doctor> Doctors { get; set; }

    public virtual DbSet<LoginTable> LoginTables { get; set; }

    public virtual DbSet<OtherStaff> OtherStaffs { get; set; }

    public virtual DbSet<Patient> Patients { get; set; }

    public virtual DbSet<ProfileImage> ProfileImages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(e => e.AppointID).HasName("PK__Appointm__DCC1C95984A3E83D");

            entity.ToTable("Appointment", tb => tb.HasTrigger("OneAppointment"));

            entity.HasOne(d => d.Doctor).WithMany(p => p.Appointments)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK__Appointme__Presc__45F365D3");

            entity.HasOne(d => d.Patient).WithMany(p => p.Appointments).HasConstraintName("FK__Appointme__Patie__46E78A0C");
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.DeptNo).HasName("PK__Departme__0148CAAED608AAA2");

            entity.Property(e => e.DeptNo).ValueGeneratedNever();
        });

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasKey(e => e.DoctorID).HasName("PK__Doctor__2DC00EDF0395F39D");

            entity.ToTable("Doctor", tb =>
                {
                    tb.HasTrigger("UpdateStatusOfDoctorToCurrent");
                    tb.HasTrigger("UpdateStatusOfDoctorToPast");
                });

            entity.Property(e => e.DoctorID).ValueGeneratedNever();
            entity.Property(e => e.Gender).IsFixedLength();
            entity.Property(e => e.Phone).IsFixedLength();

            entity.HasOne(d => d.DeptNoNavigation).WithMany(p => p.Doctors)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Doctor__status__412EB0B6");
        });

        modelBuilder.Entity<LoginTable>(entity =>
        {
            entity.HasKey(e => e.LoginID).HasName("PK__LoginTab__4DDA2838F086E7BC");

            entity.ToTable("LoginTable", tb => tb.HasTrigger("CheckIfDoctorRemoved"));
        });

        modelBuilder.Entity<OtherStaff>(entity =>
        {
            entity.HasKey(e => e.StaffID).HasName("PK__OtherSta__96D4AAF7EB9932D2");

            entity.ToTable("OtherStaff", tb => tb.HasTrigger("ON_OTHERSTAFF"));

            entity.Property(e => e.Gender).IsFixedLength();
            entity.Property(e => e.Phone).IsFixedLength();
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.PatientID).HasName("PK__Patient__970EC346277BC36C");

            entity.Property(e => e.PatientID).ValueGeneratedNever();
            entity.Property(e => e.Gender).IsFixedLength();
            entity.Property(e => e.Phone).IsFixedLength();

            entity.HasOne(d => d.PatientNavigation).WithOne(p => p.Patient)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Patient__Gender__3A81B327");
        });

        modelBuilder.Entity<ProfileImage>(entity =>
        {
            entity.HasKey(e => e.ImageID).HasName("PK_ProfileImages");

            entity.HasIndex(e => e.LoginID, "IX_ProfileImages_LoginID");

            entity.HasIndex(e => e.IsActive, "IX_ProfileImages_IsActive")
                .HasFilter("[IsActive] = 1");

            entity.HasIndex(e => e.LoginID, "IX_ProfileImages_LoginID_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1");

            entity.Property(e => e.UploadedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Login).WithMany(p => p.ProfileImages)
                .HasForeignKey(d => d.LoginID)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ProfileImages_LoginTable");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
