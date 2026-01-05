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
    /// Implementation of the Appointment service
    /// </summary>
    public class AppointmentService : IAppointmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public AppointmentService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <inheritdoc/>
        public async Task<AppointmentDto> GetAppointmentByIdAsync(int id)
        {
            var appointment = await _unitOfWork.Appointments
                .Find(a => a.AppointmentId == id)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync();

            return _mapper.Map<AppointmentDto>(appointment);
        }

        /// <inheritdoc/>
        public async Task<AppointmentWithTreatmentDto> GetAppointmentWithTreatmentByIdAsync(int id)
        {
            var appointment = await _unitOfWork.Appointments
                .Find(a => a.AppointmentId == id)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.TreatmentHistory)
                .FirstOrDefaultAsync();

            return _mapper.Map<AppointmentWithTreatmentDto>(appointment);
        }

        /// <inheritdoc/>
        public async Task<AppointmentWithBillDto> GetAppointmentWithBillByIdAsync(int id)
        {
            var appointment = await _unitOfWork.Appointments
                .Find(a => a.AppointmentId == id)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Bill)
                .FirstOrDefaultAsync();

            return _mapper.Map<AppointmentWithBillDto>(appointment);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<AppointmentSlotDto>> GetAvailableSlotsAsync(int doctorId, int patientId)
        {
            // Check if doctor exists
            var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);
            if (doctor == null || !doctor.Status)
                throw new InvalidOperationException("Doctor not found or inactive");

            // Check if patient exists
            var patient = await _unitOfWork.Patients.GetByIdAsync(patientId);
            if (patient == null)
                throw new InvalidOperationException("Patient not found");

            // Get doctor's existing appointments for next 7 days
            var startDate = DateTime.Today;
            var endDate = startDate.AddDays(7);

            var existingAppointments = await _unitOfWork.Appointments
                .Find(a =>
                    a.DoctorId == doctorId &&
                    a.AppointmentDate >= startDate &&
                    a.AppointmentDate < endDate &&
                    a.Status != "Cancelled")
                .ToListAsync();

            // Generate available slots (9am to 5pm, every hour, for next 7 days)
            var availableSlots = new List<AppointmentSlotDto>();
            var slotId = 1;

            for (var date = startDate; date < endDate; date = date.AddDays(1))
            {
                // Skip Sundays
                if (date.DayOfWeek == DayOfWeek.Sunday)
                    continue;

                for (var hour = 9; hour < 17; hour++)
                {
                    var slotTime = new DateTime(date.Year, date.Month, date.Day, hour, 0, 0);

                    // Check if this slot is already booked
                    if (!existingAppointments.Any(a =>
                        a.AppointmentDate.Year == slotTime.Year &&
                        a.AppointmentDate.Month == slotTime.Month &&
                        a.AppointmentDate.Day == slotTime.Day &&
                        a.AppointmentDate.Hour == slotTime.Hour))
                    {
                        availableSlots.Add(new AppointmentSlotDto
                        {
                            SlotId = slotId++,
                            TimeSlot = $"{hour}:00 - {hour+1}:00",
                            Date = slotTime.ToString("yyyy-MM-dd")
                        });
                    }
                }
            }

            return availableSlots;
        }

        /// <inheritdoc/>
        public async Task<int> CreateAppointmentAsync(CreateAppointmentDto appointmentDto)
        {
            if (appointmentDto == null)
                throw new ArgumentNullException(nameof(appointmentDto));

            // Check if doctor exists
            var doctor = await _unitOfWork.Doctors.GetByIdAsync(appointmentDto.DoctorId);
            if (doctor == null || !doctor.Status)
                throw new InvalidOperationException("Doctor not found or inactive");

            // Check if patient exists
            var patient = await _unitOfWork.Patients.GetByIdAsync(appointmentDto.PatientId);
            if (patient == null)
                throw new InvalidOperationException("Patient not found");

            // Check if appointment time is available
            var existingAppointment = await _unitOfWork.Appointments
                .Find(a =>
                    a.DoctorId == appointmentDto.DoctorId &&
                    a.AppointmentDate.Year == appointmentDto.AppointmentDate.Year &&
                    a.AppointmentDate.Month == appointmentDto.AppointmentDate.Month &&
                    a.AppointmentDate.Day == appointmentDto.AppointmentDate.Day &&
                    a.AppointmentDate.Hour == appointmentDto.AppointmentDate.Hour &&
                    a.Status != "Cancelled")
                .AnyAsync();

            if (existingAppointment)
                throw new InvalidOperationException("Appointment slot is already booked");

            // Check if appointment date is in the future
            if (appointmentDto.AppointmentDate < DateTime.Now)
                throw new InvalidOperationException("Appointment date must be in the future");

            // Check if appointment date is a Sunday
            if (appointmentDto.AppointmentDate.DayOfWeek == DayOfWeek.Sunday)
                throw new InvalidOperationException("Appointments are not available on Sundays");

            // Check if appointment time is within working hours (9am to 5pm)
            if (appointmentDto.AppointmentDate.Hour < 9 || appointmentDto.AppointmentDate.Hour >= 17)
                throw new InvalidOperationException("Appointments are only available between 9:00 AM and 5:00 PM");

            // Create appointment
            var appointment = _mapper.Map<Appointment>(appointmentDto);
            await _unitOfWork.Appointments.AddAsync(appointment);
            await _unitOfWork.SaveChangesAsync();

            return appointment.AppointmentId;
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateAppointmentStatusAsync(UpdateAppointmentDto appointmentDto)
        {
            if (appointmentDto == null)
                throw new ArgumentNullException(nameof(appointmentDto));

            var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentDto.AppointmentId);
            if (appointment == null)
                return false;

            // Only allow specific status transitions
            var validTransitions = new Dictionary<string, List<string>>
            {
                { "Pending", new List<string> { "Confirmed", "Cancelled" } },
                { "Confirmed", new List<string> { "Completed", "Cancelled" } }
            };

            if (!validTransitions.ContainsKey(appointment.Status) ||
                !validTransitions[appointment.Status].Contains(appointmentDto.Status))
            {
                throw new InvalidOperationException($"Cannot change appointment status from '{appointment.Status}' to '{appointmentDto.Status}'");
            }

            appointment.Status = appointmentDto.Status;
            _unitOfWork.Appointments.Update(appointment);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAppointmentAsync(int id)
        {
            var appointment = await _unitOfWork.Appointments.GetByIdAsync(id);
            if (appointment == null)
                return false;

            // Only allow deletion of pending appointments
            if (appointment.Status != "Pending")
                throw new InvalidOperationException("Only pending appointments can be deleted");

            // Don't actually delete, just set status to Cancelled
            appointment.Status = "Cancelled";
            _unitOfWork.Appointments.Update(appointment);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<AppointmentDto>> GetAppointmentsByPatientAsync(int patientId, string status = "")
        {
            IQueryable<Domain.Entities.Appointment> appointmentsQuery = _unitOfWork.Appointments
                .Find(a => a.PatientId == patientId);

            // Include related entities
            appointmentsQuery = appointmentsQuery
                .Include(a => a.Patient)
                .Include(a => a.Doctor);

            if (!string.IsNullOrWhiteSpace(status))
            {
                appointmentsQuery = appointmentsQuery.Where(a => a.Status == status);
            }

            var appointments = await appointmentsQuery
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<AppointmentDto>> GetAppointmentsByDoctorAsync(int doctorId, string status = "")
        {
            IQueryable<Domain.Entities.Appointment> appointmentsQuery = _unitOfWork.Appointments
                .Find(a => a.DoctorId == doctorId);

            // Include related entities
            appointmentsQuery = appointmentsQuery
                .Include(a => a.Patient)
                .Include(a => a.Doctor);

            if (!string.IsNullOrWhiteSpace(status))
            {
                appointmentsQuery = appointmentsQuery.Where(a => a.Status == status);
            }

            var appointments = await appointmentsQuery
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
        }

        /// <inheritdoc/>
        public async Task<bool> AddFeedbackAsync(int appointmentId)
        {
            var appointment = await _unitOfWork.Appointments
                .Find(a => a.AppointmentId == appointmentId && a.Status == "Completed")
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync();

            if (appointment == null)
                return false;

            // Check if feedback is already given
            if (appointment.IsFeedbackGiven)
                throw new InvalidOperationException("Feedback has already been given for this appointment");

            // Mark feedback as given
            appointment.IsFeedbackGiven = true;
            _unitOfWork.Appointments.Update(appointment);

            // Update doctor's reputation
            if (appointment.Doctor != null)
            {
                // Simple reputation algorithm: Increase by 0.1 for each feedback (max 5.0)
                appointment.Doctor.ReputationIndex = Math.Min(5.0f, appointment.Doctor.ReputationIndex + 0.1f);
                _unitOfWork.Doctors.Update(appointment.Doctor);
            }

            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<AppointmentDto>> GetPendingFeedbackAppointmentsAsync(int patientId)
        {
            var appointments = await _unitOfWork.Appointments
                .Find(a => a.PatientId == patientId && a.Status == "Completed" && !a.IsFeedbackGiven)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
        }
    }
}