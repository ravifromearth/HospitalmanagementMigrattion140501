using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class DashboardModel : PageModel
    {
        private readonly HospitalDbContext _context;

        public DashboardModel(HospitalDbContext context)
        {
            _context = context;
        }

        public int TotalDoctors { get; set; }
        public int TotalPatients { get; set; }
        public int TotalAppointments { get; set; }
        public int TotalStaff { get; set; }
        public int TotalDepartments { get; set; }
        public int PendingAppointments { get; set; }
        public int CompletedAppointments { get; set; }

        public async Task OnGetAsync()
        {
            TotalDoctors = await _context.Doctors.CountAsync();
            TotalPatients = await _context.Patients.CountAsync();
            TotalAppointments = await _context.Appointments.CountAsync();
            TotalStaff = await _context.OtherStaffs.CountAsync();
            TotalDepartments = await _context.Departments.CountAsync();
            PendingAppointments = await _context.Appointments.CountAsync(a => a.Appointment_Status == 0);
            CompletedAppointments = await _context.Appointments.CountAsync(a => a.Appointment_Status == 2);
        }
    }
}

