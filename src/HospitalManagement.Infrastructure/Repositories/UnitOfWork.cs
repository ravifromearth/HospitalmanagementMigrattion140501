using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Interfaces;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using DbModels = HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

namespace HospitalManagement.Infrastructure.Repositories
{
    /// <summary>
    /// Implementation of Unit of Work pattern.
    /// 
    /// WHY CHANGED: The original UnitOfWork used ApplicationDbContext which was not synchronized
    /// with the actual database schema. Now uses the scaffolded HospitalDbContext that matches
    /// the database exactly.
    /// 
    /// WHAT CHANGED:
    /// - Uses HospitalDbContext instead of ApplicationDbContext
    /// - Repository instances now specify both Domain entity type and DbModel type
    /// - AutoMapper is injected to enable entity-DbModel translation
    /// 
    /// HOW IT WORKS:
    /// - Each repository property lazily creates a Repository with the correct generic types
    /// - The Repository handles all mapping between Domain entities and DbModels internally
    /// - SaveChangesAsync commits all changes across all repositories in a single transaction
    /// 
    /// WHERE: This file is in Infrastructure layer (Repositories folder)
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly HospitalDbContext _context;
        private readonly IMapper _mapper;
        private bool _disposed;

        // Repository instances - now using Repository<TEntity, TDbModel>
        private IRepository<Patient>? _patientRepository;
        private IRepository<Doctor>? _doctorRepository;
        private IRepository<Department>? _departmentRepository;
        private IRepository<Appointment>? _appointmentRepository;
        private IRepository<TreatmentHistory>? _treatmentHistoryRepository;
        private IRepository<Bill>? _billRepository;
        private IRepository<OtherStaff>? _otherStaffRepository;

        public UnitOfWork(HospitalDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        /// <inheritdoc/>
        /// <summary>
        /// Patient repository mapping Domain.Patient <-> DbModels.Patient
        /// </summary>
        public IRepository<Patient> Patients => 
            _patientRepository ??= new Repository<Patient, DbModels.Patient>(_context, _mapper);

        /// <inheritdoc/>
        /// <summary>
        /// Doctor repository mapping Domain.Doctor <-> DbModels.Doctor
        /// </summary>
        public IRepository<Doctor> Doctors => 
            _doctorRepository ??= new Repository<Doctor, DbModels.Doctor>(_context, _mapper);

        /// <inheritdoc/>
        /// <summary>
        /// Department repository mapping Domain.Department <-> DbModels.Department
        /// </summary>
        public IRepository<Department> Departments => 
            _departmentRepository ??= new Repository<Department, DbModels.Department>(_context, _mapper);

        /// <inheritdoc/>
        /// <summary>
        /// Appointment repository mapping Domain.Appointment <-> DbModels.Appointment
        /// Note: The scaffolded Appointment includes TreatmentHistory and Bill fields embedded
        /// </summary>
        public IRepository<Appointment> Appointments => 
            _appointmentRepository ??= new Repository<Appointment, DbModels.Appointment>(_context, _mapper);

        /// <inheritdoc/>
        /// <summary>
        /// TreatmentHistory repository - Note: In scaffolded schema, treatment data is embedded in Appointment.
        /// This repository works with the Appointment table's treatment fields.
        /// </summary>
        public IRepository<TreatmentHistory> TreatmentHistories => 
            _treatmentHistoryRepository ??= new TreatmentHistoryRepository(_context, _mapper);

        /// <inheritdoc/>
        /// <summary>
        /// Bill repository - Note: In scaffolded schema, bill data is embedded in Appointment.
        /// This repository works with the Appointment table's bill fields.
        /// </summary>
        public IRepository<Bill> Bills => 
            _billRepository ??= new BillRepository(_context, _mapper);

        /// <inheritdoc/>
        /// <summary>
        /// OtherStaff repository mapping Domain.OtherStaff <-> DbModels.OtherStaff
        /// </summary>
        public IRepository<OtherStaff> OtherStaffs => 
            _otherStaffRepository ??= new Repository<OtherStaff, DbModels.OtherStaff>(_context, _mapper);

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
