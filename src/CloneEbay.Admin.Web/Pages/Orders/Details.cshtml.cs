using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Enums;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Orders;

public class DetailsModel : BaseAdminPageModel
{
    private readonly IOrderService _orderService;

    public DetailsModel(IOrderService orderService) => _orderService = orderService;

    public OrderDetailDto? Order { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Order = await _orderService.GetOrderDetailAsync(id);
        if (Order == null) return RedirectWithFeedback(ServiceResult.Fail("Không tìm thấy đơn hàng."), "/Orders/Index");
        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(int orderId, string reason)
    {
        if (CurrentAdminRole is not (AdminRoleNames.SuperAdmin or AdminRoleNames.Support))
            return Forbid();

        var res = await _orderService.EmergencyCancelOrderAsync(CurrentAdminId, orderId, reason, ClientIp);
        return RedirectWithFeedback(res, null, new { id = orderId });
    }
}
