using System.Transactions;
using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using CloneEbay.Admin.Services.Interfaces;

namespace CloneEbay.Admin.Services.Implementations;

public sealed class ProductModerationService(IProductRepository products, IAuditLogService audit) : IProductModerationService
{
    public Task<PagedResult<ProductListItemDto>> GetProductsAsync(string? search, int? categoryId,
        string? moderationStatus, bool? isAuction, int page, int pageSize) =>
        products.GetProductsAsync(search?.Trim(), categoryId, moderationStatus, isAuction,
            Math.Clamp(page, 1, 20000000), Math.Clamp(pageSize, 1, 100));

    public Task<Product?> GetProductDetailAsync(int productId) => products.GetProductDetailAsync(productId);
    public Task<List<CategoryDto>> GetCategoriesAsync() => products.GetCategoriesAsync();

    public async Task<ServiceResult> ModerateProductAsync(int adminId, int productId, string newStatus,
        string? reason, string? ipAddress)
    {
        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        if (adminId <= 0 || await products.GetProductDetailAsync(productId) == null)
            return ServiceResult.Fail("Không tìm thấy sản phẩm.");
        var record = await products.GetOrCreateModerationAsync(productId);
        var previous = new { record.ModerationStatus, record.ViolationReason };
        var message = (record.ModerationStatus, newStatus) switch
        {
            ("Active", "Hidden") => "Đã ẩn sản phẩm.",
            ("Active" or "Hidden", "Removed") => "Đã xóa sản phẩm. Có thể khôi phục từ danh sách đã xóa.",
            ("Hidden" or "Removed", "Active") => "Đã khôi phục sản phẩm.",
            _ => null
        };
        if (message == null) return ServiceResult.Fail("Trạng thái sản phẩm không cho phép thao tác này.");
        reason = newStatus == "Active" ? null : reason?.Trim();
        if (newStatus != "Active" && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
            return ServiceResult.Fail("Nhập lý do vi phạm từ 1 đến 500 ký tự.");
        record.ModerationStatus = newStatus;
        record.ViolationReason = reason;
        record.ModeratedByAdminId = adminId;
        record.ModeratedAt = DateTime.Now;
        await products.SaveChangesAsync();
        await audit.LogSensitiveAsync(adminId, "MODERATE_PRODUCT", "Product", productId, ipAddress,
            new { previous, newStatus, reason });
        transaction.Complete();
        return ServiceResult.Ok(message);
    }

    public Task<ServiceResult> AddCategoryAsync(int adminId, string name, string? ipAddress)
        => SaveCategoryAsync(adminId, null, name, ipAddress);
    public Task<ServiceResult> RenameCategoryAsync(int adminId, int categoryId, string name, string? ipAddress)
        => SaveCategoryAsync(adminId, categoryId, name, ipAddress);

    private async Task<ServiceResult> SaveCategoryAsync(int adminId, int? id, string name, string? ip)
    {
        if (adminId <= 0 || string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            return ServiceResult.Fail("Tên danh mục phải có từ 1 đến 100 ký tự.");
        name = name.Trim();
        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        var category = id.HasValue ? await products.GetCategoryByIdAsync(id.Value) : new Category();
        if (category == null) return ServiceResult.Fail("Danh mục không tồn tại.");
        if (await products.CategoryNameExistsAsync(name, category.Id))
            return ServiceResult.Fail("Tên danh mục đã tồn tại.");
        var oldName = category.Name;
        category.Name = name;
        if (!id.HasValue) await products.AddCategoryAsync(category);
        await products.SaveChangesAsync();
        await audit.LogSensitiveAsync(adminId, id.HasValue ? "RENAME_CATEGORY" : "ADD_CATEGORY",
            "Category", category.Id, ip, new { oldName, name });
        transaction.Complete();
        return ServiceResult.Ok(id.HasValue ? "Đã đổi tên danh mục." : "Đã thêm danh mục.");
    }

    public async Task<ServiceResult> DeleteCategoryAsync(int adminId, int categoryId, string? ipAddress)
    {
        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        var category = await products.GetCategoryByIdAsync(categoryId);
        if (adminId <= 0 || category == null) return ServiceResult.Fail("Danh mục không tồn tại.");
        if (await products.CategoryInUseAsync(categoryId))
            return ServiceResult.Fail("Không thể xóa danh mục còn sản phẩm, kể cả sản phẩm đã ẩn hoặc xóa mềm.");
        await products.DeleteCategoryAsync(category);
        await products.SaveChangesAsync();
        await audit.LogSensitiveAsync(adminId, "DELETE_CATEGORY", "Category", categoryId, ipAddress, new { category.Name });
        transaction.Complete();
        return ServiceResult.Ok("Đã xóa danh mục.");
    }
}
