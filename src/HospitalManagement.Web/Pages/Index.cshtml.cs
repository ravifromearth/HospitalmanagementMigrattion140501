using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HospitalManagement.Web.Pages
{
    public class IndexModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Redirect based on authentication status and role
            if (!User.Identity?.IsAuthenticated == true)
            {
                // Not logged in - redirect to Login page
                return RedirectToPage("/Account/Login");
            }

            // Logged in - redirect to appropriate dashboard
            if (User.IsInRole("Admin"))
            {
                return RedirectToPage("/Admin/Dashboard");
            }
            else if (User.IsInRole("Doctor"))
            {
                return RedirectToPage("/Doctor/Dashboard");
            }
            else if (User.IsInRole("Patient"))
            {
                return RedirectToPage("/Patient/Dashboard");
            }

            // Default fallback
            return Page();
        }
    }
}
