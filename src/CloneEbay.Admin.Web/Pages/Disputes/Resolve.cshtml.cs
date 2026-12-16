using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Disputes;

[Authorize(Policy = "RequireSupportOrSuper")]
public class ResolveModel : BaseAdminPageModel
{
    private readonly IDisputeService _disputeService;

    public ResolveModel(IDisputeService disputeService) => _disputeService = disputeService;

    public DisputeDetailDto? Dispute { get; set; }
    public List<AdminAccountDto> SupportAdmins { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Dispute = await _disputeService.GetDisputeDetailAsync(id);
        if (Dispute == null) return RedirectWithFeedback(ServiceResult.Fail("Không tìm thấy khiếu nại."), "/Disputes/Index");
        SupportAdmins = await _disputeService.GetSupportAdminsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAssignAsync(int disputeId, int targetAdminId, string? note)
    {
        var res = await _disputeService.AssignDisputeAsync(CurrentAdminId, disputeId, targetAdminId, note, ClientIp);
        return RedirectWithFeedback(res, null, new { id = disputeId });
    }

    public async Task<IActionResult> OnPostResolveAsync(int disputeId, bool refundBuyer, string resolutionText)
    {
        var outcome = refundBuyer ? "Refund Buyer" : "Dismissed";
        var res = await _disputeService.ResolveDisputeAsync(CurrentAdminId, disputeId, outcome, resolutionText, refundBuyer, ClientIp);
        return RedirectWithFeedback(res, null, new { id = disputeId });
    }
}
