using HospitalManagement.Application.Interfaces;
using HospitalManagement.Domain.Interfaces;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Mappings;
using HospitalManagement.Infrastructure.Repositories;
using HospitalManagement.Infrastructure.Services;
using HospitalManagement.Infrastructure.Services.S3;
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

            // Add LoginTable-based AuthService implementation
            // WHY: Replaces ASP.NET Identity-based AuthService with one that uses
            // the scaffolded LoginTable for authentication.
            // NOTE: IAuthService is NOT registered in the Application layer anymore.
            services.AddScoped<IAuthService, LoginTableAuthService>();

            // Add Image Processing Service for converting and compressing images
            // WHY: Converts uploaded images to WebP format and compresses them
            // Reduces storage costs and improves load times
            services.AddSingleton<IImageProcessingService, ImageProcessingService>();

            // Add S3 Storage Service for profile images
            // WHY: Enables storing user profile images in AWS S3 bucket
            // Uses credentials from ~/.aws/credentials (default credential chain)
            services.AddSingleton<IS3StorageService, S3StorageService>();

            // Add Profile Image Service for managing profile images
            // WHY: Handles database operations for profile images and integrates with S3
            // Automatically processes images (WebP conversion + compression) before upload
            services.AddScoped<IProfileImageService, ProfileImageService>();

            return services;
        }
    }
}
