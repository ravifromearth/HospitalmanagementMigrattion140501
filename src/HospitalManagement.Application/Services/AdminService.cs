using AutoMapper;
using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HospitalManagement.Application.Services
{
    /// <summary>
    /// Implementation of the Admin service
    /// </summary>
    public class AdminService : IAdminService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public AdminService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <inheritdoc/>
        public async Task<DashboardStatsDto> GetDashboardStatsAsync()
        {
            // Get all data needed for the dashboard
            var patientCount = await _unitOfWork.Patients.GetAll().CountAsync();
            var doctorCount = await _unitOfWork.Doctors.GetAll().Where(d => d.Status).CountAsync();
            var appointmentCount = await _unitOfWork.Appointments.GetAll().CountAsync();
            var pendingAppointments = await _unitOfWork.Appointments
                .Find(a => a.Status == "Pending" || a.Status == "Confirmed")
                .CountAsync();
            var completedAppointments = await _unitOfWork.Appointments
                .Find(a => a.Status == "Completed")
                .CountAsync();

            // Calculate total income from paid bills
            var totalIncome = await _unitOfWork.Bills
                .Find(b => b.IsPaid)
                .SumAsync(b => b.Amount);

            // Get department statistics
            var departments = await _unitOfWork.Departments
                .GetAll()
                .Include(d => d.Doctors)
                .ToListAsync();

            var departmentStats = new List<DepartmentStatsDto>();

            foreach (var department in departments)
            {
                var deptAppointmentCount = await _unitOfWork.Appointments
                    .Find(a => a.Doctor.DepartmentId == department.DepartmentId)
                    .CountAsync();

                departmentStats.Add(new DepartmentStatsDto
                {
                    DepartmentName = department.DeptName,
                    DoctorCount = department.Doctors.Count,
                    AppointmentCount = deptAppointmentCount
                });
            }

            return new DashboardStatsDto
            {
                TotalPatients = patientCount,
                TotalDoctors = doctorCount,
                TotalAppointments = appointmentCount,
                TotalIncome = totalIncome,
                PendingAppointments = pendingAppointments,
                CompletedAppointments = completedAppointments,
                DepartmentStats = departmentStats
            };
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<DepartmentDto>> GetAllDepartmentsAsync()
        {
            var departments = await _unitOfWork.Departments
                .GetAll()
                .Include(d => d.Doctors)
                .ToListAsync();

            return _mapper.Map<IEnumerable<DepartmentDto>>(departments);
        }

        /// <inheritdoc/>
        public async Task<DepartmentDto> GetDepartmentByIdAsync(int id)
        {
            var department = await _unitOfWork.Departments
                .GetAll()
                .Include(d => d.Doctors)
                .FirstOrDefaultAsync(d => d.DepartmentId == id);

            return _mapper.Map<DepartmentDto>(department);
        }

        /// <inheritdoc/>
        public async Task<int> CreateDepartmentAsync(CreateDepartmentDto departmentDto)
        {
            if (departmentDto == null)
                throw new ArgumentNullException(nameof(departmentDto));

            // Check if department with same name already exists
            var existingDepartment = await _unitOfWork.Departments
                .FirstOrDefaultAsync(d => d.DeptName.ToLower() == departmentDto.DeptName.ToLower());

            if (existingDepartment != null)
                throw new InvalidOperationException($"Department with name '{departmentDto.DeptName}' already exists");

            var department = _mapper.Map<Department>(departmentDto);
            await _unitOfWork.Departments.AddAsync(department);
            await _unitOfWork.SaveChangesAsync();

            return department.DepartmentId;
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateDepartmentAsync(UpdateDepartmentDto departmentDto)
        {
            if (departmentDto == null)
                throw new ArgumentNullException(nameof(departmentDto));

            var department = await _unitOfWork.Departments.GetByIdAsync(departmentDto.DepartmentId);
            if (department == null)
                return false;

            // Check if another department with the same name exists
            var existingDepartment = await _unitOfWork.Departments
                .FirstOrDefaultAsync(d =>
                    d.DeptName.ToLower() == departmentDto.DeptName.ToLower() &&
                    d.DepartmentId != departmentDto.DepartmentId);

            if (existingDepartment != null)
                throw new InvalidOperationException($"Department with name '{departmentDto.DeptName}' already exists");

            department.DeptName = departmentDto.DeptName;
            department.Description = departmentDto.Description;

            _unitOfWork.Departments.Update(department);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteDepartmentAsync(int id)
        {
            var department = await _unitOfWork.Departments.GetByIdAsync(id);
            if (department == null)
                return false;

            // Check if department has doctors assigned to it
            var hasDoctors = await _unitOfWork.Doctors
                .Find(d => d.DepartmentId == id && d.Status)
                .AnyAsync();

            if (hasDoctors)
                throw new InvalidOperationException("Cannot delete department with active doctors assigned to it");

            _unitOfWork.Departments.Delete(department);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<OtherStaffDto>> GetAllStaffAsync(string searchQuery = "")
        {
            IQueryable<OtherStaff> staffQuery = _unitOfWork.OtherStaffs.GetAll();

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                searchQuery = searchQuery.Trim().ToLower();
                staffQuery = staffQuery.Where(s =>
                    s.Name.ToLower().Contains(searchQuery) ||
                    s.Designation.ToLower().Contains(searchQuery) ||
                    s.Phone.Contains(searchQuery)
                );
            }

            var staff = await staffQuery.ToListAsync();
            return _mapper.Map<IEnumerable<OtherStaffDto>>(staff);
        }

        /// <inheritdoc/>
        public async Task<OtherStaffDto> GetStaffByIdAsync(int id)
        {
            var staff = await _unitOfWork.OtherStaffs.GetByIdAsync(id);
            return _mapper.Map<OtherStaffDto>(staff);
        }

        /// <inheritdoc/>
        public async Task<int> CreateStaffAsync(CreateOtherStaffDto staffDto)
        {
            if (staffDto == null)
                throw new ArgumentNullException(nameof(staffDto));

            // Validate gender
            if (staffDto.Gender != "M" && staffDto.Gender != "F")
                throw new InvalidOperationException("Gender must be 'M' or 'F'");

            var staff = _mapper.Map<OtherStaff>(staffDto);
            await _unitOfWork.OtherStaffs.AddAsync(staff);
            await _unitOfWork.SaveChangesAsync();

            return staff.StaffId;
        }

        /// <inheritdoc/>
        public async Task<bool> UpdateStaffAsync(UpdateOtherStaffDto staffDto)
        {
            if (staffDto == null)
                throw new ArgumentNullException(nameof(staffDto));

            var staff = await _unitOfWork.OtherStaffs.GetByIdAsync(staffDto.StaffId);
            if (staff == null)
                return false;

            staff.Name = staffDto.Name;
            staff.Phone = staffDto.Phone;
            staff.Address = staffDto.Address;
            staff.Salary = staffDto.Salary;
            staff.Qualification = staffDto.Qualification;
            staff.Designation = staffDto.Designation;

            _unitOfWork.OtherStaffs.Update(staff);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteStaffAsync(int id)
        {
            var staff = await _unitOfWork.OtherStaffs.GetByIdAsync(id);
            if (staff == null)
                return false;

            _unitOfWork.OtherStaffs.Delete(staff);
            return await _unitOfWork.SaveChangesAsync() > 0;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<AppointmentDto>> GetAllAppointmentsAsync(string status = "")
        {
            IQueryable<Appointment> appointmentsQuery = _unitOfWork.Appointments
                .GetAll()
                .Include(a => a.Patient)
                .Include(a => a.Doctor);

            if (!string.IsNullOrWhiteSpace(status))
            {
                appointmentsQuery = appointmentsQuery.Where(a => a.Status == status);
            }

            var appointments = await appointmentsQuery
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<BillDto>> GetAllBillsAsync(bool? isPaid = null)
        {
            IQueryable<Bill> billsQuery = _unitOfWork.Bills
                .GetAll()
                .Include(b => b.Patient)
                .Include(b => b.Doctor);

            if (isPaid.HasValue)
            {
                billsQuery = billsQuery.Where(b => b.IsPaid == isPaid.Value);
            }

            var bills = await billsQuery
                .OrderByDescending(b => b.BillDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<BillDto>>(bills);
        }
    }
}