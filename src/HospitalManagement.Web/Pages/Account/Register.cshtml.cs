using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly IAuthService _authService;

        public RegisterModel(IAuthService authService)
        {
            _authService = authService;
        }

        [BindProperty]
        public InputModel Input { get; set; } = null!;

        public string? ReturnUrl { get; set; }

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
                    return RedirectToPage("./Login", new { returnUrl });
                }

                ModelState.AddModelError(string.Empty, "Registration failed. Please try again later.");
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }
    }
}