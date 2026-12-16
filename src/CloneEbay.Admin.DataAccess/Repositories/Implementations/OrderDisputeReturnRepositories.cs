using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.DataAccess.Context;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CloneEbay.Admin.DataAccess.Repositories.Implementations;

public class OrderRepository : IOrderRepository
{
    private readonly CloneEbayDbContext _context;

    public OrderRepository(CloneEbayDbContext context)
    {
        _context = context;
    }

    public Task<PagedResult<OrderListItemDto>> GetOrdersAsync(
        string? search, string? status, DateTime? fromDate, DateTime? toDate, int page, int pageSize)
    {
        var query = _context.OrderTables
            .AsNoTracking()
            .Include(o => o.Buyer)
            .Include(o => o.Payments)
            .Include(o => o.ShippingInfos)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            if (int.TryParse(term, out int orderId))
                query = query.Where(o => o.Id == orderId);
            else
                query = query.Where(o =>
                    o.Buyer != null &&
                    ((o.Buyer.Username != null && o.Buyer.Username.ToLower().Contains(term)) ||
                     (o.Buyer.Email != null && o.Buyer.Email.ToLower().Contains(term))));
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status);

        if (fromDate.HasValue)
            query = query.Where(o => o.OrderDate >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(o => o.OrderDate < toDate.Value.Date.AddDays(1));

        return query
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new OrderListItemDto
            {
                Id = o.Id,
                BuyerName = o.Buyer != null ? o.Buyer.Username ?? "-" : "-",
                BuyerEmail = o.Buyer != null ? o.Buyer.Email ?? "-" : "-",
                OrderDate = o.OrderDate,
                TotalPrice = o.TotalPrice ?? 0m,
                Status = o.Status ?? string.Empty,
                PaymentMethod = o.Payments.OrderByDescending(p => p.Id).Select(p => p.Method).FirstOrDefault() ?? "-",
                PaymentStatus = o.Payments.OrderByDescending(p => p.Id).Select(p => p.Status).FirstOrDefault() ?? "-",
                ShippingStatus = o.ShippingInfos.OrderByDescending(s => s.Id).Select(s => s.Status).FirstOrDefault() ?? "-",
                TrackingNumber = o.ShippingInfos.OrderByDescending(s => s.Id).Select(s => s.TrackingNumber).FirstOrDefault()
            })
            .ToPagedResultAsync(page, pageSize);
    }

    public async Task<OrderDetailDto?> GetOrderDetailAsync(int orderId)
    {
        var o = await _context.OrderTables
            .AsNoTracking()
            .Include(x => x.Buyer)
            .Include(x => x.Address)
            .Include(x => x.Payments)
            .Include(x => x.ShippingInfos)
            .Include(x => x.OrderItems)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p!.Seller)
            .Include(x => x.Disputes)
                .ThenInclude(d => d.RaisedByNavigation)
            .Include(x => x.Disputes)
                .ThenInclude(d => d.DisputeAssignment)
                    .ThenInclude(da => da!.AssignedAdmin)
            .Include(x => x.ReturnRequests)
                .ThenInclude(r => r.User)
            .FirstOrDefaultAsync(x => x.Id == orderId);

        if (o == null) return null;

        var payment = o.Payments.OrderByDescending(p => p.Id).FirstOrDefault();
        var shipping = o.ShippingInfos.OrderByDescending(s => s.Id).FirstOrDefault();

        return new OrderDetailDto
        {
            Id = o.Id,
            BuyerName = o.Buyer?.Username ?? "-",
            BuyerEmail = o.Buyer?.Email ?? "-",
            OrderDate = o.OrderDate,
            TotalPrice = o.TotalPrice ?? 0m,
            Status = o.Status ?? string.Empty,
            PaymentMethod = payment?.Method ?? "-",
            PaymentStatus = payment?.Status ?? "-",
            PaidAt = payment?.PaidAt,
            ShippingStatus = shipping?.Status ?? "-",
            TrackingNumber = shipping?.TrackingNumber,
            Carrier = shipping?.Carrier,
            EstimatedArrival = shipping?.EstimatedArrival,
            ShippingAddress = o.Address == null
                ? "-"
                : $"{o.Address.FullName} ({o.Address.Phone}) - {o.Address.Street}, {o.Address.City}, {o.Address.Country}",
            Items = o.OrderItems.Select(i => new OrderItemDetailDto
            {
                ProductId = i.ProductId ?? 0,
                ProductTitle = i.Product?.Title ?? "San pham",
                SellerName = i.Product?.Seller?.Username ?? "-",
                Quantity = i.Quantity ?? 0,
                UnitPrice = i.UnitPrice ?? 0m
            }).ToList(),
            Disputes = o.Disputes.Select(d => new DisputeListItemDto
            {
                Id = d.Id,
                OrderId = o.Id,
                OrderTotal = o.TotalPrice ?? 0m,
                RaisedByName = d.RaisedByNavigation?.Username ?? "-",
                Description = d.Description ?? string.Empty,
                Status = d.Status ?? string.Empty,
                Resolution = d.Resolution,
                AssignedAdminName = d.DisputeAssignment?.AssignedAdmin?.Username
            }).ToList(),
            ReturnRequests = o.ReturnRequests.Select(r => new ReturnRequestItemDto
            {
                Id = r.Id,
                OrderId = o.Id,
                BuyerName = r.User?.Username ?? "-",
                Reason = r.Reason ?? string.Empty,
                Status = r.Status ?? string.Empty,
                CreatedAt = r.CreatedAt
            }).ToList()
        };
    }

    public Task<OrderTable?> GetOrderEntityAsync(int orderId) =>
        _context.OrderTables
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.Id == orderId);

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}

public class DisputeRepository : IDisputeRepository
{
    private readonly CloneEbayDbContext _context;

    public DisputeRepository(CloneEbayDbContext context)
    {
        _context = context;
    }

    public Task<PagedResult<DisputeListItemDto>> GetDisputesAsync(string? status, int? assignedAdminId, int page, int pageSize)
    {
        var query = _context.Disputes
            .AsNoTracking()
            .Include(d => d.Order)
            .Include(d => d.RaisedByNavigation)
            .Include(d => d.DisputeAssignment)
                .ThenInclude(a => a!.AssignedAdmin)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(d => d.Status == status);

        if (assignedAdminId.HasValue)
        {
            if (assignedAdminId.Value == 0)
                query = query.Where(d => d.DisputeAssignment == null || d.DisputeAssignment.AssignedAdminId == null);
            else
                query = query.Where(d => d.DisputeAssignment != null && d.DisputeAssignment.AssignedAdminId == assignedAdminId.Value);
        }

        return query
            .OrderBy(d => d.Status == "Resolved" ? 2 : d.Status == "Under Review" ? 1 : 0)
            .ThenByDescending(d => d.Id)
            .Select(d => new DisputeListItemDto
            {
                Id = d.Id,
                OrderId = d.OrderId ?? 0,
                OrderTotal = d.Order != null ? d.Order.TotalPrice ?? 0m : 0m,
                RaisedByName = d.RaisedByNavigation != null ? d.RaisedByNavigation.Username ?? "-" : "-",
                RaisedByEmail = d.RaisedByNavigation != null ? d.RaisedByNavigation.Email ?? "-" : "-",
                Description = d.Description ?? string.Empty,
                Status = d.Status ?? "Open",
                Resolution = d.Resolution,
                AssignedAdminId = d.DisputeAssignment != null ? d.DisputeAssignment.AssignedAdminId : null,
                AssignedAdminName = d.DisputeAssignment != null && d.DisputeAssignment.AssignedAdmin != null
                    ? d.DisputeAssignment.AssignedAdmin.Username
                    : null,
                CreatedAt = d.DisputeAssignment != null ? d.DisputeAssignment.CreatedAt : DateTime.Now,
                ResolvedAt = d.DisputeAssignment != null ? d.DisputeAssignment.ResolvedAt : null,
                AdminNotes = d.DisputeAssignment != null ? d.DisputeAssignment.AdminNotes : null
            })
            .ToPagedResultAsync(page, pageSize);
    }

    public async Task<DisputeDetailDto?> GetDisputeDetailAsync(int disputeId)
    {
        var d = await _context.Disputes
            .AsNoTracking()
            .Include(x => x.RaisedByNavigation)
            .Include(x => x.DisputeAssignment)
                .ThenInclude(a => a!.AssignedAdmin)
            .Include(x => x.Order)
                .ThenInclude(o => o!.Payments)
            .Include(x => x.Order)
                .ThenInclude(o => o!.OrderItems)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p!.Seller)
            .FirstOrDefaultAsync(x => x.Id == disputeId);

        if (d == null) return null;

        var sellerIds = d.Order?.OrderItems
            .Select(i => i.Product?.SellerId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList() ?? new List<int>();

        var relatedMessages = new List<DisputeMessageDto>();
        if (d.RaisedBy.HasValue && sellerIds.Count > 0)
        {
            relatedMessages = await _context.Messages
                .AsNoTracking()
                .Include(m => m.Sender)
                .Where(m =>
                    (m.SenderId == d.RaisedBy && m.ReceiverId.HasValue && sellerIds.Contains(m.ReceiverId.Value)) ||
                    (m.ReceiverId == d.RaisedBy && m.SenderId.HasValue && sellerIds.Contains(m.SenderId.Value)))
                .OrderBy(m => m.Timestamp)
                .Select(m => new DisputeMessageDto
                {
                    SenderName = m.Sender != null ? m.Sender.Username ?? "-" : "-",
                    Content = m.Content ?? string.Empty,
                    Timestamp = m.Timestamp
                })
                .ToListAsync();
        }

        var payment = d.Order?.Payments.OrderByDescending(p => p.Id).FirstOrDefault();

        return new DisputeDetailDto
        {
            Id = d.Id,
            OrderId = d.OrderId ?? 0,
            OrderTotal = d.Order?.TotalPrice ?? 0m,
            OrderStatus = d.Order?.Status ?? "-",
            PaymentMethod = payment?.Method ?? "-",
            PaymentStatus = payment?.Status ?? "-",
            RaisedByName = d.RaisedByNavigation?.Username ?? "-",
            RaisedByEmail = d.RaisedByNavigation?.Email ?? "-",
            Description = d.Description ?? string.Empty,
            Status = d.Status ?? "Open",
            Resolution = d.Resolution,
            AssignedAdminId = d.DisputeAssignment?.AssignedAdminId,
            AssignedAdminName = d.DisputeAssignment?.AssignedAdmin?.Username,
            CreatedAt = d.DisputeAssignment?.CreatedAt ?? DateTime.Now,
            ResolvedAt = d.DisputeAssignment?.ResolvedAt,
            AdminNotes = d.DisputeAssignment?.AdminNotes,
            OrderItems = d.Order?.OrderItems.Select(i => new OrderItemDetailDto
            {
                ProductId = i.ProductId ?? 0,
                ProductTitle = i.Product?.Title ?? "San pham",
                SellerName = i.Product?.Seller?.Username ?? "-",
                Quantity = i.Quantity ?? 0,
                UnitPrice = i.UnitPrice ?? 0m
            }).ToList() ?? new List<OrderItemDetailDto>(),
            RelatedMessages = relatedMessages
        };
    }

    public Task<Dispute?> GetDisputeEntityAsync(int disputeId) =>
        _context.Disputes
            .Include(d => d.Order)
                .ThenInclude(o => o!.Payments)
            .Include(d => d.DisputeAssignment)
            .FirstOrDefaultAsync(d => d.Id == disputeId);

    public async Task<DisputeAssignment> GetOrCreateAssignmentAsync(int disputeId)
    {
        var assignment = await _context.DisputeAssignments.FirstOrDefaultAsync(a => a.DisputeId == disputeId);
        if (assignment == null)
        {
            assignment = new DisputeAssignment
            {
                DisputeId = disputeId,
                CreatedAt = DateTime.Now
            };
            _context.DisputeAssignments.Add(assignment);
        }

        return assignment;
    }

    public Task<List<AdminAccountDto>> GetSupportAdminsAsync() =>
        _context.Users
            .AsNoTracking()
            .Include(u => u.AdminAccountProfile)
            .Where(u => u.Role == "Admin" && u.AdminAccountProfile != null && u.AdminAccountProfile.AdminType == "Support")
            .OrderBy(u => u.Username)
            .Select(u => new AdminAccountDto
            {
                UserId = u.Id,
                Username = u.Username ?? string.Empty,
                Email = u.Email ?? string.Empty,
                AdminType = u.AdminAccountProfile!.AdminType ?? "Support"
            })
            .ToListAsync();

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}

public class ReturnRepository : IReturnRepository
{
    private readonly CloneEbayDbContext _context;

    public ReturnRepository(CloneEbayDbContext context)
    {
        _context = context;
    }

    public Task<PagedResult<ReturnRequestItemDto>> GetReturnRequestsAsync(string? status, int page, int pageSize)
    {
        var query = _context.ReturnRequests
            .AsNoTracking()
            .Include(r => r.Order)
            .Include(r => r.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(r => r.Status == status);

        return query
            .OrderBy(r => r.Status == "Pending" ? 0 : 1)
            .ThenByDescending(r => r.CreatedAt)
            .Select(r => new ReturnRequestItemDto
            {
                Id = r.Id,
                OrderId = r.OrderId ?? 0,
                OrderTotal = r.Order != null ? r.Order.TotalPrice ?? 0m : 0m,
                OrderStatus = r.Order != null ? r.Order.Status ?? "-" : "-",
                BuyerName = r.User != null ? r.User.Username ?? "-" : "-",
                BuyerEmail = r.User != null ? r.User.Email ?? "-" : "-",
                Reason = r.Reason ?? string.Empty,
                Status = r.Status ?? "Pending",
                CreatedAt = r.CreatedAt
            })
            .ToPagedResultAsync(page, pageSize);
    }

    public Task<ReturnRequest?> GetReturnEntityAsync(int returnId) =>
        _context.ReturnRequests
            .Include(r => r.Order)
                .ThenInclude(o => o!.Payments)
            .FirstOrDefaultAsync(r => r.Id == returnId);

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
