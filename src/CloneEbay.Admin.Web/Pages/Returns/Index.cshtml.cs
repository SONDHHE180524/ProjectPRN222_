using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Returns;

[Authorize(Policy = "RequireSupportOrSuper")]
public class IndexModel : BaseAdminPageModel
{
    private readonly IReturnRequestService _returnService;

    public IndexModel(IReturnRequestService returnService) => _returnService = returnService;

    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

    public PagedResult<ReturnRequestItemDto> Returns { get; set; } = new();

    public async Task OnGetAsync()
    {
        Returns = await _returnService.GetReturnRequestsAsync(Status, PageNumber, 10);
    }

    public async Task<IActionResult> OnPostProcessAsync(int returnId, bool approve, string? note)
    {
        var res = await _returnService.ProcessReturnRequestAsync(CurrentAdminId, returnId, approve, note, ClientIp);
        return RedirectWithFeedback(res);
    }
}
