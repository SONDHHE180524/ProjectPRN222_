using System.Security.Claims;
using CloneEbay.Admin.Services.Interfaces;

namespace CloneEbay.Admin.Web.Middleware;

public class InternalIpOr2FaMiddleware
{
    private readonly RequestDelegate _next;

    public InternalIpOr2FaMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAuthAdminService authService)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/Account", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/health", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Error", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var ip = context.Connection.RemoteIpAddress?.ToString();
            var allowedIps = context.User.FindFirstValue("allowed_ips");
            var isTwoFactorVerified = context.User.FindFirstValue("2fa_verified") == "true";

            if (!authService.IsInternalIp(ip, allowedIps) && !isTwoFactorVerified)
            {
                context.Response.Redirect("/Account/AccessDenied?reason=external_ip");
                return;
            }
        }

        await _next(context);
    }
}
