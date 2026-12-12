namespace CloneEbay.Admin.BusinessObjects.DTOs;

public class DashboardSummaryDto
{
    public int TotalUsers { get; set; }
    public int PendingUsers { get; set; }
    public int LockedUsers { get; set; }
    public int TotalProducts { get; set; }
    public int HiddenOrRemovedProducts { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public int OpenDisputes { get; set; }
    public int PendingReturns { get; set; }
    public int LowReputationSellers { get; set; }

    public string Period { get; set; } = "month";
    public List<TimeSeriesPointDto> TimeSeries { get; set; } = new();
    public List<StatusBreakdownDto> OrderStatusBreakdown { get; set; } = new();
    public List<TopSellerDto> TopSellers { get; set; } = new();
    public List<TopProductDto> TopProducts { get; set; } = new();
    public List<DashboardWidgetResultDto> Widgets { get; set; } = new();
}

public class TimeSeriesPointDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
    public int NewUserCount { get; set; }
}

public class StatusBreakdownDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class TopSellerDto
{
    public int SellerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public decimal AverageRating { get; set; }
    public decimal PositiveRate { get; set; }
    public int TotalReviews { get; set; }
}

public class TopProductDto
{
    public int ProductId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int TotalSold { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class DashboardWidgetResultDto
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string BadgeColor { get; set; } = "primary";
    public string IconClass { get; set; } = "bi-graph-up";
    public string? ActionUrl { get; set; }
}
