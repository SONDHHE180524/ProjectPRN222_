using System;
using System.Collections.Generic;

namespace CloneEbay.Admin.BusinessObjects.Entities;

public partial class AdminAccountProfile
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string AdminType { get; set; } = null!;

    public string? TwoFactorSecret { get; set; }

    public bool IsTwoFactorEnabled { get; set; }

    public string? AllowedIps { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public string? LastLoginIp { get; set; }

    public virtual User User { get; set; } = null!;
}
