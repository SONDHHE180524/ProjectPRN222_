using System.Security.Claims;
using CloneEbay.Admin.BusinessObjects.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CloneEbay.Admin.Web.Security;

public static class AuthSchemes
{
    public const string AdminCookie = "AdminCookie";
    public const string TwoFactorPending = "TwoFactorPending";
}

public abstract class BaseAdminPageModel : PageModel
{
    protected int CurrentAdminId
    {
        get
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(raw, out var id) ? id : 0;
        }
    }

    protected string CurrentAdminRole => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    protected string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    protected void SetFeedback(ServiceResult result)
    {
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;
    }

    protected IActionResult RedirectWithFeedback(ServiceResult result, string? pageName = null, object? routeValues = null)
    {
        SetFeedback(result);
        return pageName == null ? RedirectToPage(routeValues) : RedirectToPage(pageName, routeValues);
    }
}
