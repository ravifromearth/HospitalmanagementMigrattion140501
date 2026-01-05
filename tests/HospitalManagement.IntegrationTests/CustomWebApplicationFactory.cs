using HospitalManagement.Domain.Identity;
using HospitalManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using HospitalManagement.Web;

namespace HospitalManagement.IntegrationTests
{
    public class CustomWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                // Remove the existing DbContext registration
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                // Add a database context using an in-memory database for testing
                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseInMemoryDatabase("TestDatabase");
                });

                // Get service provider
                var serviceProvider = services.BuildServiceProvider();

                // Create a scope to obtain a reference to the database contexts
                using var scope = serviceProvider.CreateScope();
                var scopedServices = scope.ServiceProvider;
                var context = scopedServices.GetRequiredService<ApplicationDbContext>();
                var userManager = scopedServices.GetRequiredService<UserManager<ApplicationUser>>();
                var roleManager = scopedServices.GetRequiredService<RoleManager<IdentityRole>>();
                var logger = scopedServices.GetRequiredService<ILogger<CustomWebApplicationFactory>>();

                // Ensure the database is created
                context.Database.EnsureCreated();

                try
                {
                    // Seed the database with test data
                    SeedTestData(context, userManager, roleManager);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred seeding the database with test data. Error: {Message}", ex.Message);
                }
            });
        }

        private void SeedTestData(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            // Seed roles if they don't exist
            if (!roleManager.RoleExistsAsync("Admin").Result)
            {
                var role = new IdentityRole("Admin");
                roleManager.CreateAsync(role).Wait();
            }

            if (!roleManager.RoleExistsAsync("Doctor").Result)
            {
                var role = new IdentityRole("Doctor");
                roleManager.CreateAsync(role).Wait();
            }

            if (!roleManager.RoleExistsAsync("Patient").Result)
            {
                var role = new IdentityRole("Patient");
                roleManager.CreateAsync(role).Wait();
            }

            // Create departments
            var generalMedicine = new Domain.Entities.Department
            {
                DepartmentId = 1,
                DeptName = "General Medicine",
                Description = "General medicine department for primary care"
            };

            var cardiology = new Domain.Entities.Department
            {
                DepartmentId = 2,
                DeptName = "Cardiology",
                Description = "Cardiology department for heart-related issues"
            };

            context.Departments.Add(generalMedicine);
            context.Departments.Add(cardiology);

            // Create doctors
            var doctor1 = new Domain.Entities.Doctor
            {
                DoctorId = 1,
                Name = "Dr. John Smith",
                Email = "john.smith@hospital.com",
                Phone = "1234567890",
                Address = "123 Medical St",
                BirthDate = new DateTime(1980, 1, 15),
                Gender = 'M',
                DepartmentId = 1,
                Department = generalMedicine,
                Experience = 10,
                Salary = 100000,
                ChargesPerVisit = 150,
                Qualification = "MD",
                Specialization = "General Physician",
                ReputationIndex = 4.5f,
                PatientsTreated = 500,
                Status = true
            };

            var doctor2 = new Domain.Entities.Doctor
            {
                DoctorId = 2,
                Name = "Dr. Sarah Johnson",
                Email = "sarah.johnson@hospital.com",
                Phone = "0987654321",
                Address = "456 Health Ave",
                BirthDate = new DateTime(1985, 5, 20),
                Gender = 'F',
                DepartmentId = 2,
                Department = cardiology,
                Experience = 8,
                Salary = 120000,
                ChargesPerVisit = 200,
                Qualification = "MD, PhD",
                Specialization = "Cardiologist",
                ReputationIndex = 4.8f,
                PatientsTreated = 300,
                Status = true
            };

            context.Doctors.Add(doctor1);
            context.Doctors.Add(doctor2);

            // Create patients
            var patient1 = new Domain.Entities.Patient
            {
                PatientId = 1,
                Name = "James Wilson",
                Email = "james.wilson@example.com",
                Phone = "1122334455",
                Address = "789 Patient Lane",
                BirthDate = new DateTime(1990, 3, 10),
                Gender = 'M'
            };

            var patient2 = new Domain.Entities.Patient
            {
                PatientId = 2,
                Name = "Emily Davis",
                Email = "emily.davis@example.com",
                Phone = "5566778899",
                Address = "321 Recovery Road",
                BirthDate = new DateTime(1995, 7, 22),
                Gender = 'F'
            };

            context.Patients.Add(patient1);
            context.Patients.Add(patient2);

            // Create appointments
            var appointment1 = new Domain.Entities.Appointment
            {
                AppointmentId = 1,
                PatientId = 1,
                Patient = patient1,
                DoctorId = 1,
                Doctor = doctor1,
                AppointmentDate = DateTime.Now.AddDays(1),
                Status = "Confirmed",
                IsFeedbackGiven = false,
                CreatedAt = DateTime.Now.AddDays(-2)
            };

            var appointment2 = new Domain.Entities.Appointment
            {
                AppointmentId = 2,
                PatientId = 2,
                Patient = patient2,
                DoctorId = 2,
                Doctor = doctor2,
                AppointmentDate = DateTime.Now.AddDays(2),
                Status = "Pending",
                IsFeedbackGiven = false,
                CreatedAt = DateTime.Now.AddDays(-1)
            };

            context.Appointments.Add(appointment1);
            context.Appointments.Add(appointment2);

            // Create users
            var adminUser = new ApplicationUser
            {
                UserName = "admin@hospital.com",
                Email = "admin@hospital.com",
                FirstName = "Admin",
                LastName = "User",
                UserType = 3, // Admin
                EmailConfirmed = true
            };

            var doctorUser1 = new ApplicationUser
            {
                UserName = "john.smith@hospital.com",
                Email = "john.smith@hospital.com",
                FirstName = "John",
                LastName = "Smith",
                DoctorId = 1,
                UserType = 2, // Doctor
                EmailConfirmed = true
            };

            var patientUser1 = new ApplicationUser
            {
                UserName = "james.wilson@example.com",
                Email = "james.wilson@example.com",
                FirstName = "James",
                LastName = "Wilson",
                PatientId = 1,
                UserType = 1, // Patient
                EmailConfirmed = true
            };

            // Create users with passwords
            userManager.CreateAsync(adminUser, "Admin@123").Wait();
            userManager.CreateAsync(doctorUser1, "Doctor@123").Wait();
            userManager.CreateAsync(patientUser1, "Patient@123").Wait();

            // Assign roles
            userManager.AddToRoleAsync(adminUser, "Admin").Wait();
            userManager.AddToRoleAsync(doctorUser1, "Doctor").Wait();
            userManager.AddToRoleAsync(patientUser1, "Patient").Wait();

            context.SaveChanges();
        }
    }
}