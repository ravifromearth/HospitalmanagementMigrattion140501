using AutoMapper;
using FluentAssertions;
using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Application.Services;
using HospitalManagement.Domain.Interfaces;
using HospitalManagement.Web;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace HospitalManagement.IntegrationTests.Services
{
    public class AppointmentServiceTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly IAppointmentService _appointmentService;

        public AppointmentServiceTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;

            var scope = _factory.Services.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();
            _appointmentService = new AppointmentService(unitOfWork, mapper);
        }

        [Fact]
        public async Task GetAppointmentByIdAsync_ShouldReturnCorrectAppointment()
        {
            // Arrange
            var appointmentId = 1;

            // Act
            var appointment = await _appointmentService.GetAppointmentByIdAsync(appointmentId);

            // Assert
            appointment.Should().NotBeNull();
            appointment.AppointmentId.Should().Be(appointmentId);
            appointment.PatientName.Should().Be("James Wilson");
            appointment.DoctorName.Should().Be("Dr. John Smith");
            appointment.Status.Should().Be("Confirmed");
        }

        [Fact]
        public async Task GetAppointmentWithTreatmentByIdAsync_ShouldReturnAppointmentWithTreatment()
        {
            // Arrange
            var appointmentId = 1;

            // Act
            var appointmentWithTreatment = await _appointmentService.GetAppointmentWithTreatmentByIdAsync(appointmentId);

            // Assert
            appointmentWithTreatment.Should().NotBeNull();
            appointmentWithTreatment.AppointmentId.Should().Be(appointmentId);
            appointmentWithTreatment.PatientName.Should().Be("James Wilson");
            appointmentWithTreatment.DoctorName.Should().Be("Dr. John Smith");
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_ShouldReturnAvailableSlots()
        {
            // Arrange
            var doctorId = 1;
            var patientId = 2;

            // Act
            var slots = await _appointmentService.GetAvailableSlotsAsync(doctorId, patientId);

            // Assert
            slots.Should().NotBeNull();
            slots.Should().HaveCountGreaterThan(0);
            // Should not include Sundays
            slots.Should().NotContain(s => DateTime.Parse(s.Date).DayOfWeek == DayOfWeek.Sunday);
            // Should be within working hours (9am to 5pm)
            slots.Should().OnlyContain(s => s.TimeSlot.StartsWith("9:") ||
                                            s.TimeSlot.StartsWith("10:") ||
                                            s.TimeSlot.StartsWith("11:") ||
                                            s.TimeSlot.StartsWith("12:") ||
                                            s.TimeSlot.StartsWith("13:") ||
                                            s.TimeSlot.StartsWith("14:") ||
                                            s.TimeSlot.StartsWith("15:") ||
                                            s.TimeSlot.StartsWith("16:"));
        }

        [Fact]
        public async Task CreateAppointmentAsync_ShouldAddNewAppointment()
        {
            // Arrange
            var futureDate = DateTime.Now.AddDays(3);
            futureDate = new DateTime(futureDate.Year, futureDate.Month, futureDate.Day, 14, 0, 0); // 2 PM

            // Skip if future date is Sunday
            if (futureDate.DayOfWeek == DayOfWeek.Sunday)
                futureDate = futureDate.AddDays(1);

            var newAppointment = new CreateAppointmentDto
            {
                PatientId = 1,
                DoctorId = 2,
                AppointmentDate = futureDate
            };

            // Act
            var appointmentId = await _appointmentService.CreateAppointmentAsync(newAppointment);
            var createdAppointment = await _appointmentService.GetAppointmentByIdAsync(appointmentId);

            // Assert
            appointmentId.Should().BeGreaterThan(0);
            createdAppointment.Should().NotBeNull();
            createdAppointment.PatientId.Should().Be(newAppointment.PatientId);
            createdAppointment.DoctorId.Should().Be(newAppointment.DoctorId);
            createdAppointment.AppointmentDate.Date.Should().Be(newAppointment.AppointmentDate.Date);
            createdAppointment.AppointmentDate.Hour.Should().Be(newAppointment.AppointmentDate.Hour);
            createdAppointment.Status.Should().Be("Pending");
        }

        [Fact]
        public async Task UpdateAppointmentStatusAsync_ShouldUpdateStatus()
        {
            // Arrange
            var appointmentId = 2;
            var updateDto = new UpdateAppointmentDto
            {
                AppointmentId = appointmentId,
                Status = "Confirmed"
            };

            // Act
            var result = await _appointmentService.UpdateAppointmentStatusAsync(updateDto);
            var updatedAppointment = await _appointmentService.GetAppointmentByIdAsync(appointmentId);

            // Assert
            result.Should().BeTrue();
            updatedAppointment.Should().NotBeNull();
            updatedAppointment.AppointmentId.Should().Be(appointmentId);
            updatedAppointment.Status.Should().Be("Confirmed");
        }

        [Fact]
        public async Task GetAppointmentsByPatientAsync_ShouldReturnPatientAppointments()
        {
            // Arrange
            var patientId = 1;

            // Act
            var appointments = await _appointmentService.GetAppointmentsByPatientAsync(patientId);

            // Assert
            appointments.Should().NotBeNull();
            appointments.Should().HaveCountGreaterThan(0);
            appointments.Should().OnlyContain(a => a.PatientId == patientId);
        }

        [Fact]
        public async Task GetAppointmentsByDoctorAsync_ShouldReturnDoctorAppointments()
        {
            // Arrange
            var doctorId = 1;

            // Act
            var appointments = await _appointmentService.GetAppointmentsByDoctorAsync(doctorId);

            // Assert
            appointments.Should().NotBeNull();
            appointments.Should().HaveCountGreaterThan(0);
            appointments.Should().OnlyContain(a => a.DoctorId == doctorId);
        }
    }
}