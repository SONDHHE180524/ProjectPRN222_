namespace CloneEbay.Admin.BusinessObjects.DTOs;

public class AdminLoginResultDto
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AdminType { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public bool RequiresTwoFactor { get; set; }
    public string? AllowedIps { get; set; }
}

public class AdminAccountDto
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AdminType { get; set; } = string.Empty;
    public bool IsTwoFactorEnabled { get; set; }
    public string? AllowedIps { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? LastLoginIp { get; set; }
    public bool IsLocked { get; set; }
}

public class TwoFactorSetupDto
{
    public string SecretKey { get; set; } = string.Empty;
    public string OtpAuthUri { get; set; } = string.Empty;
    public string QrCodeBase64 { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}

public class AdminProfileDto
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string AdminType { get; set; } = string.Empty;
    public bool IsTwoFactorEnabled { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? LastLoginIp { get; set; }
}
