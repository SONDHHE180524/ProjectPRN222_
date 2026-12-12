using System.Security.Claims;
using CloneEbay.Admin.BusinessObjects.DTOs;
using Microsoft.AspNetCore.Authentication;

namespace CloneEbay.Admin.Web.Security;

public static class AuthCookieHelper
{
    public static async Task SignInFullAdminAsync(
        HttpContext httpContext, AdminLoginResultDto admin, bool twoFactorVerified)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.UserId.ToString()),
            new(ClaimTypes.Name, admin.Username),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Role, admin.AdminType),
            new("2fa_verified", twoFactorVerified ? "true" : "false"),
            new("allowed_ips", admin.AllowedIps ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, AuthSchemes.AdminCookie);
        await httpContext.SignInAsync(
            AuthSchemes.AdminCookie,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false });
    }

    public static async Task SignInPending2FaAsync(HttpContext httpContext, AdminLoginResultDto admin)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.UserId.ToString()),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Name, admin.Username)
        };
        var identity = new ClaimsIdentity(claims, AuthSchemes.TwoFactorPending);
        await httpContext.SignInAsync(AuthSchemes.TwoFactorPending, new ClaimsPrincipal(identity));
    }
}
