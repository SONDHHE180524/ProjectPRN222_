using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Categories;

[Authorize(Policy = "RequireMonitorOrSuper")]
public sealed class IndexModel(IProductModerationService service) : BaseAdminPageModel
{
    public List<CategoryDto> Categories { get; private set; } = new();
    public async Task OnGetAsync() => Categories = await service.GetCategoriesAsync();

    public async Task<IActionResult> OnPostAddAsync(string name) =>
        RedirectWithFeedback(await service.AddCategoryAsync(CurrentAdminId, name, ClientIp));

    public async Task<IActionResult> OnPostRenameAsync(int id, string name) =>
        RedirectWithFeedback(await service.RenameCategoryAsync(CurrentAdminId, id, name, ClientIp));

    public async Task<IActionResult> OnPostDeleteAsync(int id) =>
        RedirectWithFeedback(await service.DeleteCategoryAsync(CurrentAdminId, id, ClientIp));
}
