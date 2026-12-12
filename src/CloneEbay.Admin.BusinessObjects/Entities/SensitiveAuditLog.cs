using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class SensitiveAuditLog
{
    public int Id { get; set; }

    public int AdminId { get; set; }

    public string ActionType { get; set; } = null!;

    public string TargetEntity { get; set; } = null!;

    public int? TargetId { get; set; }

    public string? IpAddress { get; set; }

    public string EncryptedPayload { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual User Admin { get; set; } = null!;
}
