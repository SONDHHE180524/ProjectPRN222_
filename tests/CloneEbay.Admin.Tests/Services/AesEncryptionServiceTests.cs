using CloneEbay.Admin.Services.Implementations;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CloneEbay.Admin.Tests.Services;

public class AesEncryptionServiceTests
{
    private static AesEncryptionService CreateService()
    {
        var config = new ConfigurationManager();
        config["Security:AuditEncryptionKey"] = "UnitTest-AES-Key-123456";
        return new AesEncryptionService(config);
    }

    [Fact]
    public void Encrypt_Then_Decrypt_Returns_Original_Text()
    {
        var service = CreateService();
        const string plain = "admin|LOGIN|Sensitive payload 123";

        var cipher = service.Encrypt(plain);
        var result = service.Decrypt(cipher);

        Assert.Equal(plain, result);
    }

    [Fact]
    public void Encrypt_Produces_Base64_And_Is_Not_Plaintext()
    {
        var service = CreateService();
        const string plain = "secret";

        var cipher = service.Encrypt(plain);

        Assert.NotEqual(plain, cipher);
        Assert.NotEmpty(Convert.FromBase64String(cipher));
    }

    [Fact]
    public void Sample_Prefix_Is_Decrypted_Without_Key()
    {
        var service = CreateService();
        var sample = "SAMPLE_BASE64_ENC:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("sample payload"));

        var result = service.Decrypt(sample);

        Assert.Contains("sample payload", result);
    }

    [Fact]
    public void Empty_Cipher_Returns_Empty_String()
    {
        var service = CreateService();

        Assert.Equal(string.Empty, service.Decrypt(string.Empty));
    }
}
