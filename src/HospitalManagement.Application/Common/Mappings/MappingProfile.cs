using AutoMapper;
using HospitalManagement.Application.DTOs;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Identity;
using System;

namespace HospitalManagement.Application.Common.Mappings
{
    /// <summary>
    /// AutoMapper profile for mapping between entities and DTOs
    /// </summary>
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Patient mappings
            CreateMap<Patient, PatientDto>()
                .ForMember(dest => dest.Age, opt => opt.MapFrom(src => CalculateAge(src.BirthDate)));
            CreateMap<CreatePatientDto, Patient>();
            CreateMap<UpdatePatientDto, Patient>();

            // Doctor mappings
            CreateMap<Doctor, DoctorDto>()
                .ForMember(dest => dest.DepartmentName, opt => opt.MapFrom(src => src.Department.DeptName))
                .ForMember(dest => dest.Age, opt => opt.MapFrom(src => CalculateAge(src.BirthDate)));
            CreateMap<CreateDoctorDto, Doctor>();
            CreateMap<UpdateDoctorDto, Doctor>();
            CreateMap<Doctor, DoctorProfileDto>()
                .ForMember(dest => dest.DepartmentName, opt => opt.MapFrom(src => src.Department.DeptName))
                .ForMember(dest => dest.Age, opt => opt.MapFrom(src => CalculateAge(src.BirthDate)));

            // Department mappings
            CreateMap<Department, DepartmentDto>()
                .ForMember(dest => dest.DoctorCount, opt => opt.MapFrom(src => src.Doctors.Count));
            CreateMap<CreateDepartmentDto, Department>();
            CreateMap<UpdateDepartmentDto, Department>();

            // Appointment mappings
            CreateMap<Appointment, AppointmentDto>()
                .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient.Name))
                .ForMember(dest => dest.DoctorName, opt => opt.MapFrom(src => src.Doctor.Name));
            CreateMap<CreateAppointmentDto, Appointment>()
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => "Pending"))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.Now));
            CreateMap<UpdateAppointmentDto, Appointment>();

            // TreatmentHistory mappings
            CreateMap<TreatmentHistory, TreatmentHistoryDto>()
                .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient.Name))
                .ForMember(dest => dest.DoctorName, opt => opt.MapFrom(src => src.Doctor.Name));
            CreateMap<CreateTreatmentHistoryDto, TreatmentHistory>()
                .ForMember(dest => dest.TreatmentDate, opt => opt.MapFrom(src => DateTime.Now));
            CreateMap<UpdateTreatmentHistoryDto, TreatmentHistory>();

            // Bill mappings
            CreateMap<Bill, BillDto>()
                .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient.Name))
                .ForMember(dest => dest.DoctorName, opt => opt.MapFrom(src => src.Doctor.Name));
            CreateMap<CreateBillDto, Bill>()
                .ForMember(dest => dest.BillDate, opt => opt.MapFrom(src => DateTime.Now));
            CreateMap<UpdateBillPaymentDto, Bill>();

            // OtherStaff mappings
            CreateMap<OtherStaff, OtherStaffDto>();
            CreateMap<CreateOtherStaffDto, OtherStaff>();
            CreateMap<UpdateOtherStaffDto, OtherStaff>();

            // Complex mapping for appointment with treatment history
            CreateMap<Appointment, AppointmentWithTreatmentDto>()
                .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient.Name))
                .ForMember(dest => dest.DoctorName, opt => opt.MapFrom(src => src.Doctor.Name))
                .ForMember(dest => dest.TreatmentHistoryId, opt => opt.MapFrom(src => src.TreatmentHistory != null ? src.TreatmentHistory.TreatmentHistoryId : (int?)null))
                .ForMember(dest => dest.Disease, opt => opt.MapFrom(src => src.TreatmentHistory != null ? src.TreatmentHistory.Disease : string.Empty))
                .ForMember(dest => dest.Progress, opt => opt.MapFrom(src => src.TreatmentHistory != null ? src.TreatmentHistory.Progress : string.Empty))
                .ForMember(dest => dest.Prescription, opt => opt.MapFrom(src => src.TreatmentHistory != null ? src.TreatmentHistory.Prescription : string.Empty));

            // Complex mapping for appointment with bill
            CreateMap<Appointment, AppointmentWithBillDto>()
                .ForMember(dest => dest.PatientName, opt => opt.MapFrom(src => src.Patient.Name))
                .ForMember(dest => dest.DoctorName, opt => opt.MapFrom(src => src.Doctor.Name))
                .ForMember(dest => dest.BillId, opt => opt.MapFrom(src => src.Bill != null ? src.Bill.BillId : (int?)null))
                .ForMember(dest => dest.Amount, opt => opt.MapFrom(src => src.Bill != null ? src.Bill.Amount : 0))
                .ForMember(dest => dest.IsPaid, opt => opt.MapFrom(src => src.Bill != null ? src.Bill.IsPaid : false))
                .ForMember(dest => dest.BillDate, opt => opt.MapFrom(src => src.Bill != null ? src.Bill.BillDate : (DateTime?)null));
        }

        private static int CalculateAge(DateTime birthDate)
        {
            var today = DateTime.Today;
            var age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age)) age--;
            return age;
        }
    }
}