using System.Reflection;
using FluentValidation;
using HospitalManagement.Application.Common.Mappings;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Application
{
    /// <summary>
    /// Extension methods for registering Application layer dependencies
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Add application services to DI container
        /// </summary>
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            // Add AutoMapper
            services.AddAutoMapper(typeof(MappingProfile));

            // Add FluentValidation
            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

            // Add MediatR
            services.AddMediatR(cfg => {
                cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            });

            // Register application services
            services.AddScoped<IPatientService, PatientService>();
            services.AddScoped<IDoctorService, DoctorService>();
            services.AddScoped<IAppointmentService, AppointmentService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IAdminService, AdminService>();

            return services;
        }
    }
}