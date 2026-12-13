using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.DataAccess.Context;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CloneEbay.Admin.DataAccess.Repositories.Implementations;

public sealed class ProductRepository(CloneEbayDbContext db) : IProductRepository
{
    public Task<PagedResult<ProductListItemDto>> GetProductsAsync(string? search, int? categoryId,
        string? moderationStatus, bool? isAuction, int page, int pageSize)
    {
        var query = db.Products.AsNoTracking().Select(p => new ProductListItemDto
        {
            Id = p.Id, Title = p.Title ?? "", Price = p.Price ?? 0, Images = p.Images,
            CategoryId = p.CategoryId, CategoryName = p.Category!.Name ?? "Chưa phân loại",
            SellerId = p.SellerId ?? 0, SellerName = p.Seller!.Username ?? "",
            IsAuction = p.IsAuction == true, AuctionEndTime = p.AuctionEndTime,
            StockQuantity = p.Inventories.Sum(i => i.Quantity) ?? 0,
            ModerationStatus = p.ProductModeration == null ? "Active" : p.ProductModeration.ModerationStatus,
            ViolationReason = p.ProductModeration!.ViolationReason
        });
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title.Contains(search) || p.SellerName.Contains(search));
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId);
        if (isAuction.HasValue) query = query.Where(p => p.IsAuction == isAuction);
        if (!string.IsNullOrEmpty(moderationStatus)) query = query.Where(p => p.ModerationStatus == moderationStatus);
        return query.OrderByDescending(p => p.Id).ToPagedResultAsync(page, pageSize);
    }

    public Task<Product?> GetProductDetailAsync(int productId) => db.Products
        .Include(p => p.Seller).Include(p => p.Category).Include(p => p.Inventories)
        .Include(p => p.ProductModeration).ThenInclude(m => m!.ModeratedByAdmin)
        .SingleOrDefaultAsync(p => p.Id == productId);

    public async Task<ProductModeration> GetOrCreateModerationAsync(int productId) =>
        await db.ProductModerations.SingleOrDefaultAsync(m => m.ProductId == productId)
        ?? db.ProductModerations.Add(new ProductModeration { ProductId = productId, ModerationStatus = "Active" }).Entity;

    public Task<List<CategoryDto>> GetCategoriesAsync() => db.Categories.OrderBy(c => c.Name)
        .Select(c => new CategoryDto { Id = c.Id, Name = c.Name ?? "", ProductCount = c.Products.Count })
        .ToListAsync();

    public Task<Category?> GetCategoryByIdAsync(int id) => db.Categories.SingleOrDefaultAsync(c => c.Id == id);
    public Task<bool> CategoryNameExistsAsync(string name, int exceptId) =>
        db.Categories.AnyAsync(c => c.Id != exceptId && c.Name!.Trim().ToUpper() == name.ToUpper());
    public Task<bool> CategoryInUseAsync(int id) => db.Products.AnyAsync(p => p.CategoryId == id);
    public Task AddCategoryAsync(Category category)
    {
        db.Categories.Add(category);
        return Task.CompletedTask;
    }
    public Task DeleteCategoryAsync(Category category)
    {
        db.Categories.Remove(category);
        return Task.CompletedTask;
    }
    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
