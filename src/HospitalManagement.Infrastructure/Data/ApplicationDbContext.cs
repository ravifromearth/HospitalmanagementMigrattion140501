using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Patient> Patients { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<TreatmentHistory> TreatmentHistories { get; set; }
        public DbSet<Bill> Bills { get; set; }
        public DbSet<OtherStaff> OtherStaffs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure Patient
            builder.Entity<Patient>(entity =>
            {
                entity.HasKey(e => e.PatientId);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Phone).HasMaxLength(15);
                entity.Property(e => e.Address).HasMaxLength(200);
                entity.Property(e => e.Gender).HasMaxLength(1);
            });

            // Configure Doctor
            builder.Entity<Doctor>(entity =>
            {
                entity.HasKey(e => e.DoctorId);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Phone).HasMaxLength(15);
                entity.Property(e => e.Address).HasMaxLength(200);
                entity.Property(e => e.Gender).HasMaxLength(1);
                entity.Property(e => e.Qualification).HasMaxLength(200);
                entity.Property(e => e.Specialization).HasMaxLength(100);
                entity.Property(e => e.Salary).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ChargesPerVisit).HasColumnType("decimal(18,2)");

                entity.HasOne(d => d.Department)
                    .WithMany(p => p.Doctors)
                    .HasForeignKey(d => d.DepartmentId);
            });

            // Configure Department
            builder.Entity<Department>(entity =>
            {
                entity.HasKey(e => e.DepartmentId);
                entity.Property(e => e.DeptName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(500);
            });

            // Configure Appointment
            builder.Entity<Appointment>(entity =>
            {
                entity.HasKey(e => e.AppointmentId);
                entity.Property(e => e.Status).HasMaxLength(20);

                entity.HasOne(a => a.Patient)
                    .WithMany(p => p.Appointments)
                    .HasForeignKey(a => a.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Doctor)
                    .WithMany(d => d.Appointments)
                    .HasForeignKey(a => a.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure TreatmentHistory
            builder.Entity<TreatmentHistory>(entity =>
            {
                entity.HasKey(e => e.TreatmentHistoryId);
                entity.Property(e => e.Disease).HasMaxLength(100);
                entity.Property(e => e.Progress).HasMaxLength(200);
                entity.Property(e => e.Prescription).HasMaxLength(500);

                entity.HasOne(t => t.Appointment)
                    .WithOne(a => a.TreatmentHistory)
                    .HasForeignKey<TreatmentHistory>(t => t.AppointmentId);

                entity.HasOne(t => t.Patient)
                    .WithMany(p => p.TreatmentHistories)
                    .HasForeignKey(t => t.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.Doctor)
                    .WithMany(d => d.TreatmentHistories)
                    .HasForeignKey(t => t.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure Bill
            builder.Entity<Bill>(entity =>
            {
                entity.HasKey(e => e.BillId);
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");

                entity.HasOne(b => b.Appointment)
                    .WithOne(a => a.Bill)
                    .HasForeignKey<Bill>(b => b.AppointmentId);

                entity.HasOne(b => b.Patient)
                    .WithMany(p => p.Bills)
                    .HasForeignKey(b => b.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.Doctor)
                    .WithMany(d => d.Bills)
                    .HasForeignKey(b => b.DoctorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure OtherStaff
            builder.Entity<OtherStaff>(entity =>
            {
                entity.HasKey(e => e.StaffId);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Phone).HasMaxLength(15);
                entity.Property(e => e.Gender).HasMaxLength(1);
                entity.Property(e => e.Address).HasMaxLength(200);
                entity.Property(e => e.Qualification).HasMaxLength(200);
                entity.Property(e => e.Designation).HasMaxLength(100);
                entity.Property(e => e.Salary).HasColumnType("decimal(18,2)");
            });
        }
    }
}