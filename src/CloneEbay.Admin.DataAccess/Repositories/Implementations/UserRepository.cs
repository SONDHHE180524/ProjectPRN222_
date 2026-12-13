using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.DataAccess.Context;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CloneEbay.Admin.DataAccess.Repositories.Implementations;

public sealed class UserRepository(CloneEbayDbContext db) : IUserRepository
{
    private IQueryable<User> Customers => db.Users.Where(u =>
        (u.Role == "Buyer" || u.Role == "Seller") && u.AdminAccountProfile == null);

    public Task<PagedResult<UserListItemDto>> GetUsersAsync(string? search, string? role, string? status, int page, int pageSize)
    {
        var query = Customers.AsNoTracking().Select(u => new UserListItemDto
        {
            Id = u.Id, Username = u.Username ?? "", Email = u.Email ?? "", Role = u.Role!,
            AvatarUrl = u.AvatarUrl, OrderCount = u.OrderTables.Count,
            ApprovalStatus = u.UserModerationUser == null ? "Pending" : u.UserModerationUser.ApprovalStatus,
            IsLocked = u.UserModerationUser != null && u.UserModerationUser.IsLocked,
            LockReason = u.UserModerationUser!.LockReason,
            RegisteredAt = u.UserModerationUser == null ? DateTime.MinValue : u.UserModerationUser.RegisteredAt
        });
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.Username.Contains(search) || u.Email.Contains(search));
        if (!string.IsNullOrEmpty(role)) query = query.Where(u => u.Role == role);
        if (status == "Locked") query = query.Where(u => u.IsLocked);
        else if (!string.IsNullOrEmpty(status)) query = query.Where(u => u.ApprovalStatus == status);
        return query.OrderByDescending(u => u.RegisteredAt).ThenByDescending(u => u.Id)
            .ToPagedResultAsync(page, pageSize);
    }

    public Task<UserDetailDto?> GetUserDetailAsync(int userId) =>
        Customers.AsNoTracking().AsSplitQuery().Where(u => u.Id == userId).Select(u => new UserDetailDto
        {
            Id = u.Id, Username = u.Username ?? "", Email = u.Email ?? "", Role = u.Role!,
            AvatarUrl = u.AvatarUrl, OrderCount = u.OrderTables.Count,
            StoreName = u.Stores.OrderBy(s => s.Id).Select(s => s.StoreName).FirstOrDefault(),
            SellerPositiveRate = u.Feedbacks.Where(f => f.TotalReviews > 0)
                .OrderByDescending(f => f.Id).Select(f => f.PositiveRate).FirstOrDefault(),
            ApprovalStatus = u.UserModerationUser == null ? "Pending" : u.UserModerationUser.ApprovalStatus,
            IsLocked = u.UserModerationUser != null && u.UserModerationUser.IsLocked,
            LockReason = u.UserModerationUser!.LockReason,
            RegisteredAt = u.UserModerationUser == null ? DateTime.MinValue : u.UserModerationUser.RegisteredAt,
            ModeratedAt = u.UserModerationUser!.ModeratedAt,
            ModeratedByName = u.UserModerationUser!.ModeratedByAdmin!.Username,
            Addresses = u.Addresses.OrderByDescending(a => a.IsDefault).Select(a => new AddressDto
            {
                FullName = a.FullName ?? "", Phone = a.Phone ?? "", Street = a.Street ?? "",
                City = a.City ?? "", Country = a.Country ?? "", IsDefault = a.IsDefault == true
            }).ToList(),
            RecentOrders = u.OrderTables.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id)
                .Take(5).Select(o => new OrderListItemDto
                {
                    Id = o.Id, OrderDate = o.OrderDate, TotalPrice = o.TotalPrice ?? 0, Status = o.Status ?? ""
                }).ToList()
        }).SingleOrDefaultAsync();

    public Task<User?> GetUserEntityAsync(int userId) => Customers.SingleOrDefaultAsync(u => u.Id == userId);

    public async Task<UserModeration> GetOrCreateModerationAsync(int userId) =>
        await db.UserModerations.SingleOrDefaultAsync(m => m.UserId == userId)
        ?? db.UserModerations.Add(new UserModeration
        {
            UserId = userId, ApprovalStatus = "Pending", RegisteredAt = DateTime.Now
        }).Entity;

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
