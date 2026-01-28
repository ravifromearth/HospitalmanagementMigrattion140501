using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;

namespace HospitalManagement.IntegrationTests
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<HospitalDbContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<HospitalDbContext>(options =>
                {
                    options.UseInMemoryDatabase("TestDatabase");
                });

                var serviceProvider = services.BuildServiceProvider();

                using var scope = serviceProvider.CreateScope();
                var scopedServices = scope.ServiceProvider;
                var context = scopedServices.GetRequiredService<HospitalDbContext>();
                var logger = scopedServices.GetRequiredService<ILogger<CustomWebApplicationFactory>>();

                context.Database.EnsureCreated();

                try
                {
                    SeedTestData(context);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error seeding test data: {Message}", ex.Message);
                }
            });
        }

        private static void SeedTestData(HospitalDbContext context)
        {
            if (!context.Departments.Any())
            {
                context.Departments.AddRange(
                    new Department { DeptNo = 1, DeptName = "General Medicine" },
                    new Department { DeptNo = 2, DeptName = "Cardiology" }
                );
                context.SaveChanges();
            }

            if (!context.LoginTables.Any())
            {
                context.LoginTables.AddRange(
                    new LoginTable { Email = "admin@hospital.com", Password = "Admin@123", Type = 3 },
                    new LoginTable { Email = "doctor@hospital.com", Password = "Doctor@123", Type = 2 },
                    new LoginTable { Email = "patient@hospital.com", Password = "Patient@123", Type = 1 }
                );
                context.SaveChanges();
            }
        }
    }
}
