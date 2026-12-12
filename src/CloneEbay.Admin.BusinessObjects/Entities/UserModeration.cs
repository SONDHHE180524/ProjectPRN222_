using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class UserModeration
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string ApprovalStatus { get; set; } = null!;

    public bool IsLocked { get; set; }

    public string? LockReason { get; set; }

    public int? ModeratedByAdminId { get; set; }

    public DateTime? ModeratedAt { get; set; }

    public DateTime RegisteredAt { get; set; }

    public virtual User? ModeratedByAdmin { get; set; }

    public virtual User User { get; set; } = null!;
}
