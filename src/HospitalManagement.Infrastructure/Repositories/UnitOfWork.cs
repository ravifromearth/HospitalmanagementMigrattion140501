using System;
using System.Threading;
using System.Threading.Tasks;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Interfaces;
using HospitalManagement.Infrastructure.Data;

namespace HospitalManagement.Infrastructure.Repositories
{
    /// <summary>
    /// Implementation of Unit of Work pattern
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private bool _disposed;

        // Repository instances
        private IRepository<Patient> _patientRepository;
        private IRepository<Doctor> _doctorRepository;
        private IRepository<Department> _departmentRepository;
        private IRepository<Appointment> _appointmentRepository;
        private IRepository<TreatmentHistory> _treatmentHistoryRepository;
        private IRepository<Bill> _billRepository;
        private IRepository<OtherStaff> _otherStaffRepository;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public IRepository<Patient> Patients => _patientRepository ??= new Repository<Patient>(_context);

        /// <inheritdoc/>
        public IRepository<Doctor> Doctors => _doctorRepository ??= new Repository<Doctor>(_context);

        /// <inheritdoc/>
        public IRepository<Department> Departments => _departmentRepository ??= new Repository<Department>(_context);

        /// <inheritdoc/>
        public IRepository<Appointment> Appointments => _appointmentRepository ??= new Repository<Appointment>(_context);

        /// <inheritdoc/>
        public IRepository<TreatmentHistory> TreatmentHistories => _treatmentHistoryRepository ??= new Repository<TreatmentHistory>(_context);

        /// <inheritdoc/>
        public IRepository<Bill> Bills => _billRepository ??= new Repository<Bill>(_context);

        /// <inheritdoc/>
        public IRepository<OtherStaff> OtherStaffs => _otherStaffRepository ??= new Repository<OtherStaff>(_context);

        /// <inheritdoc/>
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                _context.Dispose();
            }
            _disposed = true;
        }
    }
}