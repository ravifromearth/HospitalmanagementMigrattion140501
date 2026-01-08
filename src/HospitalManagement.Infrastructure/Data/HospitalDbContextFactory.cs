using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;

namespace HospitalManagement.Infrastructure.Data
{
    /// <summary>
    /// Factory class for creating the DbContext during design time operations like migrations.
    /// 
    /// WHY CHANGED: Replaced ApplicationDbContextFactory to use HospitalDbContext instead of
    /// the old ApplicationDbContext. The scaffolded HospitalDbContext matches the actual database schema.
    /// 
    /// WHAT CHANGED:
    /// - Now creates HospitalDbContext instead of ApplicationDbContext
    /// - Updated namespace and class references
    /// 
    /// HOW IT WORKS:
    /// - Reads connection string from appsettings.json
    /// - Creates DbContextOptions for SQL Server
    /// - Returns configured HospitalDbContext instance
    /// 
    /// WHERE: Infrastructure layer - Data folder
    /// 
    /// NOTE: This factory is used by EF Core tools (dotnet ef) for design-time operations.
    /// Since HospitalDbContext was scaffolded from an existing database, migrations are typically
    /// not needed unless you want to manage schema changes through EF Core going forward.
    /// </summary>
    public class HospitalDbContextFactory : IDesignTimeDbContextFactory<HospitalDbContext>
    {
        public HospitalDbContext CreateDbContext(string[] args)
        {
            // Get the environment
            string environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

            // Build configuration
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile($"appsettings.{environment}.json", optional: true)
                .Build();

            // Get the connection string
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            // Create the DbContext options
            var optionsBuilder = new DbContextOptionsBuilder<HospitalDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new HospitalDbContext(optionsBuilder.Options);
        }
    }
}

