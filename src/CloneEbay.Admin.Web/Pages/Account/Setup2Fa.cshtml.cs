using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Account;

public class Setup2FaModel : BaseAdminPageModel
{
    private readonly IAuthAdminService _authService;

    public Setup2FaModel(IAuthAdminService authService) => _authService = authService;

    public TwoFactorSetupDto? Setup { get; set; }

    public async Task OnGetAsync()
    {
        Setup = await _authService.GetTwoFactorSetupAsync(CurrentAdminId);
    }

    public async Task<IActionResult> OnPostEnableAsync(string secret, string code)
    {
        var result = await _authService.EnableTwoFactorAsync(CurrentAdminId, secret, code, ClientIp);
        return RedirectWithFeedback(result);
    }

    public async Task<IActionResult> OnPostDisableAsync()
    {
        var result = await _authService.DisableTwoFactorAsync(CurrentAdminId, ClientIp);
        return RedirectWithFeedback(result);
    }
}
