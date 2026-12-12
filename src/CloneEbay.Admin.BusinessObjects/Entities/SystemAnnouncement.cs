using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class SystemAnnouncement
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string ContentHtml { get; set; } = null!;

    public string TargetGroup { get; set; } = null!;

    public string? TargetEmail { get; set; }

    public int RecipientCount { get; set; }

    public int SentByAdminId { get; set; }

    public DateTime SentAt { get; set; }

    public virtual User SentByAdmin { get; set; } = null!;
}
