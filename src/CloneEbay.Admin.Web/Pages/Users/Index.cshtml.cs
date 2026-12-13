using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Users;

[Authorize(Policy = "RequireSupportOrSuper")]
public sealed class IndexModel(IUserModerationService service) : BaseAdminPageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public string? Role { get; set; }
    public PagedResult<UserListItemDto> Results { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Results = await service.GetUsersAsync(Search, Role, Status, PageNumber, 10);
    }
}
