using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.BusinessObjects.Entities;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
using CloneEbay.Admin.Services.Interfaces;
using Microsoft.Extensions.Configuration;

namespace CloneEbay.Admin.Services.Implementations;

public class AesEncryptionService : IEncryptionService
{
    private readonly byte[] _key;

    public AesEncryptionService(IConfiguration configuration)
    {
        var secret = configuration["Security:AuditEncryptionKey"]
            ?? "CloneEbay-PRN222-Group3-Default-AES256-Secret-Key!";
        _key = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
    }

    public string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var combined = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, combined, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, combined, aes.IV.Length, cipherBytes.Length);
        return Convert.ToBase64String(combined);
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText)) return string.Empty;

        if (cipherText.StartsWith("SAMPLE_BASE64_ENC:", StringComparison.Ordinal))
        {
            var rawB64 = cipherText["SAMPLE_BASE64_ENC:".Length..];
            try
            {
                return "[Dữ liệu mẫu] " + Encoding.UTF8.GetString(Convert.FromBase64String(rawB64));
            }
            catch
            {
                return cipherText;
            }
        }

        try
        {
            var fullBytes = Convert.FromBase64String(cipherText);
            using var aes = Aes.Create();
            aes.Key = _key;

            var ivLength = aes.BlockSize / 8;
            if (fullBytes.Length <= ivLength) return "[Dữ liệu không hợp lệ]";

            var iv = new byte[ivLength];
            var cipherBytes = new byte[fullBytes.Length - ivLength];
            Buffer.BlockCopy(fullBytes, 0, iv, 0, ivLength);
            Buffer.BlockCopy(fullBytes, ivLength, cipherBytes, 0, cipherBytes.Length);
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return "[Không thể giải mã với khóa hiện tại]";
        }
    }
}

public class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _auditRepo;
    private readonly IEncryptionService _encryption;

    public AuditLogService(IAuditLogRepository auditRepo, IEncryptionService encryption)
    {
        _auditRepo = auditRepo;
        _encryption = encryption;
    }

    public async Task LogSensitiveAsync(
        int adminId, string actionType, string targetEntity, int? targetId, string? ipAddress, object payload)
    {
        var json = JsonSerializer.Serialize(new
        {
            TimestampUtc = DateTime.UtcNow,
            Action = actionType,
            Entity = targetEntity,
            TargetId = targetId,
            Data = payload
        });

        var encrypted = _encryption.Encrypt(json);

        var log = new SensitiveAuditLog
        {
            AdminId = adminId,
            ActionType = actionType,
            TargetEntity = targetEntity,
            TargetId = targetId,
            IpAddress = ipAddress ?? "unknown",
            EncryptedPayload = encrypted,
            CreatedAt = DateTime.Now
        };

        await _auditRepo.AddLogAsync(log);
    }

    public async Task<PagedResult<AuditLogViewDto>> GetDecryptedLogsAsync(
        string? actionType, string? targetEntity, int page, int pageSize)
    {
        var paged = await _auditRepo.GetLogsAsync(actionType, targetEntity, page, pageSize);
        return new PagedResult<AuditLogViewDto>
        {
            TotalCount = paged.TotalCount,
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            Items = paged.Items.Select(l => new AuditLogViewDto
            {
                Id = l.Id,
                AdminUsername = l.Admin.Username ?? $"Admin #{l.AdminId}",
                ActionType = l.ActionType,
                TargetEntity = l.TargetEntity,
                TargetId = l.TargetId,
                IpAddress = l.IpAddress,
                EncryptedRaw = l.EncryptedPayload,
                DecryptedPayload = _encryption.Decrypt(l.EncryptedPayload),
                CreatedAt = l.CreatedAt
            }).ToList()
        };
    }
}
