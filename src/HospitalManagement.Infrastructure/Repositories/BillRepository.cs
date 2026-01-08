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
    /// Specialized repository for Bill.
    /// 
    /// WHY: In the scaffolded database schema, Bill data (Bill_Amount, Bill_Status)
    /// is embedded directly in the Appointment table, not in a separate Bill table.
    /// This repository adapts the embedded data to the Domain's Bill entity.
    /// 
    /// WHAT: Maps between Domain.Bill and Appointment records that have billing data.
    /// 
    /// HOW: Queries Appointment table and extracts/maps bill-related fields to Bill entities.
    /// 
    /// WHERE: Infrastructure layer - Repositories folder
    /// </summary>
    public class BillRepository : IRepository<Bill>
    {
        private readonly HospitalDbContext _context;
        private readonly DbSet<DbModels.Appointment> _appointmentSet;
        private readonly IMapper _mapper;

        public BillRepository(HospitalDbContext context, IMapper mapper)
        {
            _context = context;
            _appointmentSet = context.Appointments;
            _mapper = mapper;
        }

        /// <inheritdoc/>
        public IQueryable<Bill> GetAll()
        {
            // Return appointments that have bill data as Bill entities
            return _appointmentSet
                .AsNoTracking()
                .Where(a => a.Bill_Amount.HasValue)
                .Select(a => new Bill
                {
                    BillId = a.AppointID, // Using AppointmentId as BillId
                    AppointmentId = a.AppointID,
                    PatientId = a.PatientID ?? 0,
                    DoctorId = a.DoctorID ?? 0,
                    Amount = (decimal)(a.Bill_Amount ?? 0),
                    IsPaid = a.Bill_Status != null && a.Bill_Status.Equals("Paid", StringComparison.OrdinalIgnoreCase),
                    BillDate = a.Date ?? DateTime.MinValue
                });
        }

        /// <inheritdoc/>
        public IQueryable<Bill> Find(Expression<Func<Bill, bool>> filter)
        {
            return GetAll().Where(filter);
        }

        /// <inheritdoc/>
        public async Task<Bill?> GetByIdAsync(object id)
        {
            var appointmentId = Convert.ToInt32(id);
            var appointment = await _appointmentSet.FindAsync(appointmentId);
            
            if (appointment == null || !appointment.Bill_Amount.HasValue)
            {
                return null;
            }

            return new Bill
            {
                BillId = appointment.AppointID,
                AppointmentId = appointment.AppointID,
                PatientId = appointment.PatientID ?? 0,
                DoctorId = appointment.DoctorID ?? 0,
                Amount = (decimal)(appointment.Bill_Amount ?? 0),
                IsPaid = appointment.Bill_Status != null && 
                         appointment.Bill_Status.Equals("Paid", StringComparison.OrdinalIgnoreCase),
                BillDate = appointment.Date ?? DateTime.MinValue
            };
        }

        /// <inheritdoc/>
        public async Task<Bill?> FirstOrDefaultAsync(Expression<Func<Bill, bool>> filter)
        {
            return await GetAll().FirstOrDefaultAsync(filter);
        }

        /// <inheritdoc/>
        public async Task AddAsync(Bill entity, CancellationToken cancellationToken = default)
        {
            // Update the corresponding appointment with bill data
            var appointment = await _appointmentSet.FindAsync(new object[] { entity.AppointmentId }, cancellationToken);
            if (appointment != null)
            {
                appointment.Bill_Amount = (double)entity.Amount;
                appointment.Bill_Status = entity.IsPaid ? "Paid" : "Unpaid";
            }
        }

        /// <inheritdoc/>
        public async Task AddRangeAsync(IEnumerable<Bill> entities, CancellationToken cancellationToken = default)
        {
            foreach (var entity in entities)
            {
                await AddAsync(entity, cancellationToken);
            }
        }

        /// <inheritdoc/>
        public void Update(Bill entity)
        {
            var appointment = _appointmentSet.Find(entity.AppointmentId);
            if (appointment != null)
            {
                appointment.Bill_Amount = (double)entity.Amount;
                appointment.Bill_Status = entity.IsPaid ? "Paid" : "Unpaid";
                _context.Entry(appointment).State = EntityState.Modified;
            }
        }

        /// <inheritdoc/>
        public void Delete(Bill entity)
        {
            // Clear bill data from the appointment (don't delete the appointment)
            var appointment = _appointmentSet.Find(entity.AppointmentId);
            if (appointment != null)
            {
                appointment.Bill_Amount = null;
                appointment.Bill_Status = null;
                _context.Entry(appointment).State = EntityState.Modified;
            }
        }

        /// <inheritdoc/>
        public void DeleteRange(IEnumerable<Bill> entities)
        {
            foreach (var entity in entities)
            {
                Delete(entity);
            }
        }
    }
}

