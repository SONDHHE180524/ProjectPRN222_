using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.DataAccess.Context;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CloneEbay.Admin.DataAccess.Repositories.Implementations;

public class AdminRepository : IAdminRepository
{
    private readonly CloneEbayDbContext _context;

    public AdminRepository(CloneEbayDbContext context)
    {
        _context = context;
    }

    public Task<User?> GetAdminByEmailAsync(string email) =>
        _context.Users
            .Include(u => u.AdminAccountProfile)
            .Include(u => u.UserModerationUser)
            .FirstOrDefaultAsync(u => u.Email == email && u.Role == "Admin");

    public Task<User?> GetAdminByIdAsync(int userId) =>
        _context.Users
            .Include(u => u.AdminAccountProfile)
            .Include(u => u.UserModerationUser)
            .FirstOrDefaultAsync(u => u.Id == userId && u.Role == "Admin");

    public Task<List<AdminAccountDto>> GetAllAdminsAsync() =>
        _context.Users
            .AsNoTracking()
            .Where(u => u.Role == "Admin")
            .Include(u => u.AdminAccountProfile)
            .Include(u => u.UserModerationUser)
            .OrderBy(u => u.Id)
            .Select(u => new AdminAccountDto
            {
                UserId = u.Id,
                Username = u.Username ?? string.Empty,
                Email = u.Email ?? string.Empty,
                AdminType = u.AdminAccountProfile != null ? u.AdminAccountProfile.AdminType : "Support",
                IsTwoFactorEnabled = u.AdminAccountProfile != null && u.AdminAccountProfile.IsTwoFactorEnabled,
                AllowedIps = u.AdminAccountProfile != null ? u.AdminAccountProfile.AllowedIps : null,
                LastLoginAt = u.AdminAccountProfile != null ? u.AdminAccountProfile.LastLoginAt : null,
                LastLoginIp = u.AdminAccountProfile != null ? u.AdminAccountProfile.LastLoginIp : null,
                IsLocked = u.UserModerationUser != null && u.UserModerationUser.IsLocked
            })
            .ToListAsync();

    public async Task UpdateAdminProfileAsync(AdminAccountProfile profile)
    {
        _context.AdminAccountProfiles.Update(profile);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateUserAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task<int> CreateAdminAsync(User user, AdminAccountProfile profile, UserModeration moderation)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        profile.UserId = user.Id;
        moderation.UserId = user.Id;
        _context.AdminAccountProfiles.Add(profile);
        _context.UserModerations.Add(moderation);
        await _context.SaveChangesAsync();
        return user.Id;
    }
}

public class AuditLogRepository : IAuditLogRepository
{
    private readonly CloneEbayDbContext _context;

    public AuditLogRepository(CloneEbayDbContext context)
    {
        _context = context;
    }

    public async Task AddLogAsync(SensitiveAuditLog log)
    {
        _context.SensitiveAuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public Task<PagedResult<SensitiveAuditLog>> GetLogsAsync(string? actionType, string? targetEntity, int page, int pageSize)
    {
        var query = _context.SensitiveAuditLogs
            .AsNoTracking()
            .Include(l => l.Admin)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(actionType))
            query = query.Where(l => l.ActionType == actionType);

        if (!string.IsNullOrWhiteSpace(targetEntity))
            query = query.Where(l => l.TargetEntity == targetEntity);

        return query
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .ToPagedResultAsync(page, pageSize);
    }
}
