using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HospitalManagement.Web.Pages.Account
{
    public class LogoutModel : PageModel
    {
        public async Task<IActionResult> OnPostAsync()
        {
            // Sign out from cookie authentication
            await HttpContext.SignOutAsync("Cookie");
            
            // Clear session data
            HttpContext.Session.Clear();
            
            // Redirect to home page
            return RedirectToPage("/Index");
        }

        public async Task<IActionResult> OnGetAsync()
        {
            // Also allow GET request for logout (redirect to home if just visiting the page)
            await HttpContext.SignOutAsync("Cookie");
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }
    }
}

