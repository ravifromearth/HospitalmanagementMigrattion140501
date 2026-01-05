using Microsoft.AspNetCore.Identity;
using System;

namespace HospitalManagement.Domain.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public int? PatientId { get; set; }
        public int? DoctorId { get; set; }
        public int? StaffId { get; set; }
        public int UserType { get; set; } // 1: Patient, 2: Doctor, 3: Admin
        public string? RefreshToken { get; set; }
        public DateTime RefreshTokenExpiryTime { get; set; }
    }
}