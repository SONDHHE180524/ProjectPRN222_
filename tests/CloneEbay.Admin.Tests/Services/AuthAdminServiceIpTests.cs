using CloneEbay.Admin.Services.Implementations;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CloneEbay.Admin.Tests.Services;

public class AuthAdminServiceIpTests
{
    private static AuthAdminService CreateService()
    {
        var config = new ConfigurationManager();
        config["Security:InternalIpWhitelist:0"] = "192.168.0.0/16";
        config["Security:InternalIpWhitelist:1"] = "10.0.0.5";

        // IsInternalIp only uses IConfiguration, so the other dependencies are not needed.
        return new AuthAdminService(null!, null!, null!, config);
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    public void Loopback_Is_Internal(string ip)
    {
        Assert.True(CreateService().IsInternalIp(ip, null));
    }

    [Fact]
    public void Global_Cidr_Rule_Matches()
    {
        Assert.True(CreateService().IsInternalIp("192.168.12.34", null));
    }

    [Fact]
    public void Global_Exact_Ip_Rule_Matches()
    {
        Assert.True(CreateService().IsInternalIp("10.0.0.5", null));
    }

    [Fact]
    public void Account_Allowed_Ip_Matches()
    {
        Assert.True(CreateService().IsInternalIp("8.8.8.8", "8.8.4.4, 8.8.8.8"));
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("not-an-ip")]
    [InlineData("")]
    public void Unknown_Or_Invalid_Ip_Is_Blocked(string? ip)
    {
        Assert.False(CreateService().IsInternalIp(ip, null));
    }
}
