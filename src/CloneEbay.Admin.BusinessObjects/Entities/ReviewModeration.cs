using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class ReviewModeration
{
    public int Id { get; set; }

    public int ReviewId { get; set; }

    public bool IsHidden { get; set; }

    public string? ModerationNote { get; set; }

    public int? ModeratedByAdminId { get; set; }

    public DateTime? ModeratedAt { get; set; }

    public virtual User? ModeratedByAdmin { get; set; }

    public virtual Review Review { get; set; } = null!;
}
