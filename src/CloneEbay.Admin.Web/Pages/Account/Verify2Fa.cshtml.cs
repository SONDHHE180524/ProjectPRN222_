using System.Security.Claims;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace CloneEbay.Admin.Web.Pages.Account;

[EnableRateLimiting("LoginLimiter")]
public class Verify2FaModel : PageModel
{
    private readonly IAuthAdminService _authService;
    private readonly ITotpService _totpService;
    private readonly IWebHostEnvironment _env;

    public Verify2FaModel(IAuthAdminService authService, ITotpService totpService, IWebHostEnvironment env)
    {
        _authService = authService;
        _totpService = totpService;
        _env = env;
    }

    [BindProperty]
    public string Code { get; set; } = string.Empty;

    public string PendingEmail { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public string? DevTotpCodeHint { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var auth = await HttpContext.AuthenticateAsync(AuthSchemes.TwoFactorPending);
        if (!auth.Succeeded || auth.Principal == null)
            return RedirectToPage("/Account/Login");

        PendingEmail = auth.Principal.FindFirstValue(ClaimTypes.Email) ?? "";
        await PopulateDevHintAsync(auth.Principal);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var auth = await HttpContext.AuthenticateAsync(AuthSchemes.TwoFactorPending);
        if (!auth.Succeeded || auth.Principal == null)
            return RedirectToPage("/Account/Login");

        PendingEmail = auth.Principal.FindFirstValue(ClaimTypes.Email) ?? "";
        var userIdStr = auth.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return RedirectToPage("/Account/Login");

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _authService.VerifyTwoFactorAsync(userId, Code, ip);
        if (!result.Success || result.Data == null)
        {
            ErrorMessage = result.Message;
            await PopulateDevHintAsync(auth.Principal);
            return Page();
        }

        await HttpContext.SignOutAsync(AuthSchemes.TwoFactorPending);
        await AuthCookieHelper.SignInFullAdminAsync(HttpContext, result.Data, twoFactorVerified: true);
        return RedirectToPage("/Index");
    }

    private async Task PopulateDevHintAsync(ClaimsPrincipal principal)
    {
        if (!_env.IsDevelopment()) return;
        if (int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
        {
            var setup = await _authService.GetTwoFactorSetupAsync(uid);
            if (setup != null)
                DevTotpCodeHint = _totpService.GenerateCurrentCode(setup.SecretKey);
        }
    }
}
