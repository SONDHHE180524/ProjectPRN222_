using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Users;

[Authorize(Policy = "RequireSupportOrSuper")]
public sealed class DetailsModel(IUserModerationService service) : BaseAdminPageModel
{
    public UserDetailDto Item { get; private set; } = null!;
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var item = await service.GetUserDetailAsync(id);
        if (item == null) return NotFound();
        Item = item;
        if (!Url.IsLocalUrl(ReturnUrl)) ReturnUrl = Url.Page("Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, string operation, string? reason)
    {
        var result = operation switch
        {
            "Approve" => await service.ApproveUserAsync(CurrentAdminId, id, ClientIp),
            "Lock" => await service.LockUserAsync(CurrentAdminId, id, reason ?? "", ClientIp),
            "Unlock" => await service.UnlockUserAsync(CurrentAdminId, id, ClientIp),
            _ => ServiceResult.Fail("Thao tác không hợp lệ.")
        };
        return RedirectWithFeedback(result, "Details", new { id, ReturnUrl });
    }
}
