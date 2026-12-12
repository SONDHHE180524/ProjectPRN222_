using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Enums;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Admins;

[Authorize(Policy = "RequireSuperAdmin")]
public class IndexModel : BaseAdminPageModel
{
    private readonly IAuthAdminService _authService;

    public IndexModel(IAuthAdminService authService) => _authService = authService;

    public List<AdminAccountDto> Admins { get; set; } = new();

    [BindProperty] public string NewUsername { get; set; } = string.Empty;
    [BindProperty] public string NewEmail { get; set; } = string.Empty;
    [BindProperty] public string NewPassword { get; set; } = "123456";
    [BindProperty] public string NewAdminType { get; set; } = AdminRoleNames.Monitor;

    public async Task OnGetAsync()
    {
        Admins = await _authService.GetAllAdminsAsync();
    }

    public async Task<IActionResult> OnPostUpdateRoleAsync(int targetAdminId, string newAdminType, string? allowedIps)
    {
        var res = await _authService.UpdateAdminRoleAsync(CurrentAdminId, targetAdminId, newAdminType, allowedIps, ClientIp);
        return RedirectWithFeedback(res);
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        var res = await _authService.CreateAdminAsync(CurrentAdminId, NewUsername, NewEmail, NewPassword, NewAdminType, ClientIp);
        return RedirectWithFeedback(res);
    }
}
