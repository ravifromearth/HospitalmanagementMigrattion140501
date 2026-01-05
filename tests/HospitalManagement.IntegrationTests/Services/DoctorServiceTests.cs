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
    public class DoctorServiceTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly IDoctorService _doctorService;

        public DoctorServiceTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;

            var scope = _factory.Services.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();
            _doctorService = new DoctorService(unitOfWork, mapper);
        }

        [Fact]
        public async Task GetAllDoctorsAsync_ShouldReturnAllActiveDoctors()
        {
            // Act
            var doctors = await _doctorService.GetAllDoctorsAsync();

            // Assert
            doctors.Should().NotBeNull();
            doctors.Should().HaveCountGreaterThan(0);
            doctors.Should().Contain(d => d.Email == "john.smith@hospital.com");
            doctors.Should().Contain(d => d.Email == "sarah.johnson@hospital.com");
        }

        [Fact]
        public async Task GetDoctorByIdAsync_ShouldReturnCorrectDoctor()
        {
            // Arrange
            var doctorId = 1;

            // Act
            var doctor = await _doctorService.GetDoctorByIdAsync(doctorId);

            // Assert
            doctor.Should().NotBeNull();
            doctor.DoctorId.Should().Be(doctorId);
            doctor.Name.Should().Be("Dr. John Smith");
            doctor.Email.Should().Be("john.smith@hospital.com");
            doctor.DepartmentName.Should().Be("General Medicine");
        }

        [Fact]
        public async Task GetDoctorsByDepartmentAsync_ShouldReturnDoctorsInSpecifiedDepartment()
        {
            // Arrange
            var departmentName = "Cardiology";

            // Act
            var doctors = await _doctorService.GetDoctorsByDepartmentAsync(departmentName);

            // Assert
            doctors.Should().NotBeNull();
            doctors.Should().HaveCountGreaterThan(0);
            doctors.Should().OnlyContain(d => d.DepartmentName == departmentName);
            doctors.Should().Contain(d => d.Name == "Dr. Sarah Johnson");
        }

        [Fact]
        public async Task GetDoctorProfileAsync_ShouldReturnDoctorProfile()
        {
            // Arrange
            var doctorId = 2;

            // Act
            var profile = await _doctorService.GetDoctorProfileAsync(doctorId);

            // Assert
            profile.Should().NotBeNull();
            profile.DoctorId.Should().Be(doctorId);
            profile.Name.Should().Be("Dr. Sarah Johnson");
            profile.DepartmentName.Should().Be("Cardiology");
            profile.Specialization.Should().Be("Cardiologist");
            profile.ChargesPerVisit.Should().Be(200);
        }

        [Fact]
        public async Task CreateDoctorAsync_ShouldAddNewDoctor()
        {
            // Arrange
            var newDoctor = new CreateDoctorDto
            {
                Name = "Dr. Michael Brown",
                Email = "michael.brown@hospital.com",
                Password = "Password123",
                Phone = "3334445555",
                Address = "789 Medical Center",
                BirthDate = new DateTime(1975, 3, 20),
                Gender = "M",
                DepartmentId = 1,
                Experience = 15,
                Salary = 110000,
                ChargesPerVisit = 175,
                Qualification = "MD, MBBS",
                Specialization = "Neurologist"
            };

            // Act
            var doctorId = await _doctorService.CreateDoctorAsync(newDoctor);
            var createdDoctor = await _doctorService.GetDoctorByIdAsync(doctorId);

            // Assert
            doctorId.Should().BeGreaterThan(0);
            createdDoctor.Should().NotBeNull();
            createdDoctor.Name.Should().Be(newDoctor.Name);
            createdDoctor.Email.Should().Be(newDoctor.Email);
            createdDoctor.DepartmentId.Should().Be(newDoctor.DepartmentId);
            createdDoctor.Specialization.Should().Be(newDoctor.Specialization);
        }

        [Fact]
        public async Task GetPendingAppointmentsAsync_ShouldReturnPendingAppointments()
        {
            // Arrange
            var doctorId = 2;

            // Act
            var appointments = await _doctorService.GetPendingAppointmentsAsync(doctorId);

            // Assert
            appointments.Should().NotBeNull();
            appointments.Should().HaveCountGreaterThan(0);
            appointments.Should().OnlyContain(a => a.Status == "Pending" || a.Status == "Confirmed");
            appointments.Should().OnlyContain(a => a.DoctorId == doctorId);
        }
    }
}