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
    public class PatientServiceTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly IPatientService _patientService;

        public PatientServiceTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;

            var scope = _factory.Services.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();
            _patientService = new PatientService(unitOfWork, mapper);
        }

        [Fact]
        public async Task GetAllPatientsAsync_ShouldReturnAllPatients()
        {
            // Act
            var patients = await _patientService.GetAllPatientsAsync();

            // Assert
            patients.Should().NotBeNull();
            patients.Should().HaveCountGreaterThan(0);
            patients.Should().Contain(p => p.Email == "james.wilson@example.com");
            patients.Should().Contain(p => p.Email == "emily.davis@example.com");
        }

        [Fact]
        public async Task GetPatientByIdAsync_ShouldReturnCorrectPatient()
        {
            // Arrange
            var patientId = 1;

            // Act
            var patient = await _patientService.GetPatientByIdAsync(patientId);

            // Assert
            patient.Should().NotBeNull();
            patient.PatientId.Should().Be(patientId);
            patient.Name.Should().Be("James Wilson");
            patient.Email.Should().Be("james.wilson@example.com");
        }

        [Fact]
        public async Task GetPatientByEmailAsync_ShouldReturnCorrectPatient()
        {
            // Arrange
            var email = "james.wilson@example.com";

            // Act
            var patient = await _patientService.GetPatientByEmailAsync(email);

            // Assert
            patient.Should().NotBeNull();
            patient.Email.Should().Be(email);
            patient.Name.Should().Be("James Wilson");
        }

        [Fact]
        public async Task CreatePatientAsync_ShouldAddNewPatient()
        {
            // Arrange
            var newPatient = new CreatePatientDto
            {
                Name = "Robert Brown",
                Email = "robert.brown@example.com",
                Password = "Password123",
                Phone = "1231231234",
                Address = "456 New Street",
                BirthDate = new DateTime(1985, 6, 15),
                Gender = "M"
            };

            // Act
            var patientId = await _patientService.CreatePatientAsync(newPatient);
            var createdPatient = await _patientService.GetPatientByIdAsync(patientId);

            // Assert
            patientId.Should().BeGreaterThan(0);
            createdPatient.Should().NotBeNull();
            createdPatient.Name.Should().Be(newPatient.Name);
            createdPatient.Email.Should().Be(newPatient.Email);
            createdPatient.Phone.Should().Be(newPatient.Phone);
        }

        [Fact]
        public async Task UpdatePatientAsync_ShouldUpdatePatientDetails()
        {
            // Arrange
            var patientId = 2;
            var updateDto = new UpdatePatientDto
            {
                PatientId = patientId,
                Name = "Emily Johnson",
                Phone = "5566778800",
                Address = "789 Updated Lane"
            };

            // Act
            var result = await _patientService.UpdatePatientAsync(updateDto);
            var updatedPatient = await _patientService.GetPatientByIdAsync(patientId);

            // Assert
            result.Should().BeTrue();
            updatedPatient.Should().NotBeNull();
            updatedPatient.PatientId.Should().Be(patientId);
            updatedPatient.Name.Should().Be(updateDto.Name);
            updatedPatient.Phone.Should().Be(updateDto.Phone);
            updatedPatient.Address.Should().Be(updateDto.Address);
        }

        [Fact]
        public async Task GetCurrentAppointmentAsync_ShouldReturnPatientAppointment()
        {
            // Arrange
            var patientId = 1;

            // Act
            var appointment = await _patientService.GetCurrentAppointmentAsync(patientId);

            // Assert
            appointment.Should().NotBeNull();
            appointment.PatientId.Should().Be(patientId);
            appointment.Status.Should().Be("Confirmed");
        }
    }
}