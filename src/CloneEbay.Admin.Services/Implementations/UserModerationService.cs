using System.Transactions;
using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using CloneEbay.Admin.Services.Interfaces;

namespace CloneEbay.Admin.Services.Implementations;

public sealed class UserModerationService(IUserRepository users, IAuditLogService audit) : IUserModerationService
{
    public Task<PagedResult<UserListItemDto>> GetUsersAsync(string? search, string? role, string? status, int page, int pageSize)
        => users.GetUsersAsync(search?.Trim(), role, status, Math.Clamp(page, 1, 20000000), Math.Clamp(pageSize, 1, 100));

    public Task<UserDetailDto?> GetUserDetailAsync(int userId) => users.GetUserDetailAsync(userId);
    public Task<ServiceResult> ApproveUserAsync(int adminId, int userId, string? ipAddress)
        => ChangeAsync(adminId, userId, "APPROVE_USER", null, ipAddress);
    public Task<ServiceResult> LockUserAsync(int adminId, int userId, string reason, string? ipAddress)
        => ChangeAsync(adminId, userId, "LOCK_USER", reason?.Trim(), ipAddress);
    public Task<ServiceResult> UnlockUserAsync(int adminId, int userId, string? ipAddress)
        => ChangeAsync(adminId, userId, "UNLOCK_USER", null, ipAddress);

    private async Task<ServiceResult> ChangeAsync(int adminId, int userId, string action, string? reason, string? ip)
    {
        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        if (adminId <= 0 || userId == adminId || await users.GetUserEntityAsync(userId) == null)
            return ServiceResult.Fail("Không tìm thấy tài khoản người mua hoặc người bán.");
        var record = await users.GetOrCreateModerationAsync(userId);
        var previous = new { record.ApprovalStatus, record.IsLocked, record.LockReason };
        string message;
        switch (action)
        {
            case "APPROVE_USER" when record.ApprovalStatus == "Pending" && !record.IsLocked:
                record.ApprovalStatus = "Approved";
                message = "Đã duyệt tài khoản.";
                break;
            case "LOCK_USER" when !record.IsLocked:
                if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
                    return ServiceResult.Fail("Nhập lý do khóa từ 1 đến 500 ký tự.");
                record.IsLocked = true;
                record.LockReason = reason;
                message = "Đã khóa tài khoản.";
                break;
            case "UNLOCK_USER" when record.IsLocked:
                record.IsLocked = false;
                record.LockReason = null;
                message = "Đã mở khóa tài khoản.";
                break;
            default:
                return ServiceResult.Fail("Trạng thái tài khoản không cho phép thao tác này.");
        }
        record.ModeratedAt = DateTime.Now;
        record.ModeratedByAdminId = adminId;
        await users.SaveChangesAsync();
        await audit.LogSensitiveAsync(adminId, action, "User", userId, ip, new { previous, reason });
        transaction.Complete();
        return ServiceResult.Ok(message);
    }
}
