using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace CloneEbay.Admin.Web.Pages.Account;

[EnableRateLimiting("LoginLimiter")]
public class LoginModel : PageModel
{
    private readonly IAuthAdminService _authService;

    public LoginModel(IAuthAdminService authService)
    {
        _authService = authService;
    }

    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _authService.ValidateLoginAsync(Email, Password, ip);

        if (!result.Success || result.Data == null)
        {
            ErrorMessage = result.Message;
            return Page();
        }

        if (result.Data.RequiresTwoFactor)
        {
            await AuthCookieHelper.SignInPending2FaAsync(HttpContext, result.Data);
            return RedirectToPage("/Account/Verify2Fa");
        }

        await AuthCookieHelper.SignInFullAdminAsync(HttpContext, result.Data, twoFactorVerified: false);
        return RedirectToPage("/Index");
    }
}
