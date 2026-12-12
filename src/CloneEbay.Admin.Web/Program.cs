using CloneEbay.Admin.DataAccess;
using CloneEbay.Admin.DataAccess.Context;
using CloneEbay.Admin.Services;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// 1. Dang ky DataAccess & Services (4-Layer Architecture)
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddAdminServices();

// 2. Chia se DataProtection Key qua DB
builder.Services.AddDataProtection()
    .SetApplicationName("CloneEbayAdminPortal")
    .PersistKeysToDbContext<CloneEbayDbContext>();

builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "CloneEbay.Admin", time = DateTime.UtcNow }));
app.MapRazorPages();

app.Run();
