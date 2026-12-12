using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class ProductModeration
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public string ModerationStatus { get; set; } = null!;

    public string? ViolationReason { get; set; }

    public int? ModeratedByAdminId { get; set; }

    public DateTime? ModeratedAt { get; set; }

    public virtual User? ModeratedByAdmin { get; set; }

    public virtual Product Product { get; set; } = null!;
}
