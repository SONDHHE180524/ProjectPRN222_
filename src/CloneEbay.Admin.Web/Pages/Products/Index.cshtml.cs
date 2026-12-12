using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Products;

[Authorize(Policy = "RequireMonitorOrSuper")]
public sealed class IndexModel(IProductModerationService service) : BaseAdminPageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int? CategoryId { get; set; }
    [BindProperty(SupportsGet = true)] public bool? IsAuction { get; set; }
    public List<CategoryDto> Categories { get; private set; } = new();
    public PagedResult<ProductListItemDto> Results { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Categories = await service.GetCategoriesAsync();
        Results = await service.GetProductsAsync(Search, CategoryId, Status, IsAuction, PageNumber, 10);
    }
}
