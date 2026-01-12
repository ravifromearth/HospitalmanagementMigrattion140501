using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Services.S3;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly IAuthService _authService;
        private readonly IProfileImageService _profileImageService;
        private readonly HospitalDbContext _context;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(
            IAuthService authService,
            IProfileImageService profileImageService,
            HospitalDbContext context,
            ILogger<RegisterModel> logger)
        {
            _authService = authService;
            _profileImageService = profileImageService;
            _context = context;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = null!;

        [BindProperty]
        public IFormFile? ProfileImage { get; set; }

        public string? ReturnUrl { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 2)]
            [Display(Name = "Full Name")]
            public string Name { get; set; } = string.Empty;

            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Required]
            [Phone]
            [Display(Name = "Phone Number")]
            public string Phone { get; set; } = string.Empty;

            [Required]
            [StringLength(1, ErrorMessage = "Please select a gender")]
            [Display(Name = "Gender")]
            public string Gender { get; set; } = string.Empty;

            [Required]
            [DataType(DataType.Date)]
            [Display(Name = "Date of Birth")]
            public DateTime BirthDate { get; set; }

            [Required]
            [StringLength(200)]
            [Display(Name = "Address")]
            public string Address { get; set; } = string.Empty;
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            if (ModelState.IsValid)
            {
                // Check if email already exists
                var emailExists = await _authService.EmailExistsAsync(Input.Email);
                if (emailExists)
                {
                    ModelState.AddModelError(string.Empty, "Email is already taken.");
                    return Page();
                }

                // Validate profile image if provided
                if (ProfileImage != null)
                {
                    // Check file size (max 5MB)
                    if (ProfileImage.Length > 5 * 1024 * 1024)
                    {
                        ModelState.AddModelError("ProfileImage", "Profile image must be less than 5MB.");
                        return Page();
                    }

                    // Check file type
                    var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
                    if (!allowedTypes.Contains(ProfileImage.ContentType.ToLower()))
                    {
                        ModelState.AddModelError("ProfileImage", "Please upload a valid image (JPEG, PNG, GIF, or WebP).");
                        return Page();
                    }
                }

                // Create registration DTO
                var registerDto = new RegisterDto
                {
                    Name = Input.Name,
                    Email = Input.Email,
                    Password = Input.Password,
                    ConfirmPassword = Input.ConfirmPassword,
                    Phone = Input.Phone,
                    Gender = Input.Gender,
                    BirthDate = Input.BirthDate.ToString("yyyy-MM-dd"),
                    Address = Input.Address
                };

                var result = await _authService.RegisterAsync(registerDto);
                if (result)
                {
                    _logger.LogInformation("User {Email} registered successfully", Input.Email);

                    // Upload profile image if provided
                    if (ProfileImage != null && ProfileImage.Length > 0)
                    {
                        try
                        {
                            // Get the newly created user's LoginID
                            var loginEntry = await _context.LoginTables
                                .FirstOrDefaultAsync(l => l.Email == Input.Email);

                            if (loginEntry != null)
                            {
                                using var stream = ProfileImage.OpenReadStream();
                                var uploadResult = await _profileImageService.UploadProfileImageAsync(
                                    stream,
                                    ProfileImage.FileName,
                                    ProfileImage.ContentType,
                                    loginEntry.LoginID,
                                    UserType.Patient);

                                if (uploadResult != null)
                                {
                                    _logger.LogInformation(
                                        "Profile image uploaded for user {Email}: converted to WebP, {Size} bytes",
                                        Input.Email, uploadResult.FileSizeBytes);
                                }
                                else
                                {
                                    _logger.LogWarning("Failed to upload profile image for {Email}", Input.Email);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error uploading profile image for {Email}", Input.Email);
                            // Don't fail registration if image upload fails
                        }
                    }

                    SuccessMessage = "Registration successful! Please login with your credentials.";
                    return RedirectToPage("./Login", new { returnUrl });
                }

                ModelState.AddModelError(string.Empty, "Registration failed. Please try again later.");
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }
    }
}
