using AutoMapper;
using HospitalManagement.Domain.Entities;
using DbModels = HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;

namespace HospitalManagement.Infrastructure.Mappings
{
    /// <summary>
    /// AutoMapper profile for mapping between Domain Entities and Scaffolded DbModels.
    /// 
    /// WHY: The scaffolded DbModels represent the actual database schema (from database-first approach),
    /// while Domain entities represent the clean domain model used by the Application layer.
    /// This mapping bridges the gap without modifying the Domain or Application layers.
    /// 
    /// WHAT: Maps all property differences between Domain entities and DbModels including:
    /// - Different property names (e.g., PatientId vs PatientID, DepartmentId vs DeptNo)
    /// - Different data types (e.g., char vs string for Gender, decimal vs double for Salary)
    /// - Different date types (e.g., DateTime vs DateOnly for BirthDate)
    /// 
    /// HOW: Uses AutoMapper's ForMember() to handle property name and type conversions.
    /// Navigation properties are ignored to prevent circular references and lazy loading issues.
    /// </summary>
    public class DbModelMappingProfile : Profile
    {
        public DbModelMappingProfile()
        {
            // ============================================================
            // PATIENT MAPPINGS
            // ============================================================
            // Domain Patient -> DbModel Patient
            // Note: Email field exists in Domain but not in DbModel (LoginTable handles auth)
            CreateMap<Patient, DbModels.Patient>()
                .ForMember(dest => dest.PatientID, opt => opt.MapFrom(src => src.PatientId))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.BirthDate, opt => opt.MapFrom(src => DateOnly.FromDateTime(src.BirthDate)))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender.ToString()))
                .ForMember(dest => dest.Appointments, opt => opt.Ignore())
                .ForMember(dest => dest.PatientNavigation, opt => opt.Ignore());

            // DbModel Patient -> Domain Patient
            CreateMap<DbModels.Patient, Patient>()
                .ForMember(dest => dest.PatientId, opt => opt.MapFrom(src => src.PatientID))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => 
                    src.PatientNavigation != null ? src.PatientNavigation.Email : string.Empty))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone ?? string.Empty))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address ?? string.Empty))
                .ForMember(dest => dest.BirthDate, opt => opt.MapFrom(src => src.BirthDate.ToDateTime(TimeOnly.MinValue)))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => 
                    !string.IsNullOrEmpty(src.Gender) ? src.Gender[0] : 'U'))
                .ForMember(dest => dest.Appointments, opt => opt.Ignore())
                .ForMember(dest => dest.TreatmentHistories, opt => opt.Ignore())
                .ForMember(dest => dest.Bills, opt => opt.Ignore());

            // ============================================================
            // DOCTOR MAPPINGS
            // ============================================================
            // Domain Doctor -> DbModel Doctor
            CreateMap<Doctor, DbModels.Doctor>()
                .ForMember(dest => dest.DoctorID, opt => opt.MapFrom(src => src.DoctorId))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.BirthDate, opt => opt.MapFrom(src => DateOnly.FromDateTime(src.BirthDate)))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender.ToString()))
                .ForMember(dest => dest.DeptNo, opt => opt.MapFrom(src => src.DepartmentId))
                .ForMember(dest => dest.Charges_Per_Visit, opt => opt.MapFrom(src => (double)src.ChargesPerVisit))
                .ForMember(dest => dest.MonthlySalary, opt => opt.MapFrom(src => (double)src.Salary))
                .ForMember(dest => dest.Qualification, opt => opt.MapFrom(src => src.Qualification))
                .ForMember(dest => dest.Specialization, opt => opt.MapFrom(src => src.Specialization))
                .ForMember(dest => dest.Work_Experience, opt => opt.MapFrom(src => src.Experience))
                .ForMember(dest => dest.ReputeIndex, opt => opt.MapFrom(src => (double)src.ReputationIndex))
                .ForMember(dest => dest.Patients_Treated, opt => opt.MapFrom(src => src.PatientsTreated))
                .ForMember(dest => dest.status, opt => opt.MapFrom(src => src.Status ? 1 : 0))
                .ForMember(dest => dest.Appointments, opt => opt.Ignore())
                .ForMember(dest => dest.DeptNoNavigation, opt => opt.Ignore());

            // DbModel Doctor -> Domain Doctor
            CreateMap<DbModels.Doctor, Doctor>()
                .ForMember(dest => dest.DoctorId, opt => opt.MapFrom(src => src.DoctorID))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => string.Empty)) // Email from LoginTable
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone ?? string.Empty))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address ?? string.Empty))
                .ForMember(dest => dest.BirthDate, opt => opt.MapFrom(src => src.BirthDate.ToDateTime(TimeOnly.MinValue)))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => 
                    !string.IsNullOrEmpty(src.Gender) ? src.Gender[0] : 'U'))
                .ForMember(dest => dest.DepartmentId, opt => opt.MapFrom(src => src.DeptNo))
                .ForMember(dest => dest.Experience, opt => opt.MapFrom(src => src.Work_Experience ?? 0))
                .ForMember(dest => dest.Salary, opt => opt.MapFrom(src => (decimal)(src.MonthlySalary ?? 0)))
                .ForMember(dest => dest.ChargesPerVisit, opt => opt.MapFrom(src => (decimal)src.Charges_Per_Visit))
                .ForMember(dest => dest.Qualification, opt => opt.MapFrom(src => src.Qualification))
                .ForMember(dest => dest.Specialization, opt => opt.MapFrom(src => src.Specialization ?? string.Empty))
                .ForMember(dest => dest.ReputationIndex, opt => opt.MapFrom(src => (float)(src.ReputeIndex ?? 0)))
                .ForMember(dest => dest.PatientsTreated, opt => opt.MapFrom(src => src.Patients_Treated))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.status == 1))
                .ForMember(dest => dest.Department, opt => opt.Ignore())
                .ForMember(dest => dest.Appointments, opt => opt.Ignore())
                .ForMember(dest => dest.TreatmentHistories, opt => opt.Ignore())
                .ForMember(dest => dest.Bills, opt => opt.Ignore());

            // ============================================================
            // DEPARTMENT MAPPINGS
            // ============================================================
            // Domain Department -> DbModel Department
            CreateMap<Department, DbModels.Department>()
                .ForMember(dest => dest.DeptNo, opt => opt.MapFrom(src => src.DepartmentId))
                .ForMember(dest => dest.DeptName, opt => opt.MapFrom(src => src.DeptName))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description))
                .ForMember(dest => dest.Doctors, opt => opt.Ignore());

            // DbModel Department -> Domain Department
            CreateMap<DbModels.Department, Department>()
                .ForMember(dest => dest.DepartmentId, opt => opt.MapFrom(src => src.DeptNo))
                .ForMember(dest => dest.DeptName, opt => opt.MapFrom(src => src.DeptName))
                .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description ?? string.Empty))
                .ForMember(dest => dest.Doctors, opt => opt.Ignore());

            // ============================================================
            // APPOINTMENT MAPPINGS
            // Note: Scaffolded Appointment includes TreatmentHistory and Bill fields directly
            // ============================================================
            // Domain Appointment -> DbModel Appointment
            CreateMap<Appointment, DbModels.Appointment>()
                .ForMember(dest => dest.AppointID, opt => opt.MapFrom(src => src.AppointmentId))
                .ForMember(dest => dest.PatientID, opt => opt.MapFrom(src => src.PatientId))
                .ForMember(dest => dest.DoctorID, opt => opt.MapFrom(src => src.DoctorId))
                .ForMember(dest => dest.Date, opt => opt.MapFrom(src => src.AppointmentDate))
                .ForMember(dest => dest.Appointment_Status, opt => opt.MapFrom(src => MapStatusToInt(src.Status)))
                .ForMember(dest => dest.FeedbackStatus, opt => opt.MapFrom(src => src.IsFeedbackGiven ? 1 : 0))
                .ForMember(dest => dest.Bill_Amount, opt => opt.MapFrom(src => 
                    src.Bill != null ? (double)src.Bill.Amount : (double?)null))
                .ForMember(dest => dest.Bill_Status, opt => opt.MapFrom(src => 
                    src.Bill != null ? (src.Bill.IsPaid ? "Paid" : "Unpaid") : null))
                .ForMember(dest => dest.Disease, opt => opt.MapFrom(src => 
                    src.TreatmentHistory != null ? src.TreatmentHistory.Disease : null))
                .ForMember(dest => dest.Progress, opt => opt.MapFrom(src => 
                    src.TreatmentHistory != null ? src.TreatmentHistory.Progress : null))
                .ForMember(dest => dest.Prescription, opt => opt.MapFrom(src => 
                    src.TreatmentHistory != null ? src.TreatmentHistory.Prescription : null))
                .ForMember(dest => dest.DoctorNotification, opt => opt.Ignore())
                .ForMember(dest => dest.PatientNotification, opt => opt.Ignore())
                .ForMember(dest => dest.Doctor, opt => opt.Ignore())
                .ForMember(dest => dest.Patient, opt => opt.Ignore());

            // DbModel Appointment -> Domain Appointment
            CreateMap<DbModels.Appointment, Appointment>()
                .ForMember(dest => dest.AppointmentId, opt => opt.MapFrom(src => src.AppointID))
                .ForMember(dest => dest.PatientId, opt => opt.MapFrom(src => src.PatientID ?? 0))
                .ForMember(dest => dest.DoctorId, opt => opt.MapFrom(src => src.DoctorID ?? 0))
                .ForMember(dest => dest.AppointmentDate, opt => opt.MapFrom(src => src.Date ?? DateTime.MinValue))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => MapIntToStatus(src.Appointment_Status)))
                .ForMember(dest => dest.IsFeedbackGiven, opt => opt.MapFrom(src => src.FeedbackStatus == 1))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => src.Date ?? DateTime.MinValue))
                .ForMember(dest => dest.Patient, opt => opt.Ignore())
                .ForMember(dest => dest.Doctor, opt => opt.Ignore())
                .ForMember(dest => dest.TreatmentHistory, opt => opt.Ignore())
                .ForMember(dest => dest.Bill, opt => opt.Ignore());

            // ============================================================
            // OTHERSTAFF MAPPINGS
            // ============================================================
            // Domain OtherStaff -> DbModel OtherStaff
            CreateMap<OtherStaff, DbModels.OtherStaff>()
                .ForMember(dest => dest.StaffID, opt => opt.MapFrom(src => src.StaffId))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => src.Gender.ToString()))
                .ForMember(dest => dest.BirthDate, opt => opt.MapFrom(src => DateOnly.FromDateTime(src.BirthDate)))
                .ForMember(dest => dest.Salary, opt => opt.MapFrom(src => (double)src.Salary))
                .ForMember(dest => dest.Highest_Qualification, opt => opt.MapFrom(src => src.Qualification))
                .ForMember(dest => dest.Designation, opt => opt.MapFrom(src => src.Designation));

            // DbModel OtherStaff -> Domain OtherStaff
            CreateMap<DbModels.OtherStaff, OtherStaff>()
                .ForMember(dest => dest.StaffId, opt => opt.MapFrom(src => src.StaffID))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.Phone ?? string.Empty))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.Address ?? string.Empty))
                .ForMember(dest => dest.Gender, opt => opt.MapFrom(src => 
                    !string.IsNullOrEmpty(src.Gender) ? src.Gender[0] : 'U'))
                .ForMember(dest => dest.BirthDate, opt => opt.MapFrom(src => 
                    src.BirthDate.HasValue ? src.BirthDate.Value.ToDateTime(TimeOnly.MinValue) : DateTime.MinValue))
                .ForMember(dest => dest.Salary, opt => opt.MapFrom(src => (decimal)(src.Salary ?? 0)))
                .ForMember(dest => dest.Qualification, opt => opt.MapFrom(src => src.Highest_Qualification ?? string.Empty))
                .ForMember(dest => dest.Designation, opt => opt.MapFrom(src => src.Designation));

            // ============================================================
            // LOGIN TABLE MAPPINGS (for authentication scenarios)
            // Maps to/from Domain's identity concepts
            // ============================================================
            // Note: LoginTable is used for authentication, mapped when needed
        }

        /// <summary>
        /// Maps Domain Appointment status string to database integer value
        /// </summary>
        private static int? MapStatusToInt(string status)
        {
            return status?.ToLower() switch
            {
                "pending" => 0,
                "approved" => 1,
                "completed" => 2,
                "canceled" or "cancelled" => 3,
                _ => 0
            };
        }

        /// <summary>
        /// Maps database integer status to Domain Appointment status string
        /// </summary>
        private static string MapIntToStatus(int? status)
        {
            return status switch
            {
                0 => "Pending",
                1 => "Approved",
                2 => "Completed",
                3 => "Canceled",
                _ => "Pending"
            };
        }
    }
}

