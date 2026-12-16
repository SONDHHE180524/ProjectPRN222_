using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Disputes;

[Authorize(Policy = "RequireSupportOrSuper")]
public class IndexModel : BaseAdminPageModel
{
    private readonly IDisputeService _disputeService;

    public IndexModel(IDisputeService disputeService) => _disputeService = disputeService;

    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int? AssignedAdminId { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

    public PagedResult<DisputeListItemDto> Disputes { get; set; } = new();
    public List<AdminAccountDto> SupportAdmins { get; set; } = new();

    public async Task OnGetAsync()
    {
        SupportAdmins = await _disputeService.GetSupportAdminsAsync();
        Disputes = await _disputeService.GetDisputesAsync(Status, AssignedAdminId, PageNumber, 10);
    }
}
