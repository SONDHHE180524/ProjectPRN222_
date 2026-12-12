namespace CloneEbay.Admin.BusinessObjects.DTOs;

public class UserListItemDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string ApprovalStatus { get; set; } = "Approved";
    public bool IsLocked { get; set; }
    public string? LockReason { get; set; }
    public DateTime RegisteredAt { get; set; }
    public int OrderCount { get; set; }
}

public class UserDetailDto : UserListItemDto
{
    public DateTime? ModeratedAt { get; set; }
    public string? ModeratedByName { get; set; }
    public string? StoreName { get; set; }
    public decimal? SellerPositiveRate { get; set; }
    public List<AddressDto> Addresses { get; set; } = new();
    public List<OrderListItemDto> RecentOrders { get; set; } = new();
}

public class AddressDto
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public class ProductListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Images { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public int SellerId { get; set; }
    public bool IsAuction { get; set; }
    public DateTime? AuctionEndTime { get; set; }
    public int StockQuantity { get; set; }
    public string ModerationStatus { get; set; } = "Active";
    public string? ViolationReason { get; set; }
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ProductCount { get; set; }
}

public class OrderListItemDto
{
    public int Id { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerEmail { get; set; } = string.Empty;
    public DateTime? OrderDate { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string ShippingStatus { get; set; } = string.Empty;
    public string? TrackingNumber { get; set; }
}

public class OrderDetailDto : OrderListItemDto
{
    public string ShippingAddress { get; set; } = string.Empty;
    public string? Carrier { get; set; }
    public DateTime? EstimatedArrival { get; set; }
    public DateTime? PaidAt { get; set; }
    public List<OrderItemDetailDto> Items { get; set; } = new();
    public List<DisputeListItemDto> Disputes { get; set; } = new();
    public List<ReturnRequestItemDto> ReturnRequests { get; set; } = new();
}

public class OrderItemDetailDto
{
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class DisputeListItemDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public decimal OrderTotal { get; set; }
    public string RaisedByName { get; set; } = string.Empty;
    public string RaisedByEmail { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Resolution { get; set; }
    public int? AssignedAdminId { get; set; }
    public string? AssignedAdminName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? AdminNotes { get; set; }
}

public class DisputeDetailDto : DisputeListItemDto
{
    public string OrderStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public List<OrderItemDetailDto> OrderItems { get; set; } = new();
    public List<DisputeMessageDto> RelatedMessages { get; set; } = new();
}

public class DisputeMessageDto
{
    public string SenderName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime? Timestamp { get; set; }
}

public class ReturnRequestItemDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public decimal OrderTotal { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerEmail { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
}

public class ReviewListItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string ReviewerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public bool IsHidden { get; set; }
    public string? ModerationNote { get; set; }
}

public class SellerFeedbackDto
{
    public int SellerId { get; set; }
    public string SellerUsername { get; set; } = string.Empty;
    public string SellerEmail { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public decimal PositiveRate { get; set; }
    public bool IsLowReputation => PositiveRate < 70m && TotalReviews > 0;
}

public class AuditLogViewDto
{
    public int Id { get; set; }
    public string AdminUsername { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string TargetEntity { get; set; } = string.Empty;
    public int? TargetId { get; set; }
    public string? IpAddress { get; set; }
    public string EncryptedRaw { get; set; } = string.Empty;
    public string DecryptedPayload { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class SystemAnnouncementViewDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ContentHtml { get; set; } = string.Empty;
    public string TargetGroup { get; set; } = string.Empty;
    public string? TargetEmail { get; set; }
    public int RecipientCount { get; set; }
    public string SentByName { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
