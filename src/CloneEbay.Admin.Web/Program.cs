using System.Threading.RateLimiting;
using CloneEbay.Admin.BusinessObjects.Enums;
using CloneEbay.Admin.DataAccess;
using CloneEbay.Admin.DataAccess.Context;
using CloneEbay.Admin.Services;
using CloneEbay.Admin.Web.Middleware;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// 1. Dang ky DataAccess & Services (4-Layer Architecture)
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddAdminServices();

// 2. Chia se DataProtection Key qua DB (san sang cho Nginx Load Balancing / K8s)
builder.Services.AddDataProtection()
    .SetApplicationName("CloneEbayAdminPortal")
    .PersistKeysToDbContext<CloneEbayDbContext>();

// 3. Xac thuc Cookie + Tam thoi cho 2FA
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = AuthSchemes.AdminCookie;
    options.DefaultChallengeScheme = AuthSchemes.AdminCookie;
})
.AddCookie(AuthSchemes.AdminCookie, options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
})
.AddCookie(AuthSchemes.TwoFactorPending, options =>
{
    options.LoginPath = "/Account/Login";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    options.Cookie.HttpOnly = true;
});

// 4. Phan quyen ro rang cho 3 loai Admin
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdmin", p =>
        p.RequireRole(AdminRoleNames.SuperAdmin, AdminRoleNames.Monitor, AdminRoleNames.Support));
    options.AddPolicy("RequireSuperAdmin", p =>
        p.RequireRole(AdminRoleNames.SuperAdmin));
    options.AddPolicy("RequireMonitorOrSuper", p =>
        p.RequireRole(AdminRoleNames.SuperAdmin, AdminRoleNames.Monitor));
    options.AddPolicy("RequireSupportOrSuper", p =>
        p.RequireRole(AdminRoleNames.SuperAdmin, AdminRoleNames.Support));
});

// 5. Rate Limiting chong brute-force login & spam request
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("LoginLimiter", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 10;
        opt.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("EmailLimiter", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 5;
        opt.QueueLimit = 0;
    });
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/", "RequireAdmin");
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/Account/Verify2Fa");
    options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Error");
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseExceptionHandler("/Error");
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseMiddleware<InternalIpOr2FaMiddleware>();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "CloneEbay.Admin", time = DateTime.UtcNow }))
   .AllowAnonymous();

app.MapRazorPages();

app.Run();
