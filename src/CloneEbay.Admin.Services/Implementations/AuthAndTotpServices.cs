using System.Net;
using System.Security.Cryptography;
using System.Text;
using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.BusinessObjects.Enums;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using CloneEbay.Admin.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using QRCoder;

namespace CloneEbay.Admin.Services.Implementations;

public class TotpService : ITotpService
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string GenerateSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        return ToBase32(bytes);
    }

    public bool VerifyCode(string base32Secret, string code)
    {
        if (string.IsNullOrWhiteSpace(base32Secret) || string.IsNullOrWhiteSpace(code))
            return false;

        var cleanCode = code.Trim().Replace(" ", "");
        if (cleanCode.Length != 6 || !int.TryParse(cleanCode, out _))
            return false;

        var secretBytes = FromBase32(base32Secret);
        if (secretBytes.Length == 0) return false;

        var currentStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        for (long offset = -1; offset <= 1; offset++)
        {
            if (ComputeTotp(secretBytes, currentStep + offset) == cleanCode)
                return true;
        }
        return false;
    }

    public string GenerateCurrentCode(string base32Secret)
    {
        var secretBytes = FromBase32(base32Secret);
        if (secretBytes.Length == 0) return "000000";
        var currentStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        return ComputeTotp(secretBytes, currentStep);
    }

    public string BuildOtpAuthUri(string email, string secret, string issuer = "CloneEbayAdmin")
    {
        var encodedIssuer = Uri.EscapeDataString(issuer);
        var encodedLabel = Uri.EscapeDataString($"{issuer}:{email}");
        return $"otpauth://totp/{encodedLabel}?secret={secret}&issuer={encodedIssuer}&digits=6&period=30";
    }

    public string GenerateQrCodeBase64(string otpAuthUri)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(otpAuthUri, QRCodeGenerator.ECCLevel.Q);
        var pngQr = new PngByteQRCode(data);
        var bytes = pngQr.GetGraphic(6);
        return Convert.ToBase64String(bytes);
    }

    private static string ComputeTotp(byte[] secret, long step)
    {
        var counterBytes = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(step));
        using var hmac = new HMACSHA1(secret);
        var hash = hmac.ComputeHash(counterBytes);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24)
                   | ((hash[offset + 1] & 0xFF) << 16)
                   | ((hash[offset + 2] & 0xFF) << 8)
                   | (hash[offset + 3] & 0xFF);
        return (binary % 1_000_000).ToString("D6");
    }

    private static string ToBase32(byte[] data)
    {
        var sb = new StringBuilder();
        int buffer = data[0], next = 1, bitsLeft = 8;
        while (bitsLeft > 0 || next < data.Length)
        {
            if (bitsLeft < 5)
            {
                if (next < data.Length)
                {
                    buffer = (buffer << 8) | data[next++];
                    bitsLeft += 8;
                }
                else
                {
                    int pad = 5 - bitsLeft;
                    buffer <<= pad;
                    bitsLeft += pad;
                }
            }
            int idx = 0x1F & (buffer >> (bitsLeft - 5));
            bitsLeft -= 5;
            sb.Append(Base32Alphabet[idx]);
        }
        return sb.ToString();
    }

    private static byte[] FromBase32(string input)
    {
        var clean = input.Trim().TrimEnd('=').ToUpperInvariant();
        if (clean.Length == 0) return Array.Empty<byte>();

        var output = new List<byte>();
        int buffer = 0, bitsLeft = 0;
        foreach (var c in clean)
        {
            int val = Base32Alphabet.IndexOf(c);
            if (val < 0) continue;
            buffer = (buffer << 5) | val;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                output.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                bitsLeft -= 8;
            }
        }
        return output.ToArray();
    }
}

public class AuthAdminService : IAuthAdminService
{
    private readonly IAdminRepository _adminRepo;
    private readonly IAuditLogService _auditLog;
    private readonly ITotpService _totp;
    private readonly IConfiguration _configuration;
    private readonly PasswordHasher<object> _hasher = new();

    public AuthAdminService(
        IAdminRepository adminRepo,
        IAuditLogService auditLog,
        ITotpService totp,
        IConfiguration configuration)
    {
        _adminRepo = adminRepo;
        _auditLog = auditLog;
        _totp = totp;
        _configuration = configuration;
    }

    public async Task<ServiceResult<AdminLoginResultDto>> ValidateLoginAsync(string email, string password, string? clientIp)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return ServiceResult<AdminLoginResultDto>.Fail("Vui lòng nhập đầy đủ email và mật khẩu.");

        var user = await _adminRepo.GetAdminByEmailAsync(email.Trim());
        if (user == null || string.IsNullOrEmpty(user.Password))
            return ServiceResult<AdminLoginResultDto>.Fail("Tài khoản quản trị không tồn tại hoặc không có quyền Admin.");

        if (user.UserModerationUser?.IsLocked == true)
            return ServiceResult<AdminLoginResultDto>.Fail("Tài khoản Admin này đã bị khóa.");

        var verify = _hasher.VerifyHashedPassword(null!, user.Password, password);
        if (verify == PasswordVerificationResult.Failed)
            return ServiceResult<AdminLoginResultDto>.Fail("Email hoặc mật khẩu không chính xác.");

        var profile = user.AdminAccountProfile;
        var adminType = profile?.AdminType ?? AdminRoleNames.Support;
        var is2FaEnabled = profile?.IsTwoFactorEnabled ?? false;
        var isInternal = IsInternalIp(clientIp, profile?.AllowedIps);

        if (!isInternal && !is2FaEnabled)
        {
            await _auditLog.LogSensitiveAsync(user.Id, "BLOCKED_EXTERNAL_LOGIN", "AdminAccountProfile", user.Id, clientIp,
                new { Reason = "External IP without 2FA enabled", ClientIp = clientIp });
            return ServiceResult<AdminLoginResultDto>.Fail(
                $"Từ chối truy cập từ IP ngoài nội bộ ({clientIp}). Tài khoản phải bật xác minh 2FA để đăng nhập từ xa.");
        }

        if (!is2FaEnabled && profile != null)
        {
            profile.LastLoginAt = DateTime.Now;
            profile.LastLoginIp = clientIp;
            await _adminRepo.UpdateAdminProfileAsync(profile);
            await _auditLog.LogSensitiveAsync(user.Id, "ADMIN_LOGIN", "User", user.Id, clientIp,
                new { Email = user.Email, AdminType = adminType, Method = "InternalIP" });
        }

        return ServiceResult<AdminLoginResultDto>.Ok(new AdminLoginResultDto
        {
            UserId = user.Id,
            Username = user.Username ?? email,
            Email = user.Email ?? email,
            AdminType = adminType,
            AvatarUrl = user.AvatarUrl,
            RequiresTwoFactor = is2FaEnabled,
            AllowedIps = profile?.AllowedIps
        });
    }

    public async Task<ServiceResult<AdminLoginResultDto>> VerifyTwoFactorAsync(int userId, string code, string? clientIp)
    {
        var user = await _adminRepo.GetAdminByIdAsync(userId);
        if (user?.AdminAccountProfile == null || string.IsNullOrWhiteSpace(user.AdminAccountProfile.TwoFactorSecret))
            return ServiceResult<AdminLoginResultDto>.Fail("Chưa thiết lập khóa 2FA cho tài khoản này.");

        if (!_totp.VerifyCode(user.AdminAccountProfile.TwoFactorSecret, code))
            return ServiceResult<AdminLoginResultDto>.Fail("Mã xác minh 2FA không đúng hoặc đã hết hạn.");

        user.AdminAccountProfile.LastLoginAt = DateTime.Now;
        user.AdminAccountProfile.LastLoginIp = clientIp;
        await _adminRepo.UpdateAdminProfileAsync(user.AdminAccountProfile);

        await _auditLog.LogSensitiveAsync(user.Id, "ADMIN_LOGIN_2FA", "User", user.Id, clientIp,
            new { Email = user.Email, AdminType = user.AdminAccountProfile.AdminType });

        return ServiceResult<AdminLoginResultDto>.Ok(new AdminLoginResultDto
        {
            UserId = user.Id,
            Username = user.Username ?? user.Email ?? "Admin",
            Email = user.Email ?? string.Empty,
            AdminType = user.AdminAccountProfile.AdminType,
            AvatarUrl = user.AvatarUrl,
            RequiresTwoFactor = false
        });
    }

    public async Task<TwoFactorSetupDto?> GetTwoFactorSetupAsync(int userId)
    {
        var user = await _adminRepo.GetAdminByIdAsync(userId);
        if (user?.AdminAccountProfile == null) return null;

        var secret = string.IsNullOrWhiteSpace(user.AdminAccountProfile.TwoFactorSecret)
            ? _totp.GenerateSecret()
            : user.AdminAccountProfile.TwoFactorSecret;

        var uri = _totp.BuildOtpAuthUri(user.Email ?? user.Username ?? "admin", secret);
        return new TwoFactorSetupDto
        {
            SecretKey = secret,
            OtpAuthUri = uri,
            QrCodeBase64 = _totp.GenerateQrCodeBase64(uri),
            IsEnabled = user.AdminAccountProfile.IsTwoFactorEnabled
        };
    }

    public async Task<ServiceResult> EnableTwoFactorAsync(int userId, string secret, string code, string? ipAddress)
    {
        if (!_totp.VerifyCode(secret, code))
            return ServiceResult.Fail("Mã OTP xác nhận không chính xác. Vui lòng thử lại.");

        var user = await _adminRepo.GetAdminByIdAsync(userId);
        if (user?.AdminAccountProfile == null)
            return ServiceResult.Fail("Không tìm thấy hồ sơ Admin.");

        user.AdminAccountProfile.TwoFactorSecret = secret;
        user.AdminAccountProfile.IsTwoFactorEnabled = true;
        await _adminRepo.UpdateAdminProfileAsync(user.AdminAccountProfile);

        await _auditLog.LogSensitiveAsync(userId, "ENABLE_2FA", "AdminAccountProfile", userId, ipAddress,
            new { user.Email, Enabled = true });

        return ServiceResult.Ok("Đã kích hoạt bảo mật 2 lớp (2FA) thành công.");
    }

    public async Task<ServiceResult> DisableTwoFactorAsync(int userId, string? ipAddress)
    {
        var user = await _adminRepo.GetAdminByIdAsync(userId);
        if (user?.AdminAccountProfile == null)
            return ServiceResult.Fail("Không tìm thấy hồ sơ Admin.");

        user.AdminAccountProfile.IsTwoFactorEnabled = false;
        await _adminRepo.UpdateAdminProfileAsync(user.AdminAccountProfile);

        await _auditLog.LogSensitiveAsync(userId, "DISABLE_2FA", "AdminAccountProfile", userId, ipAddress,
            new { user.Email, Enabled = false });

        return ServiceResult.Ok("Đã tắt xác minh 2FA.");
    }

    public bool IsInternalIp(string? remoteIp, string? accountAllowedIps)
    {
        if (string.IsNullOrWhiteSpace(remoteIp)) return false;

        var globalAllowed = _configuration.GetSection("Security:InternalIpWhitelist").Get<string[]>()
            ?? new[] { "127.0.0.1", "::1" };

        var allRules = globalAllowed.ToList();
        if (!string.IsNullOrWhiteSpace(accountAllowedIps))
            allRules.AddRange(accountAllowedIps.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        if (!IPAddress.TryParse(remoteIp, out var clientAddr)) return false;
        if (IPAddress.IsLoopback(clientAddr)) return true;
        if (clientAddr.IsIPv4MappedToIPv6) clientAddr = clientAddr.MapToIPv4();

        foreach (var rule in allRules)
        {
            if (rule.Contains('/'))
            {
                if (IsInCidrRange(clientAddr, rule)) return true;
            }
            else if (IPAddress.TryParse(rule, out var allowedAddr))
            {
                if (allowedAddr.IsIPv4MappedToIPv6) allowedAddr = allowedAddr.MapToIPv4();
                if (clientAddr.Equals(allowedAddr)) return true;
            }
        }
        return false;
    }

    private static bool IsInCidrRange(IPAddress address, string cidr)
    {
        var parts = cidr.Split('/');
        if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out var baseIp) || !int.TryParse(parts[1], out int prefixLen))
            return false;

        var addrBytes = address.GetAddressBytes();
        var baseBytes = baseIp.GetAddressBytes();
        if (addrBytes.Length != baseBytes.Length) return false;

        int fullBytes = prefixLen / 8;
        int remainingBits = prefixLen % 8;

        for (int i = 0; i < fullBytes; i++)
        {
            if (addrBytes[i] != baseBytes[i]) return false;
        }
        if (remainingBits > 0 && fullBytes < addrBytes.Length)
        {
            int mask = 0xFF << (8 - remainingBits);
            if ((addrBytes[fullBytes] & mask) != (baseBytes[fullBytes] & mask)) return false;
        }
        return true;
    }

    public Task<List<AdminAccountDto>> GetAllAdminsAsync() => _adminRepo.GetAllAdminsAsync();

    public async Task<ServiceResult> UpdateAdminRoleAsync(
        int actorAdminId, int targetAdminId, string newAdminType, string? allowedIps, string? ipAddress)
    {
        if (newAdminType is not (AdminRoleNames.SuperAdmin or AdminRoleNames.Monitor or AdminRoleNames.Support))
            return ServiceResult.Fail("Vai trò Admin không hợp lệ.");

        var target = await _adminRepo.GetAdminByIdAsync(targetAdminId);
        if (target?.AdminAccountProfile == null)
            return ServiceResult.Fail("Không tìm thấy tài khoản Admin.");

        var oldRole = target.AdminAccountProfile.AdminType;
        target.AdminAccountProfile.AdminType = newAdminType;
        target.AdminAccountProfile.AllowedIps = allowedIps;
        await _adminRepo.UpdateAdminProfileAsync(target.AdminAccountProfile);

        await _auditLog.LogSensitiveAsync(actorAdminId, "UPDATE_ADMIN_ROLE", "AdminAccountProfile", targetAdminId, ipAddress,
            new { TargetEmail = target.Email, OldRole = oldRole, NewRole = newAdminType, AllowedIps = allowedIps });

        return ServiceResult.Ok($"Đã cập nhật quyền cho {target.Email} thành {newAdminType}.");
    }

    public async Task<ServiceResult> CreateAdminAsync(
        int actorAdminId, string username, string email, string password, string adminType, string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return ServiceResult.Fail("Vui lòng nhập đầy đủ thông tin.");

        var existing = await _adminRepo.GetAdminByEmailAsync(email.Trim());
        if (existing != null)
            return ServiceResult.Fail("Email này đã tồn tại trong hệ thống Admin.");

        var newUser = new User
        {
            Username = username.Trim(),
            Email = email.Trim(),
            Password = _hasher.HashPassword(null!, password),
            Role = "Admin",
            AvatarUrl = $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(username.Trim())}&background=1B365D&color=fff"
        };

        var profile = new AdminAccountProfile
        {
            AdminType = adminType,
            TwoFactorSecret = _totp.GenerateSecret(),
            IsTwoFactorEnabled = false,
            AllowedIps = "127.0.0.1,::1"
        };

        var moderation = new UserModeration
        {
            ApprovalStatus = ApprovalStatuses.Approved,
            IsLocked = false,
            ModeratedByAdminId = actorAdminId,
            ModeratedAt = DateTime.Now,
            RegisteredAt = DateTime.Now
        };

        var id = await _adminRepo.CreateAdminAsync(newUser, profile, moderation);

        await _auditLog.LogSensitiveAsync(actorAdminId, "CREATE_ADMIN", "User", id, ipAddress,
            new { NewEmail = newUser.Email, AdminType = adminType });

        return ServiceResult.Ok($"Đã tạo tài khoản {adminType} mới: {email}");
    }
    public async Task<AdminProfileDto?> GetProfileAsync(int userId)
    {
        var user = await _adminRepo.GetAdminByIdAsync(userId);
        if (user?.AdminAccountProfile == null) return null;

        return new AdminProfileDto
        {
            UserId = user.Id,
            Username = user.Username ?? string.Empty,
            Email = user.Email ?? string.Empty,
            AvatarUrl = user.AvatarUrl,
            AdminType = user.AdminAccountProfile.AdminType,
            IsTwoFactorEnabled = user.AdminAccountProfile.IsTwoFactorEnabled,
            LastLoginAt = user.AdminAccountProfile.LastLoginAt,
            LastLoginIp = user.AdminAccountProfile.LastLoginIp
        };
    }

    public async Task<ServiceResult> UpdateProfileAsync(int userId, string username, string? avatarUrl, string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(username))
            return ServiceResult.Fail("Tên hiển thị không được để trống.");

        var user = await _adminRepo.GetAdminByIdAsync(userId);
        if (user == null)
            return ServiceResult.Fail("Không tìm thấy tài khoản Admin.");

        var oldUsername = user.Username;
        var oldAvatar = user.AvatarUrl;
        user.Username = username.Trim();
        user.AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim();
        await _adminRepo.UpdateUserAsync(user);

        await _auditLog.LogSensitiveAsync(userId, "UPDATE_ADMIN_PROFILE", "User", userId, ipAddress,
            new { OldUsername = oldUsername, NewUsername = user.Username, AvatarChanged = oldAvatar != user.AvatarUrl });

        return ServiceResult.Ok("Đã cập nhật hồ sơ cá nhân.");
    }

    public async Task<ServiceResult> ChangePasswordAsync(int userId, string currentPassword, string newPassword, string confirmPassword, string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            return ServiceResult.Fail("Vui lòng nhập đầy đủ mật khẩu hiện tại và mật khẩu mới.");
        if (newPassword.Length < 6)
            return ServiceResult.Fail("Mật khẩu mới phải có ít nhất 6 ký tự.");
        if (newPassword != confirmPassword)
            return ServiceResult.Fail("Xác nhận mật khẩu mới không khớp.");

        var user = await _adminRepo.GetAdminByIdAsync(userId);
        if (user == null || string.IsNullOrEmpty(user.Password))
            return ServiceResult.Fail("Không tìm thấy tài khoản Admin.");

        var verify = _hasher.VerifyHashedPassword(null!, user.Password, currentPassword);
        if (verify == PasswordVerificationResult.Failed)
            return ServiceResult.Fail("Mật khẩu hiện tại không chính xác.");

        user.Password = _hasher.HashPassword(null!, newPassword);
        await _adminRepo.UpdateUserAsync(user);

        await _auditLog.LogSensitiveAsync(userId, "CHANGE_ADMIN_PASSWORD", "User", userId, ipAddress,
            new { user.Email, Changed = true });

        return ServiceResult.Ok("Đổi mật khẩu thành công.");
    }
}
