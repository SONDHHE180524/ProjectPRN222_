namespace CloneEbay.Admin.BusinessObjects.Enums;

public static class AdminRoleNames
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Monitor = "Monitor";
    public const string Support = "Support";
}

public static class ApprovalStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class ProductModerationStatuses
{
    public const string Active = "Active";
    public const string Hidden = "Hidden";
    public const string Removed = "Removed";
}

public static class DisputeStatuses
{
    public const string Open = "Open";
    public const string UnderReview = "Under Review";
    public const string Resolved = "Resolved";
}

public static class ReturnStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}
