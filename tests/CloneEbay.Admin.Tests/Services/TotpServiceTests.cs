using CloneEbay.Admin.Services.Implementations;
using Xunit;

namespace CloneEbay.Admin.Tests.Services;

public class TotpServiceTests
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private readonly TotpService _service = new();

    [Fact]
    public void GenerateSecret_Returns_Base32_String()
    {
        var secret = _service.GenerateSecret();

        Assert.Equal(32, secret.Length);
        Assert.All(secret, c => Assert.Contains(c, Base32Alphabet));
    }

    [Fact]
    public void Generated_Code_Is_Verified()
    {
        var secret = _service.GenerateSecret();
        var code = _service.GenerateCurrentCode(secret);

        Assert.Matches("^\\d{6}$", code);
        Assert.True(_service.VerifyCode(secret, code));
    }

    [Fact]
    public void Wrong_Code_And_Wrong_Secret_Are_Rejected()
    {
        var secret = _service.GenerateSecret();
        var code = _service.GenerateCurrentCode(secret);
        var otherSecret = _service.GenerateSecret();

        Assert.False(_service.VerifyCode(secret, "12345"));
        Assert.False(_service.VerifyCode(otherSecret, code));
        Assert.False(_service.VerifyCode(secret, "      "));
    }

    [Fact]
    public void OtpAuth_Uri_Contains_Secret_And_Parameters()
    {
        var secret = _service.GenerateSecret();

        var uri = _service.BuildOtpAuthUri("admin@cloneebay.local", secret);

        Assert.StartsWith("otpauth://totp/", uri);
        Assert.Contains(secret, uri);
        Assert.Contains("digits=6", uri);
        Assert.Contains("period=30", uri);
    }

    [Fact]
    public void Qr_Code_Is_Base64()
    {
        var secret = _service.GenerateSecret();
        var uri = _service.BuildOtpAuthUri("admin@cloneebay.local", secret);

        var qr = _service.GenerateQrCodeBase64(uri);

        Assert.False(string.IsNullOrWhiteSpace(qr));
        Convert.FromBase64String(qr);
    }
}
