using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Interfaces;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using DbModels = HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories
{
    /// <summary>
    /// Specialized repository for TreatmentHistory.
    /// 
    /// WHY: In the scaffolded database schema, TreatmentHistory data (Disease, Progress, Prescription)
    /// is embedded directly in the Appointment table, not in a separate TreatmentHistory table.
    /// This repository adapts the embedded data to the Domain's TreatmentHistory entity.
    /// 
    /// WHAT: Maps between Domain.TreatmentHistory and Appointment records that have treatment data.
    /// 
    /// HOW: Queries Appointment table and extracts/maps treatment-related fields to TreatmentHistory entities.
    /// 
    /// WHERE: Infrastructure layer - Repositories folder
    /// </summary>
    public class TreatmentHistoryRepository : IRepository<TreatmentHistory>
    {
        private readonly HospitalDbContext _context;
        private readonly DbSet<DbModels.Appointment> _appointmentSet;
        private readonly IMapper _mapper;

        public TreatmentHistoryRepository(HospitalDbContext context, IMapper mapper)
        {
            _context = context;
            _appointmentSet = context.Appointments;
            _mapper = mapper;
        }

        /// <inheritdoc/>
        public IQueryable<TreatmentHistory> GetAll()
        {
            // Return appointments that have treatment data as TreatmentHistory entities
            return _appointmentSet
                .AsNoTracking()
                .Where(a => !string.IsNullOrEmpty(a.Disease) || 
                            !string.IsNullOrEmpty(a.Progress) || 
                            !string.IsNullOrEmpty(a.Prescription))
                .Select(a => new TreatmentHistory
                {
                    TreatmentHistoryId = a.AppointID, // Using AppointmentId as TreatmentHistoryId
                    AppointmentId = a.AppointID,
                    PatientId = a.PatientID ?? 0,
                    DoctorId = a.DoctorID ?? 0,
                    Disease = a.Disease ?? string.Empty,
                    Progress = a.Progress ?? string.Empty,
                    Prescription = a.Prescription ?? string.Empty,
                    TreatmentDate = a.Date ?? DateTime.MinValue
                });
        }

        /// <inheritdoc/>
        public IQueryable<TreatmentHistory> Find(Expression<Func<TreatmentHistory, bool>> filter)
        {
            return GetAll().Where(filter);
        }

        /// <inheritdoc/>
        public async Task<TreatmentHistory?> GetByIdAsync(object id)
        {
            var appointmentId = Convert.ToInt32(id);
            var appointment = await _appointmentSet.FindAsync(appointmentId);
            
            if (appointment == null || 
                (string.IsNullOrEmpty(appointment.Disease) && 
                 string.IsNullOrEmpty(appointment.Progress) && 
                 string.IsNullOrEmpty(appointment.Prescription)))
            {
                return null;
            }

            return new TreatmentHistory
            {
                TreatmentHistoryId = appointment.AppointID,
                AppointmentId = appointment.AppointID,
                PatientId = appointment.PatientID ?? 0,
                DoctorId = appointment.DoctorID ?? 0,
                Disease = appointment.Disease ?? string.Empty,
                Progress = appointment.Progress ?? string.Empty,
                Prescription = appointment.Prescription ?? string.Empty,
                TreatmentDate = appointment.Date ?? DateTime.MinValue
            };
        }

        /// <inheritdoc/>
        public async Task<TreatmentHistory?> FirstOrDefaultAsync(Expression<Func<TreatmentHistory, bool>> filter)
        {
            return await GetAll().FirstOrDefaultAsync(filter);
        }

        /// <inheritdoc/>
        public async Task AddAsync(TreatmentHistory entity, CancellationToken cancellationToken = default)
        {
            // Update the corresponding appointment with treatment data
            var appointment = await _appointmentSet.FindAsync(new object[] { entity.AppointmentId }, cancellationToken);
            if (appointment != null)
            {
                appointment.Disease = entity.Disease;
                appointment.Progress = entity.Progress;
                appointment.Prescription = entity.Prescription;
            }
        }

        /// <inheritdoc/>
        public async Task AddRangeAsync(IEnumerable<TreatmentHistory> entities, CancellationToken cancellationToken = default)
        {
            foreach (var entity in entities)
            {
                await AddAsync(entity, cancellationToken);
            }
        }

        /// <inheritdoc/>
        public void Update(TreatmentHistory entity)
        {
            var appointment = _appointmentSet.Find(entity.AppointmentId);
            if (appointment != null)
            {
                appointment.Disease = entity.Disease;
                appointment.Progress = entity.Progress;
                appointment.Prescription = entity.Prescription;
                _context.Entry(appointment).State = EntityState.Modified;
            }
        }

        /// <inheritdoc/>
        public void Delete(TreatmentHistory entity)
        {
            // Clear treatment data from the appointment (don't delete the appointment)
            var appointment = _appointmentSet.Find(entity.AppointmentId);
            if (appointment != null)
            {
                appointment.Disease = null;
                appointment.Progress = null;
                appointment.Prescription = null;
                _context.Entry(appointment).State = EntityState.Modified;
            }
        }

        /// <inheritdoc/>
        public void DeleteRange(IEnumerable<TreatmentHistory> entities)
        {
            foreach (var entity in entities)
            {
                Delete(entity);
            }
        }
    }
}

