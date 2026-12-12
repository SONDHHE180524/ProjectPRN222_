using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CloneEbay.Admin.Web.Pages.Account;

[AllowAnonymous]
public class LogoutModel : PageModel
{
    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(AuthSchemes.AdminCookie);
        await HttpContext.SignOutAsync(AuthSchemes.TwoFactorPending);
        return RedirectToPage("/Account/Login");
    }
}
