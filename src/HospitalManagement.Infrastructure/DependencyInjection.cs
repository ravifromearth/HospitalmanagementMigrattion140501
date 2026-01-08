using System.Linq;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Domain.Interfaces;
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
    /// WHY CHANGED: 
    /// 1. The original ApplicationDbContext was not synchronized with the actual database.
    ///    Now uses the scaffolded HospitalDbContext that was generated from the existing database.
    /// 2. Migrated from ASP.NET Identity to use LoginTable from the scaffolded database.
    /// 
    /// WHAT CHANGED:
    /// - Replaced ApplicationDbContext with HospitalDbContext for business entities
    /// - Removed AppIdentityDbContext (no longer using ASP.NET Identity)
    /// - Added LoginTableAuthService to replace Identity-based AuthService
    /// - Added AutoMapper registration with DbModelMappingProfile for entity-DbModel translation
    /// 
    /// HOW IT WORKS:
    /// - HospitalDbContext is registered for all database operations (scaffolded from DB)
    /// - LoginTableAuthService uses LoginTable for authentication instead of ASP.NET Identity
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
            // Add DbContext - using scaffolded HospitalDbContext for all database operations
            // WHY: HospitalDbContext is generated from the actual database schema via scaffolding
            // and accurately represents the database structure including LoginTable for auth
            services.AddDbContext<HospitalDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(HospitalDbContext).Assembly.FullName)));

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

            // Remove the Application layer's AuthService registration that depends on Identity
            // WHY: The Application layer registers AuthService which requires UserManager<ApplicationUser>.
            // Since we removed ASP.NET Identity, we must remove that registration and replace it.
            var authServiceDescriptor = services.FirstOrDefault(
                d => d.ServiceType == typeof(IAuthService));
            if (authServiceDescriptor != null)
            {
                services.Remove(authServiceDescriptor);
            }

            // Add LoginTable-based AuthService implementation
            // WHY: Replaces ASP.NET Identity-based AuthService with one that uses
            // the scaffolded LoginTable for authentication.
            services.AddScoped<IAuthService, LoginTableAuthService>();

            return services;
        }
    }
}
