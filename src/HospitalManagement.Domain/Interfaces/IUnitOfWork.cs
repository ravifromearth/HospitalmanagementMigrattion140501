using System;
using System.Threading;
using System.Threading.Tasks;
using HospitalManagement.Domain.Entities;

namespace HospitalManagement.Domain.Interfaces
{
    /// <summary>
    /// Interface for Unit of Work pattern
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        /// <summary>
        /// Gets the Patient repository
        /// </summary>
        IRepository<Patient> Patients { get; }

        /// <summary>
        /// Gets the Doctor repository
        /// </summary>
        IRepository<Doctor> Doctors { get; }

        /// <summary>
        /// Gets the Department repository
        /// </summary>
        IRepository<Department> Departments { get; }

        /// <summary>
        /// Gets the Appointment repository
        /// </summary>
        IRepository<Appointment> Appointments { get; }

        /// <summary>
        /// Gets the TreatmentHistory repository
        /// </summary>
        IRepository<TreatmentHistory> TreatmentHistories { get; }

        /// <summary>
        /// Gets the Bill repository
        /// </summary>
        IRepository<Bill> Bills { get; }

        /// <summary>
        /// Gets the OtherStaff repository
        /// </summary>
        IRepository<OtherStaff> OtherStaffs { get; }

        /// <summary>
        /// Saves all changes made through the repositories
        /// </summary>
        /// <returns>Number of affected rows</returns>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}