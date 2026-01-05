using AutoMapper;
using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Services
{
    /// <summary>
    /// Implementation of the Patient service
    /// </summary>
    public class PatientService : IPatientService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public PatientService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<PatientDto>> GetAllPatientsAsync(string searchQuery = "")
        {
            IQueryable<Patient> patientsQuery = _unitOfWork.Patients.GetAll();

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                searchQuery = searchQuery.Trim().ToLower();
                patientsQuery = patientsQuery.Where(p =>
                    p.Name.ToLower().Contains(searchQuery) ||
                    p.Email.ToLower().Contains(searchQuery) ||
                    p.Phone.Contains(searchQuery)
                );
            }

            var patients = await patientsQuery.ToListAsync();
            return _mapper.Map<IEnumerable<PatientDto>>(patients);
        }

        /// <inheritdoc/>
        public async Task<PatientDto> GetPatientByIdAsync(int id)
        {
            var patient = await _unitOfWork.Patients.GetByIdAsync(id);
            return _mapper.Map<PatientDto>(patient);
        }

        /// <inheritdoc/>
        public async Task<PatientDto> GetPatientByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email cannot be null or empty", nameof(email));

            var patient = await _unitOfWork.Patients.FirstOrDefaultAsync(p => p.Email == email);
            return _mapper.Map<PatientDto>(patient);
        }

        /// <inheritdoc/>
        public async Task<int> CreatePatientAsync(CreatePatientDto patientDto)
        {
            if (patientDto == null)
                throw new ArgumentNullException(nameof(patientDto));

            // Check if patient with same email already exists
            var existingPatient = await _unitOfWork.Patients.FirstOrDefaultAsync(p => p.Email == patientDto.Email);
            if (existingPatient != null)
                throw new InvalidOperationException($"Patient with email {patientDto.Email} already exists");

            var patient = _mapper.Map<Patient>(patientDto);
            await _unitOfWork.Patients.AddAsync(patient);
            await _unitOfWork.SaveChangesAsync();

            return patient.PatientId;
        }

        /// <inheritdoc/>
        public async Task<bool> UpdatePatientAsync(UpdatePatientDto patientDto)
        {
            if (patientDto == null)
                throw new ArgumentNullException(nameof(patientDto));

            var patient = await _unitOfWork.Patients.GetByIdAsync(patientDto.PatientId);
            if (patient == null)
                return false;

            // Only update specific properties, not the whole entity
            patient.Name = patientDto.Name;
            patient.Phone = patientDto.Phone;
            patient.Address = patientDto.Address;

            _unitOfWork.Patients.Update(patient);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeletePatientAsync(int id)
        {
            var patient = await _unitOfWork.Patients.GetByIdAsync(id);
            if (patient == null)
                return false;

            // Check if patient has active appointments
            var hasActiveAppointments = await _unitOfWork.Appointments
                .Find(a => a.PatientId == id && a.Status != "Completed" && a.Status != "Cancelled")
                .AnyAsync();

            if (hasActiveAppointments)
                throw new InvalidOperationException("Cannot delete patient with active appointments");

            _unitOfWork.Patients.Delete(patient);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<AppointmentDto> GetCurrentAppointmentAsync(int patientId)
        {
            var appointment = await _unitOfWork.Appointments
                .Find(a =>
                    a.PatientId == patientId &&
                    (a.Status == "Pending" || a.Status == "Confirmed") &&
                    a.AppointmentDate >= DateTime.Today)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .OrderBy(a => a.AppointmentDate)
                .FirstOrDefaultAsync();

            return _mapper.Map<AppointmentDto>(appointment);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<TreatmentHistoryDto>> GetTreatmentHistoryAsync(int patientId)
        {
            var treatmentHistory = await _unitOfWork.TreatmentHistories
                .Find(th => th.PatientId == patientId)
                .Include(th => th.Patient)
                .Include(th => th.Doctor)
                .OrderByDescending(th => th.TreatmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<TreatmentHistoryDto>>(treatmentHistory);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<BillDto>> GetBillHistoryAsync(int patientId)
        {
            var bills = await _unitOfWork.Bills
                .Find(b => b.PatientId == patientId)
                .Include(b => b.Patient)
                .Include(b => b.Doctor)
                .OrderByDescending(b => b.BillDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<BillDto>>(bills);
        }
    }
}