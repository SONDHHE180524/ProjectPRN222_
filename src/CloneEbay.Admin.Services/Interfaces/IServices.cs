using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;

namespace CloneEbay.Admin.Services.Interfaces;

public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}

public interface IAuditLogService
{
    Task LogSensitiveAsync(int adminId, string actionType, string targetEntity, int? targetId, string? ipAddress, object payload);
    Task<PagedResult<AuditLogViewDto>> GetDecryptedLogsAsync(string? actionType, string? targetEntity, int page, int pageSize);
}

public interface ITotpService
{
    string GenerateSecret();
    bool VerifyCode(string base32Secret, string code);
    string GenerateCurrentCode(string base32Secret);
    string BuildOtpAuthUri(string email, string secret, string issuer = "CloneEbayAdmin");
    string GenerateQrCodeBase64(string otpAuthUri);
}

public interface IAuthAdminService
{
    Task<ServiceResult<AdminLoginResultDto>> ValidateLoginAsync(string email, string password, string? clientIp);
    Task<ServiceResult<AdminLoginResultDto>> VerifyTwoFactorAsync(int userId, string code, string? clientIp);
    Task<TwoFactorSetupDto?> GetTwoFactorSetupAsync(int userId);
    Task<ServiceResult> EnableTwoFactorAsync(int userId, string secret, string code, string? ipAddress);
    Task<ServiceResult> DisableTwoFactorAsync(int userId, string? ipAddress);
    bool IsInternalIp(string? remoteIp, string? accountAllowedIps);
    Task<List<AdminAccountDto>> GetAllAdminsAsync();
    Task<ServiceResult> UpdateAdminRoleAsync(int actorAdminId, int targetAdminId, string newAdminType, string? allowedIps, string? ipAddress);
    Task<ServiceResult> CreateAdminAsync(int actorAdminId, string username, string email, string password, string adminType, string? ipAddress);
    Task<AdminProfileDto?> GetProfileAsync(int userId);
    Task<ServiceResult> UpdateProfileAsync(int userId, string username, string? avatarUrl, string? ipAddress);
    Task<ServiceResult> ChangePasswordAsync(int userId, string currentPassword, string newPassword, string confirmPassword, string? ipAddress);
}

public interface IUserModerationService
{
    Task<PagedResult<UserListItemDto>> GetUsersAsync(string? search, string? role, string? status, int page, int pageSize);
    Task<UserDetailDto?> GetUserDetailAsync(int userId);
    Task<ServiceResult> ApproveUserAsync(int adminId, int userId, string? ipAddress);
    Task<ServiceResult> LockUserAsync(int adminId, int userId, string reason, string? ipAddress);
    Task<ServiceResult> UnlockUserAsync(int adminId, int userId, string? ipAddress);
}

public interface IProductModerationService
{
    Task<PagedResult<ProductListItemDto>> GetProductsAsync(string? search, int? categoryId, string? moderationStatus, bool? isAuction, int page, int pageSize);
    Task<Product?> GetProductDetailAsync(int productId);
    Task<ServiceResult> ModerateProductAsync(int adminId, int productId, string newStatus, string? reason, string? ipAddress);
    Task<List<CategoryDto>> GetCategoriesAsync();
    Task<ServiceResult> AddCategoryAsync(int adminId, string name, string? ipAddress);
    Task<ServiceResult> RenameCategoryAsync(int adminId, int categoryId, string name, string? ipAddress);
    Task<ServiceResult> DeleteCategoryAsync(int adminId, int categoryId, string? ipAddress);
}

public interface IOrderService
{
    Task<PagedResult<OrderListItemDto>> GetOrdersAsync(string? search, string? status, DateTime? fromDate, DateTime? toDate, int page, int pageSize);
    Task<OrderDetailDto?> GetOrderDetailAsync(int orderId);
    Task<ServiceResult> EmergencyCancelOrderAsync(int adminId, int orderId, string reason, string? ipAddress);
}

public interface IDisputeService
{
    Task<PagedResult<DisputeListItemDto>> GetDisputesAsync(string? status, int? assignedAdminId, int page, int pageSize);
    Task<DisputeDetailDto?> GetDisputeDetailAsync(int disputeId);
    Task<List<AdminAccountDto>> GetSupportAdminsAsync();
    Task<ServiceResult> AssignDisputeAsync(int actorAdminId, int disputeId, int targetAdminId, string? note, string? ipAddress);
    Task<ServiceResult> ResolveDisputeAsync(int adminId, int disputeId, string outcome, string resolutionText, bool refundBuyer, string? ipAddress);
}

public interface IReturnRequestService
{
    Task<PagedResult<ReturnRequestItemDto>> GetReturnRequestsAsync(string? status, int page, int pageSize);
    Task<ServiceResult> ProcessReturnRequestAsync(int adminId, int returnId, bool approve, string? note, string? ipAddress);
}

public interface IReviewMonitorService
{
    Task<PagedResult<ReviewListItemDto>> GetReviewsAsync(string? search, int? rating, bool? isHidden, int page, int pageSize);
    Task<ServiceResult> ToggleHideReviewAsync(int adminId, int reviewId, bool hide, string? note, string? ipAddress);
    Task<List<SellerFeedbackDto>> GetSellerFeedbacksAsync(bool onlyLowReputation);
}

public interface IDashboardWidget
{
    int Order { get; }
    Task<DashboardWidgetResultDto> BuildAsync();
}

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetDashboardAsync(string period, DateTime? fromDate, DateTime? toDate);
}

public interface IEmailNotificationService
{
    Task<ServiceResult> SendAnnouncementAsync(int adminId, string title, string contentHtml, string targetGroup, string? singleEmail, string? ipAddress);
    Task<List<SystemAnnouncementViewDto>> GetRecentAnnouncementsAsync();
}
