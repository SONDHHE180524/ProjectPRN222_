using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Products;

[Authorize(Policy = "RequireMonitorOrSuper")]
public sealed class DetailsModel(IProductModerationService service) : BaseAdminPageModel
{
    public Product Item { get; private set; } = null!;
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var item = await service.GetProductDetailAsync(id);
        if (item == null) return NotFound();
        Item = item;
        if (!Url.IsLocalUrl(ReturnUrl)) ReturnUrl = Url.Page("Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, string operation, string? reason)
    {
        var result = await service.ModerateProductAsync(CurrentAdminId, id, operation, reason, ClientIp);
        return RedirectWithFeedback(result, "Details", new { id, ReturnUrl });
    }
}
