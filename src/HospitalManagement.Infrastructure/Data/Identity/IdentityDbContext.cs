using HospitalManagement.Domain.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Data.Identity
{
    /// <summary>
    /// DbContext for ASP.NET Identity operations.
    /// 
    /// WHY: The original ApplicationDbContext combined business entities with Identity.
    /// The scaffolded HospitalDbContext matches the actual database (which uses LoginTable for auth).
    /// This separate IdentityDbContext handles ASP.NET Identity operations for the Web layer.
    /// 
    /// WHAT: Provides Identity tables (AspNetUsers, AspNetRoles, etc.) for authentication/authorization.
    /// 
    /// HOW: Inherits from IdentityDbContext and configures Identity-specific tables.
    /// Uses a separate connection or the same connection with different table prefix.
    /// 
    /// WHERE: Infrastructure layer - Data/Identity folder
    /// 
    /// NOTE: In production, you may want to:
    /// 1. Migrate to use LoginTable from the scaffolded database instead of ASP.NET Identity, or
    /// 2. Add ASP.NET Identity tables to the existing database
    /// This implementation allows the existing Identity setup to work during the transition.
    /// </summary>
    public class AppIdentityDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Optionally configure Identity table names to use a prefix
            // to distinguish from other tables
            // builder.Entity<ApplicationUser>().ToTable("Identity_Users");
            // etc.
        }
    }
}

