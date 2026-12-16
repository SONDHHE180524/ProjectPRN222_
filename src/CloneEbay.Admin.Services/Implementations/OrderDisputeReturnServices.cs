using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Enums;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using CloneEbay.Admin.Services.Interfaces;

namespace CloneEbay.Admin.Services.Implementations;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepo;
    private readonly IAuditLogService _auditLog;

    public OrderService(IOrderRepository orderRepo, IAuditLogService auditLog)
    {
        _orderRepo = orderRepo;
        _auditLog = auditLog;
    }

    public Task<PagedResult<OrderListItemDto>> GetOrdersAsync(
        string? search, string? status, DateTime? fromDate, DateTime? toDate, int page, int pageSize) =>
        _orderRepo.GetOrdersAsync(search, status, fromDate, toDate, page, pageSize);

    public Task<OrderDetailDto?> GetOrderDetailAsync(int orderId) =>
        _orderRepo.GetOrderDetailAsync(orderId);

    public async Task<ServiceResult> EmergencyCancelOrderAsync(int adminId, int orderId, string reason, string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return ServiceResult.Fail("Vui lòng nhập lý do hủy đơn.");

        var order = await _orderRepo.GetOrderEntityAsync(orderId);
        if (order == null) return ServiceResult.Fail("Không tìm thấy đơn hàng.");
        if (order.Status == "Completed" || order.Status == "Cancelled")
            return ServiceResult.Fail($"Đơn hàng #{orderId} đang ở trạng thái {order.Status}, không thể hủy khẩn cấp.");

        var oldStatus = order.Status;
        order.Status = "Cancelled";
        await _orderRepo.SaveChangesAsync();

        await _auditLog.LogSensitiveAsync(adminId, "CANCEL_ORDER", "OrderTable", orderId, ipAddress,
            new { OrderId = orderId, OldStatus = oldStatus, Total = order.TotalPrice, Reason = reason.Trim() });

        return ServiceResult.Ok($"Đã hủy khẩn cấp đơn hàng #{orderId}.");
    }
}

public class DisputeService : IDisputeService
{
    private readonly IDisputeRepository _disputeRepo;
    private readonly IAuditLogService _auditLog;

    public DisputeService(IDisputeRepository disputeRepo, IAuditLogService auditLog)
    {
        _disputeRepo = disputeRepo;
        _auditLog = auditLog;
    }

    public Task<PagedResult<DisputeListItemDto>> GetDisputesAsync(string? status, int? assignedAdminId, int page, int pageSize) =>
        _disputeRepo.GetDisputesAsync(status, assignedAdminId, page, pageSize);

    public Task<DisputeDetailDto?> GetDisputeDetailAsync(int disputeId) =>
        _disputeRepo.GetDisputeDetailAsync(disputeId);

    public Task<List<AdminAccountDto>> GetSupportAdminsAsync() =>
        _disputeRepo.GetSupportAdminsAsync();

    public async Task<ServiceResult> AssignDisputeAsync(
        int actorAdminId, int disputeId, int targetAdminId, string? note, string? ipAddress)
    {
        var dispute = await _disputeRepo.GetDisputeEntityAsync(disputeId);
        if (dispute == null) return ServiceResult.Fail("Không tìm thấy khiếu nại.");
        if (dispute.Status == DisputeStatuses.Resolved)
            return ServiceResult.Fail("Khiếu nại này đã được phân xử xong.");

        var assignment = await _disputeRepo.GetOrCreateAssignmentAsync(disputeId);
        assignment.AssignedAdminId = targetAdminId;
        assignment.AssignedByAdminId = actorAdminId;
        assignment.AssignedAt = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(note))
            assignment.AdminNotes = note.Trim();

        if (dispute.Status == DisputeStatuses.Open)
            dispute.Status = DisputeStatuses.UnderReview;

        await _disputeRepo.SaveChangesAsync();

        await _auditLog.LogSensitiveAsync(actorAdminId, "ASSIGN_DISPUTE", "Dispute", disputeId, ipAddress,
            new { DisputeId = disputeId, AssignedToAdminId = targetAdminId, Note = note });

        return ServiceResult.Ok($"Đã điều phối khiếu nại #{disputeId} cho nhân viên hỗ trợ.");
    }

    public async Task<ServiceResult> ResolveDisputeAsync(
        int adminId, int disputeId, string outcome, string resolutionText, bool refundBuyer, string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(resolutionText))
            return ServiceResult.Fail("Vui lòng nhập nội dung phán quyết (Resolution).");

        var dispute = await _disputeRepo.GetDisputeEntityAsync(disputeId);
        if (dispute == null) return ServiceResult.Fail("Không tìm thấy khiếu nại.");
        if (dispute.Status == DisputeStatuses.Resolved)
            return ServiceResult.Fail("Khiếu nại này đã được phân xử trước đó.");

        dispute.Status = DisputeStatuses.Resolved;
        dispute.Resolution = $"[{outcome}] {resolutionText.Trim()}";

        var assignment = await _disputeRepo.GetOrCreateAssignmentAsync(disputeId);
        assignment.AssignedAdminId ??= adminId;
        assignment.ResolvedAt = DateTime.Now;
        assignment.AdminNotes = resolutionText.Trim();

        if (refundBuyer && dispute.Order != null)
        {
            dispute.Order.Status = "Returned";
            foreach (var payment in dispute.Order.Payments)
            {
                payment.Status = "Refunded";
            }
        }
        else if (!refundBuyer && dispute.Order != null && dispute.Order.Status == "Disputed")
        {
            dispute.Order.Status = "Completed";
        }

        await _disputeRepo.SaveChangesAsync();

        await _auditLog.LogSensitiveAsync(adminId, "RESOLVE_DISPUTE", "Dispute", disputeId, ipAddress,
            new
            {
                DisputeId = disputeId,
                OrderId = dispute.OrderId,
                Outcome = outcome,
                RefundBuyer = refundBuyer,
                Amount = dispute.Order?.TotalPrice,
                Resolution = resolutionText.Trim()
            });

        return ServiceResult.Ok($"Đã phân xử khiếu nại #{disputeId} thành công.");
    }
}

public class ReturnRequestService : IReturnRequestService
{
    private readonly IReturnRepository _returnRepo;
    private readonly IAuditLogService _auditLog;

    public ReturnRequestService(IReturnRepository returnRepo, IAuditLogService auditLog)
    {
        _returnRepo = returnRepo;
        _auditLog = auditLog;
    }

    public Task<PagedResult<ReturnRequestItemDto>> GetReturnRequestsAsync(string? status, int page, int pageSize) =>
        _returnRepo.GetReturnRequestsAsync(status, page, pageSize);

    public async Task<ServiceResult> ProcessReturnRequestAsync(
        int adminId, int returnId, bool approve, string? note, string? ipAddress)
    {
        var req = await _returnRepo.GetReturnEntityAsync(returnId);
        if (req == null) return ServiceResult.Fail("Không tìm thấy yêu cầu hoàn trả.");
        if (req.Status != ReturnStatuses.Pending)
            return ServiceResult.Fail($"Yêu cầu #{returnId} đã được xử lý ({req.Status}).");

        req.Status = approve ? ReturnStatuses.Approved : ReturnStatuses.Rejected;

        if (approve && req.Order != null)
        {
            req.Order.Status = "Returned";
            foreach (var pay in req.Order.Payments)
            {
                pay.Status = "Refunded";
            }
        }

        await _returnRepo.SaveChangesAsync();

        await _auditLog.LogSensitiveAsync(adminId, approve ? "APPROVE_RETURN" : "REJECT_RETURN", "ReturnRequest", returnId, ipAddress,
            new { ReturnId = returnId, OrderId = req.OrderId, Approved = approve, Amount = req.Order?.TotalPrice, Note = note });

        return ServiceResult.Ok(approve
            ? $"Đã chấp nhận yêu cầu hoàn trả #{returnId} và cập nhật hoàn tiền."
            : $"Đã từ chối yêu cầu hoàn trả #{returnId}.");
    }
}
