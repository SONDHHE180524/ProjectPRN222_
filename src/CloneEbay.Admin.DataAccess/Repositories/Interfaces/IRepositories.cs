using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;

namespace CloneEbay.Admin.DataAccess.Repositories.Interfaces;

public interface IAdminRepository
{
    Task<User?> GetAdminByEmailAsync(string email);
    Task<User?> GetAdminByIdAsync(int userId);
    Task<List<AdminAccountDto>> GetAllAdminsAsync();
    Task UpdateAdminProfileAsync(AdminAccountProfile profile);
    Task UpdateUserAsync(User user);
    Task<int> CreateAdminAsync(User user, AdminAccountProfile profile, UserModeration moderation);
}

public interface IUserRepository
{
    Task<PagedResult<UserListItemDto>> GetUsersAsync(string? search, string? role, string? status, int page, int pageSize);
    Task<UserDetailDto?> GetUserDetailAsync(int userId);
    Task<User?> GetUserEntityAsync(int userId);
    Task<UserModeration> GetOrCreateModerationAsync(int userId);
    Task SaveChangesAsync();
}

public interface IProductRepository
{
    Task<PagedResult<ProductListItemDto>> GetProductsAsync(string? search, int? categoryId, string? moderationStatus, bool? isAuction, int page, int pageSize);
    Task<Product?> GetProductDetailAsync(int productId);
    Task<ProductModeration> GetOrCreateModerationAsync(int productId);
    Task<List<CategoryDto>> GetCategoriesAsync();
    Task<Category?> GetCategoryByIdAsync(int id);
    Task<bool> CategoryNameExistsAsync(string name, int exceptId);
    Task<bool> CategoryInUseAsync(int id);
    Task AddCategoryAsync(Category category);
    Task DeleteCategoryAsync(Category category);
    Task SaveChangesAsync();
}

public interface IOrderRepository
{
    Task<PagedResult<OrderListItemDto>> GetOrdersAsync(string? search, string? status, DateTime? fromDate, DateTime? toDate, int page, int pageSize);
    Task<OrderDetailDto?> GetOrderDetailAsync(int orderId);
    Task<OrderTable?> GetOrderEntityAsync(int orderId);
    Task SaveChangesAsync();
}

public interface IDisputeRepository
{
    Task<PagedResult<DisputeListItemDto>> GetDisputesAsync(string? status, int? assignedAdminId, int page, int pageSize);
    Task<DisputeDetailDto?> GetDisputeDetailAsync(int disputeId);
    Task<Dispute?> GetDisputeEntityAsync(int disputeId);
    Task<DisputeAssignment> GetOrCreateAssignmentAsync(int disputeId);
    Task<List<AdminAccountDto>> GetSupportAdminsAsync();
    Task SaveChangesAsync();
}

public interface IReturnRepository
{
    Task<PagedResult<ReturnRequestItemDto>> GetReturnRequestsAsync(string? status, int page, int pageSize);
    Task<ReturnRequest?> GetReturnEntityAsync(int returnId);
    Task SaveChangesAsync();
}

public interface IReviewRepository
{
    Task<PagedResult<ReviewListItemDto>> GetReviewsAsync(string? search, int? rating, bool? isHidden, int page, int pageSize);
    Task<Review?> GetReviewEntityAsync(int reviewId);
    Task<ReviewModeration> GetOrCreateModerationAsync(int reviewId);
    Task<List<SellerFeedbackDto>> GetSellerFeedbacksAsync(bool onlyLowReputation);
    Task SaveChangesAsync();
}

public interface IDashboardRepository
{
    Task<DashboardSummaryDto> GetDashboardStatsAsync(string period, DateTime? fromDate, DateTime? toDate);
    Task<int> GetLowStockCountAsync(int threshold = 5);
    Task<int> GetAuctionEndingSoonCountAsync(int withinHours = 48);
    Task<decimal> GetTodayRevenueAsync();
}

public interface IAuditLogRepository
{
    Task AddLogAsync(SensitiveAuditLog log);
    Task<PagedResult<SensitiveAuditLog>> GetLogsAsync(string? actionType, string? targetEntity, int page, int pageSize);
}

public interface IAnnouncementRepository
{
    Task AddAnnouncementAsync(SystemAnnouncement announcement);
    Task<List<SystemAnnouncementViewDto>> GetRecentAnnouncementsAsync(int take = 20);
    Task<List<string>> GetTargetEmailsAsync(string targetGroup, string? singleEmail);
}
