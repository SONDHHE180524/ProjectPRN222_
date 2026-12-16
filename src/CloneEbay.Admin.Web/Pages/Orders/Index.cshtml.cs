using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Orders;

public class IndexModel : BaseAdminPageModel
{
    private readonly IOrderService _orderService;

    public IndexModel(IOrderService orderService) => _orderService = orderService;

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? FromDate { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? ToDate { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

    public PagedResult<OrderListItemDto> Orders { get; set; } = new();

    public async Task OnGetAsync()
    {
        Orders = await _orderService.GetOrdersAsync(Search, Status, FromDate, ToDate, PageNumber, 10);
    }
}
