using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Data.Common;

namespace HospitalManagement.Web.Pages.Patient
{
    [Authorize(Roles = "Patient")]
    public class TakeAppointmentModel : PageModel
    {
        private readonly HospitalDbContext _context;
        private readonly ILogger<TakeAppointmentModel> _logger;

        public TakeAppointmentModel(HospitalDbContext context, ILogger<TakeAppointmentModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        [BindProperty(SupportsGet = true)]
        public int? SelectedDepartment { get; set; }

        [BindProperty]
        public AppointmentInput Input { get; set; } = new();

        public List<DepartmentViewModel> Departments { get; set; } = new();
        public List<DoctorViewModel> Doctors { get; set; } = new();

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class DepartmentViewModel
        {
            public int DeptNo { get; set; }
            public string DeptName { get; set; } = string.Empty;
            public string? Description { get; set; }
            public int DoctorCount { get; set; }
        }

        public class DoctorViewModel
        {
            public int DoctorID { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? Specialization { get; set; }
            public string Qualification { get; set; } = string.Empty;
            public int? WorkExperience { get; set; }
            public double ChargesPerVisit { get; set; }
            public double? ReputeIndex { get; set; }
            public int PatientsTreated { get; set; }
        }

        public class AppointmentInput
        {
            [Required]
            [Display(Name = "Doctor")]
            public int DoctorID { get; set; }

            [Required]
            [Display(Name = "Appointment Date & Time")]
            public DateTime AppointmentDateTime { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(9);
        }

        public async Task OnGetAsync()
        {
            await LoadDepartmentsAsync();

            if (SelectedDepartment.HasValue)
            {
                await LoadDoctorsAsync(SelectedDepartment.Value);
            }
        }

        public async Task<IActionResult> OnPostSelectDepartmentAsync(int deptNo)
        {
            return RedirectToPage(new { SelectedDepartment = deptNo });
        }

        public async Task<IActionResult> OnPostBookAppointmentAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadDepartmentsAsync();
                if (SelectedDepartment.HasValue)
                {
                    await LoadDoctorsAsync(SelectedDepartment.Value);
                }
                return Page();
            }

            try
            {
                // Get current patient ID from LoginId claim
                var loginIdClaim = User.FindFirst("LoginId") 
                                ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
                if (loginIdClaim == null || !int.TryParse(loginIdClaim.Value, out int patientId))
                {
                    ErrorMessage = "Unable to identify patient. Please log in again.";
                    return RedirectToPage("/Account/Login");
                }

                // Check if patient already has a pending appointment with this doctor
                var existingAppointment = await _context.Appointments
                    .FirstOrDefaultAsync(a => a.PatientID == patientId 
                                           && a.DoctorID == Input.DoctorID 
                                           && a.Appointment_Status == 0);

                if (existingAppointment != null)
                {
                    ErrorMessage = "You already have a pending appointment with this doctor.";
                    await LoadDepartmentsAsync();
                    if (SelectedDepartment.HasValue)
                    {
                        await LoadDoctorsAsync(SelectedDepartment.Value);
                    }
                    return Page();
                }

                // Validate appointment date (must be in the future)
                if (Input.AppointmentDateTime <= DateTime.Now)
                {
                    ErrorMessage = "Appointment date must be in the future.";
                    await LoadDepartmentsAsync();
                    if (SelectedDepartment.HasValue)
                    {
                        await LoadDoctorsAsync(SelectedDepartment.Value);
                    }
                    return Page();
                }

                // Get doctor name before inserting
                var doctor = await _context.Doctors.FindAsync(Input.DoctorID);
                if (doctor == null)
                {
                    ErrorMessage = "Selected doctor not found.";
                    await LoadDepartmentsAsync();
                    return Page();
                }

                // Use EF Core transaction with direct ADO.NET to catch trigger errors
                // The Appointment table has a trigger "OneAppointment" that may prevent inserts
                var billStatus = "Unpaid";
                
                int? newAppointID = null;
                var connection = _context.Database.GetDbConnection();
                
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    await connection.OpenAsync();
                }
                
                await using var transaction = await connection.BeginTransactionAsync();
                
                try
                {
                    // Step 1: Insert the appointment
                    using var insertCommand = connection.CreateCommand();
                    insertCommand.Transaction = transaction;
                    insertCommand.CommandText = @"
                        INSERT INTO Appointment (DoctorID, PatientID, Date, Appointment_Status, Bill_Status, DoctorNotification, PatientNotification, FeedbackStatus)
                        VALUES (@DoctorID, @PatientID, @Date, @Status, @BillStatus, @DoctorNotification, @PatientNotification, @FeedbackStatus)";
                    
                    // Add parameters
                    var doctorIdParam = insertCommand.CreateParameter();
                    doctorIdParam.ParameterName = "@DoctorID";
                    doctorIdParam.Value = Input.DoctorID;
                    insertCommand.Parameters.Add(doctorIdParam);
                    
                    var patientIdParam = insertCommand.CreateParameter();
                    patientIdParam.ParameterName = "@PatientID";
                    patientIdParam.Value = patientId;
                    insertCommand.Parameters.Add(patientIdParam);
                    
                    var dateParam = insertCommand.CreateParameter();
                    dateParam.ParameterName = "@Date";
                    dateParam.Value = Input.AppointmentDateTime;
                    insertCommand.Parameters.Add(dateParam);
                    
                    var statusParam = insertCommand.CreateParameter();
                    statusParam.ParameterName = "@Status";
                    statusParam.Value = 0; // Pending
                    insertCommand.Parameters.Add(statusParam);
                    
                    var billStatusParam = insertCommand.CreateParameter();
                    billStatusParam.ParameterName = "@BillStatus";
                    billStatusParam.Value = billStatus;
                    insertCommand.Parameters.Add(billStatusParam);
                    
                    var doctorNotifParam = insertCommand.CreateParameter();
                    doctorNotifParam.ParameterName = "@DoctorNotification";
                    doctorNotifParam.Value = 1;
                    insertCommand.Parameters.Add(doctorNotifParam);
                    
                    var patientNotifParam = insertCommand.CreateParameter();
                    patientNotifParam.ParameterName = "@PatientNotification";
                    patientNotifParam.Value = 0;
                    insertCommand.Parameters.Add(patientNotifParam);
                    
                    var feedbackParam = insertCommand.CreateParameter();
                    feedbackParam.ParameterName = "@FeedbackStatus";
                    feedbackParam.Value = 0;
                    insertCommand.Parameters.Add(feedbackParam);
                    
                    // Execute insert
                    var rowsAffected = await insertCommand.ExecuteNonQueryAsync();
                    _logger.LogInformation("INSERT executed. Rows affected: {RowsAffected}", rowsAffected);
                    
                    if (rowsAffected == 0)
                    {
                        await transaction.RollbackAsync();
                        _logger.LogWarning("INSERT affected 0 rows. Trigger may have prevented the insert.");
                        throw new InvalidOperationException("Appointment insert was prevented. You may already have a pending appointment with this doctor, or the appointment time conflicts with an existing appointment.");
                    }
                    
                    // Step 2: Query for the appointment we just created (within transaction)
                    using var selectCommand = connection.CreateCommand();
                    selectCommand.Transaction = transaction;
                    selectCommand.CommandText = @"
                        SELECT TOP 1 AppointID FROM Appointment 
                        WHERE DoctorID = @SelectDoctorID 
                        AND PatientID = @SelectPatientID 
                        AND Appointment_Status = @SelectStatus
                        AND ABS(DATEDIFF(SECOND, Date, @SelectDate)) < 10
                        ORDER BY AppointID DESC";
                    
                    var selectDoctorIdParam = selectCommand.CreateParameter();
                    selectDoctorIdParam.ParameterName = "@SelectDoctorID";
                    selectDoctorIdParam.Value = Input.DoctorID;
                    selectCommand.Parameters.Add(selectDoctorIdParam);
                    
                    var selectPatientIdParam = selectCommand.CreateParameter();
                    selectPatientIdParam.ParameterName = "@SelectPatientID";
                    selectPatientIdParam.Value = patientId;
                    selectCommand.Parameters.Add(selectPatientIdParam);
                    
                    var selectStatusParam = selectCommand.CreateParameter();
                    selectStatusParam.ParameterName = "@SelectStatus";
                    selectStatusParam.Value = 0;
                    selectCommand.Parameters.Add(selectStatusParam);
                    
                    var selectDateParam = selectCommand.CreateParameter();
                    selectDateParam.ParameterName = "@SelectDate";
                    selectDateParam.Value = Input.AppointmentDateTime;
                    selectCommand.Parameters.Add(selectDateParam);
                    
                    var selectResult = await selectCommand.ExecuteScalarAsync();
                    _logger.LogInformation("SELECT query returned: {Result}", selectResult);
                    
                    if (selectResult != null && selectResult != DBNull.Value)
                    {
                        newAppointID = Convert.ToInt32(selectResult);
                        await transaction.CommitAsync();
                        _logger.LogInformation("Successfully found AppointID: {AppointID}", newAppointID.Value);
                    }
                    else
                    {
                        await transaction.RollbackAsync();
                        _logger.LogWarning("Could not find appointment after insert. Transaction rolled back.");
                        throw new InvalidOperationException("Appointment was inserted but could not be found. The database trigger may have rolled back the transaction.");
                    }
                }
                catch (System.Data.Common.DbException dbEx)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(dbEx, "Database error inserting appointment. Error Number: {Number}, Message: {Message}, State: {State}", 
                        dbEx.GetType().GetProperty("Number")?.GetValue(dbEx), dbEx.Message, dbEx.GetType().GetProperty("State")?.GetValue(dbEx));
                    
                    // Check for specific SQL Server error codes
                    var errorMessage = dbEx.Message;
                    if (errorMessage.Contains("OneAppointment") || errorMessage.Contains("trigger"))
                    {
                        throw new InvalidOperationException("Appointment could not be created. The database trigger prevented the insert. You may already have a pending appointment with this doctor.");
                    }
                    throw new InvalidOperationException($"Database error: {errorMessage}", dbEx);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Unexpected error inserting appointment");
                    throw;
                }
                
                if (!newAppointID.HasValue)
                {
                    _logger.LogError("Appointment insert failed - no AppointID returned. DoctorID: {DoctorID}, PatientID: {PatientID}, Date: {Date}", 
                        Input.DoctorID, patientId, Input.AppointmentDateTime);
                    throw new InvalidOperationException("Failed to create appointment. Please check if you already have a pending appointment with this doctor.");
                }
                
                _logger.LogInformation("Appointment created successfully. AppointID: {AppointID}, DoctorID: {DoctorID}, PatientID: {PatientID}, Date: {Date}", 
                    newAppointID.Value, Input.DoctorID, patientId, Input.AppointmentDateTime);

                SuccessMessage = $"Appointment request sent to Dr. {doctor.Name} for {Input.AppointmentDateTime:MMM dd, yyyy h:mm tt}. Waiting for approval.";

                return RedirectToPage("/Patient/Appointments");
            }
            catch (Exception ex)
            {
                // Log full exception details for debugging
                _logger.LogError(ex, "Error booking appointment. DoctorID: {DoctorId}, Date: {Date}, Error: {Error}", 
                    Input.DoctorID, Input.AppointmentDateTime, ex.ToString());
                
                ErrorMessage = $"Error booking appointment: {ex.Message}";
                if (ex.InnerException != null)
                {
                    ErrorMessage += $" ({ex.InnerException.Message})";
                }
                
                await LoadDepartmentsAsync();
                if (SelectedDepartment.HasValue)
                {
                    await LoadDoctorsAsync(SelectedDepartment.Value);
                }
                return Page();
            }
        }

        private async Task LoadDepartmentsAsync()
        {
            Departments = await _context.Departments
                .Select(d => new DepartmentViewModel
                {
                    DeptNo = d.DeptNo,
                    DeptName = d.DeptName,
                    Description = d.Description,
                    DoctorCount = d.Doctors.Count(doc => doc.status == 1)
                })
                .ToListAsync();
        }

        private async Task LoadDoctorsAsync(int deptNo)
        {
            Doctors = await _context.Doctors
                .Where(d => d.DeptNo == deptNo && d.status == 1)
                .Select(d => new DoctorViewModel
                {
                    DoctorID = d.DoctorID,
                    Name = d.Name,
                    Specialization = d.Specialization,
                    Qualification = d.Qualification,
                    WorkExperience = d.Work_Experience,
                    ChargesPerVisit = d.Charges_Per_Visit,
                    ReputeIndex = d.ReputeIndex,
                    PatientsTreated = d.Patients_Treated
                })
                .ToListAsync();
        }
    }
}

