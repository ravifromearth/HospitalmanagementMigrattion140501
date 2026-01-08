using HospitalManagement.Domain.Interfaces;
using HospitalManagement.Infrastructure.Data.Identity;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Mappings;
using HospitalManagement.Infrastructure.Repositories;
using HospitalManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Infrastructure
{
    /// <summary>
    /// Extension methods for registering Infrastructure layer dependencies.
    /// 
    /// WHY CHANGED: The original ApplicationDbContext was not synchronized with the actual database.
    /// Now uses the scaffolded HospitalDbContext that was generated from the existing database.
    /// A separate AppIdentityDbContext handles ASP.NET Identity operations.
    /// 
    /// WHAT CHANGED:
    /// - Replaced ApplicationDbContext with HospitalDbContext for business entities
    /// - Added AppIdentityDbContext for ASP.NET Identity operations
    /// - Added AutoMapper registration with DbModelMappingProfile for entity-DbModel translation
    /// - Removed generic IRepository<> registration since repositories now need specific DbModel types
    /// 
    /// HOW IT WORKS:
    /// - HospitalDbContext is registered for business entity operations (scaffolded from DB)
    /// - AppIdentityDbContext is registered for Identity operations (users, roles, tokens)
    /// - AutoMapper handles Domain Entity <-> DbModel translation
    /// - UnitOfWork provides access to all repositories
    /// - Dapper service is available for raw SQL queries
    /// 
    /// WHERE: Infrastructure layer - root folder (DependencyInjection.cs)
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Add infrastructure services to DI container
        /// </summary>
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // Add DbContext - using scaffolded HospitalDbContext for business entities
            // WHY: HospitalDbContext is generated from the actual database schema via scaffolding
            // and accurately represents the database structure for business entities
            services.AddDbContext<HospitalDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(HospitalDbContext).Assembly.FullName)));

            // Add Identity DbContext - for ASP.NET Identity operations
            // WHY: The scaffolded database uses LoginTable for auth, but the Web layer uses
            // ASP.NET Identity. This separate context handles Identity tables.
            services.AddDbContext<AppIdentityDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(AppIdentityDbContext).Assembly.FullName)));

            // Add AutoMapper with Infrastructure mapping profile
            // WHY: DbModelMappingProfile maps between Domain entities and Scaffolded DbModels
            // This allows the Application layer to continue using Domain entities
            // while Infrastructure layer uses DbModels that match the database
            services.AddAutoMapper(cfg =>
            {
                // Add Infrastructure layer mappings (Domain Entity <-> DbModel)
                cfg.AddProfile<DbModelMappingProfile>();
            }, typeof(DependencyInjection).Assembly);

            // Add UnitOfWork - provides access to all repositories
            // WHY: UnitOfWork pattern ensures all repository operations use the same context
            // and can be committed together in a transaction
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Add Dapper service for raw SQL queries
            // WHY: Some complex queries may be more efficient with raw SQL
            services.AddTransient<IDapperService, DapperService>();

            return services;
        }
    }
}
