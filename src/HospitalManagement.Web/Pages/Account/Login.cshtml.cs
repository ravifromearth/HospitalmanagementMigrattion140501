using HospitalManagement.Application.DTOs;
using HospitalManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HospitalManagement.Web.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly IAuthService _authService;

        public LoginModel(IAuthService authService)
        {
            _authService = authService;
        }

        [BindProperty]
        public InputModel Input { get; set; } = null!;

        public string? ReturnUrl { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            // Clear the existing external cookie if user is already authenticated
            if (User.Identity?.IsAuthenticated == true)
            {
                await HttpContext.SignOutAsync("Cookie");
            }

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            if (ModelState.IsValid)
            {
                try
                {
                    // Use the AuthService to authenticate
                    var loginDto = new LoginDto
                    {
                        Email = Input.Email,
                        Password = Input.Password
                    };

                    var result = await _authService.LoginAsync(loginDto);

                    if (result != null)
                    {
                        // Parse the JWT token to get claims
                        var tokenHandler = new JwtSecurityTokenHandler();
                        var token = tokenHandler.ReadJwtToken(result.Token);

                        // Create claims identity
                        var claims = token.Claims.ToList();
                        var identity = new ClaimsIdentity(claims, "Cookie");
                        var principal = new ClaimsPrincipal(identity);

                        // Sign in
                        await HttpContext.SignInAsync("Cookie", principal,
                            new AuthenticationProperties
                            {
                                IsPersistent = Input.RememberMe,
                                ExpiresUtc = System.DateTimeOffset.UtcNow.AddMinutes(30)
                            });

                        // Store tokens in session (optional - may not be configured)
                        try
                        {
                            HttpContext.Session.SetString("AccessToken", result.Token);
                            HttpContext.Session.SetString("RefreshToken", result.RefreshToken);
                        }
                        catch
                        {
                            // Session not configured - ignore
                        }

                        // Redirect based on user role
                        var roleClaim = claims.FirstOrDefault(c => c.Type == ClaimTypes.Role || c.Type == "role");
                        var userRole = roleClaim?.Value?.ToLower();

                        // Role-based redirect
                        var redirectUrl = userRole switch
                        {
                            "admin" => "/Admin/Dashboard",
                            "doctor" => "/Doctor/Dashboard",
                            "patient" => "/Patient/Dashboard",
                            _ => returnUrl
                        };

                        return LocalRedirect(redirectUrl);
                    }

                    ModelState.AddModelError(string.Empty, "Invalid email or password.");
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, $"Login failed: {ex.Message}");
                }
                
                return Page();
            }

            // If we got this far, something failed, redisplay form
            return Page();
        }
    }
}