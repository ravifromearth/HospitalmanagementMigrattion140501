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
    /// Implementation of the Doctor service
    /// </summary>
    public class DoctorService : IDoctorService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public DoctorService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<DoctorDto>> GetAllDoctorsAsync(string searchQuery = "")
        {
            IQueryable<Doctor> doctorsQuery = _unitOfWork.Doctors
                .GetAll()
                .Where(d => d.Status) // Only active doctors
                .Include(d => d.Department);

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                searchQuery = searchQuery.Trim().ToLower();
                doctorsQuery = doctorsQuery.Where(d =>
                    d.Name.ToLower().Contains(searchQuery) ||
                    d.Email.ToLower().Contains(searchQuery) ||
                    d.Phone.Contains(searchQuery) ||
                    d.Specialization.ToLower().Contains(searchQuery) ||
                    d.Department.DeptName.ToLower().Contains(searchQuery)
                );
            }

            var doctors = await doctorsQuery.ToListAsync();
            return _mapper.Map<IEnumerable<DoctorDto>>(doctors);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<DoctorDto>> GetDoctorsByDepartmentAsync(string departmentName)
        {
            if (string.IsNullOrWhiteSpace(departmentName))
                throw new ArgumentException("Department name cannot be null or empty", nameof(departmentName));

            var doctors = await _unitOfWork.Doctors
                .GetAll()
                .Where(d => d.Status && d.Department.DeptName.ToLower() == departmentName.ToLower())
                .Include(d => d.Department)
                .ToListAsync();

            return _mapper.Map<IEnumerable<DoctorDto>>(doctors);
        }

        /// <inheritdoc/>
        public async Task<DoctorDto> GetDoctorByIdAsync(int id)
        {
            var doctor = await _unitOfWork.Doctors
                .GetAll()
                .Where(d => d.DoctorId == id)
                .Include(d => d.Department)
                .FirstOrDefaultAsync();

            return _mapper.Map<DoctorDto>(doctor);
        }

        /// <inheritdoc/>
        public async Task<DoctorDto> GetDoctorByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email cannot be null or empty", nameof(email));

            var doctor = await _unitOfWork.Doctors
                .GetAll()
                .Where(d => d.Email == email)
                .Include(d => d.Department)
                .FirstOrDefaultAsync();

            return _mapper.Map<DoctorDto>(doctor);
        }

        /// <inheritdoc/>
        public async Task<DoctorProfileDto> GetDoctorProfileAsync(int id)
        {
            var doctor = await _unitOfWork.Doctors
                .GetAll()
                .Where(d => d.DoctorId == id)
                .Include(d => d.Department)
                .FirstOrDefaultAsync();

            return _mapper.Map<DoctorProfileDto>(doctor);
        }

        /// <inheritdoc/>
        public async Task<int> CreateDoctorAsync(CreateDoctorDto doctorDto)
        {
            if (doctorDto == null)
                throw new ArgumentNullException(nameof(doctorDto));

            // Check if doctor with same email already exists
            var existingDoctor = await _unitOfWork.Doctors
                .FirstOrDefaultAsync(d => d.Email == doctorDto.Email);

            if (existingDoctor != null)
                throw new InvalidOperationException($"Doctor with email {doctorDto.Email} already exists");

            // Check if department exists
            var department = await _unitOfWork.Departments.GetByIdAsync(doctorDto.DepartmentId);
            if (department == null)
                throw new InvalidOperationException($"Department with ID {doctorDto.DepartmentId} does not exist");

            var doctor = _mapper.Map<Doctor>(doctorDto);
            doctor.Status = true; // Active by default
            doctor.ReputationIndex = 0; // Start with zero reputation
            doctor.PatientsTreated = 0; // Start with zero patients treated

            await _unitOfWork.Doctors.AddAsync(doctor);
            await _unitOfWork.SaveChangesAsync();

            return doctor.DoctorId;
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateDoctorAsync(UpdateDoctorDto doctorDto)
        {
            if (doctorDto == null)
                throw new ArgumentNullException(nameof(doctorDto));

            var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorDto.DoctorId);
            if (doctor == null)
                return false;

            // Check if department exists if changing departments
            if (doctorDto.DepartmentId != 0 && doctorDto.DepartmentId != doctor.DepartmentId)
            {
                var department = await _unitOfWork.Departments.GetByIdAsync(doctorDto.DepartmentId);
                if (department == null)
                    throw new InvalidOperationException($"Department with ID {doctorDto.DepartmentId} does not exist");
            }

            // Only update specific properties, not the whole entity
            doctor.Name = doctorDto.Name;
            doctor.Phone = doctorDto.Phone;
            doctor.Address = doctorDto.Address;
            if (doctorDto.DepartmentId != 0)
                doctor.DepartmentId = doctorDto.DepartmentId;
            doctor.ChargesPerVisit = doctorDto.ChargesPerVisit;
            doctor.Qualification = doctorDto.Qualification;
            doctor.Specialization = doctorDto.Specialization;

            _unitOfWork.Doctors.Update(doctor);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteDoctorAsync(int id)
        {
            var doctor = await _unitOfWork.Doctors.GetByIdAsync(id);
            if (doctor == null)
                return false;

            // Check if doctor has active appointments
            var hasActiveAppointments = await _unitOfWork.Appointments
                .Find(a => a.DoctorId == id && a.Status != "Completed" && a.Status != "Cancelled")
                .AnyAsync();

            if (hasActiveAppointments)
                throw new InvalidOperationException("Cannot delete doctor with active appointments");

            // Soft delete - set status to inactive
            doctor.Status = false;
            _unitOfWork.Doctors.Update(doctor);

            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<AppointmentDto>> GetPendingAppointmentsAsync(int doctorId)
        {
            var pendingAppointments = await _unitOfWork.Appointments
                .Find(a =>
                    a.DoctorId == doctorId &&
                    (a.Status == "Pending" || a.Status == "Confirmed") &&
                    a.AppointmentDate >= DateTime.Today)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .OrderBy(a => a.AppointmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<AppointmentDto>>(pendingAppointments);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<AppointmentWithTreatmentDto>> GetTodaysAppointmentsAsync(int doctorId)
        {
            var today = DateTime.Today;
            var appointments = await _unitOfWork.Appointments
                .Find(a =>
                    a.DoctorId == doctorId &&
                    a.Status == "Confirmed" &&
                    a.AppointmentDate.Date == today)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.TreatmentHistory)
                .OrderBy(a => a.AppointmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<AppointmentWithTreatmentDto>>(appointments);
        }

        /// <inheritdoc/>
        public async Task<bool> UpdatePrescriptionAsync(int doctorId, int appointmentId, UpdateTreatmentHistoryDto treatmentHistoryDto)
        {
            if (treatmentHistoryDto == null)
                throw new ArgumentNullException(nameof(treatmentHistoryDto));

            var appointment = await _unitOfWork.Appointments
                .Find(a => a.AppointmentId == appointmentId && a.DoctorId == doctorId)
                .Include(a => a.TreatmentHistory)
                .FirstOrDefaultAsync();

            if (appointment == null)
                return false;

            // Check if treatment history exists
            if (appointment.TreatmentHistory == null)
            {
                // Create new treatment history
                var treatmentHistory = new TreatmentHistory
                {
                    AppointmentId = appointmentId,
                    PatientId = appointment.PatientId,
                    DoctorId = doctorId,
                    Disease = treatmentHistoryDto.Disease,
                    Progress = treatmentHistoryDto.Progress,
                    Prescription = treatmentHistoryDto.Prescription,
                    TreatmentDate = DateTime.Now
                };

                await _unitOfWork.TreatmentHistories.AddAsync(treatmentHistory);

                // Update appointment status to "Completed"
                appointment.Status = "Completed";
                _unitOfWork.Appointments.Update(appointment);

                // Update doctor's patients treated count
                var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);
                if (doctor != null)
                {
                    doctor.PatientsTreated++;
                    _unitOfWork.Doctors.Update(doctor);
                }
            }
            else
            {
                // Update existing treatment history
                appointment.TreatmentHistory.Disease = treatmentHistoryDto.Disease;
                appointment.TreatmentHistory.Progress = treatmentHistoryDto.Progress;
                appointment.TreatmentHistory.Prescription = treatmentHistoryDto.Prescription;

                _unitOfWork.TreatmentHistories.Update(appointment.TreatmentHistory);
            }

            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<TreatmentHistoryDto>> GetPatientHistoryAsync(int doctorId)
        {
            var treatmentHistory = await _unitOfWork.TreatmentHistories
                .Find(th => th.DoctorId == doctorId)
                .Include(th => th.Patient)
                .Include(th => th.Doctor)
                .OrderByDescending(th => th.TreatmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<TreatmentHistoryDto>>(treatmentHistory);
        }

        /// <inheritdoc/>
        public async Task<int> GenerateBillAsync(int doctorId, int appointmentId, decimal amount)
        {
            var appointment = await _unitOfWork.Appointments
                .Find(a => a.AppointmentId == appointmentId && a.DoctorId == doctorId && a.Status == "Completed")
                .Include(a => a.Bill)
                .FirstOrDefaultAsync();

            if (appointment == null)
                throw new InvalidOperationException("Appointment not found or not completed");

            // Check if bill already exists
            if (appointment.Bill != null)
                throw new InvalidOperationException("Bill already exists for this appointment");

            var bill = new Bill
            {
                AppointmentId = appointmentId,
                PatientId = appointment.PatientId,
                DoctorId = doctorId,
                Amount = amount,
                IsPaid = false,
                BillDate = DateTime.Now
            };

            await _unitOfWork.Bills.AddAsync(bill);
            await _unitOfWork.SaveChangesAsync();

            return bill.BillId;
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateBillPaymentAsync(int doctorId, int billId, bool isPaid)
        {
            var bill = await _unitOfWork.Bills.GetByIdAsync(billId);
            if (bill == null || bill.DoctorId != doctorId)
                return false;

            bill.IsPaid = isPaid;
            _unitOfWork.Bills.Update(bill);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }
    }
}