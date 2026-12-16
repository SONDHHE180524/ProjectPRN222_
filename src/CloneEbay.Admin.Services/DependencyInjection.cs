using CloneEbay.Admin.Services.Implementations;
using CloneEbay.Admin.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace CloneEbay.Admin.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddAdminServices(this IServiceCollection services)
    {
        // TODO (Cac thanh vien dang ky Service & Widget cua module minh tai day):
        services.AddScoped<IUserModerationService, UserModerationService>();
        services.AddScoped<IProductModerationService, ProductModerationService>();

        // TV1 (Auth/Security): 2FA/TOTP + Admin auth
        services.AddSingleton<ITotpService, TotpService>();
        services.AddScoped<IAuthAdminService, AuthAdminService>();

        // Auth flow ghi audit log; dang ky service toi thieu de phu thuoc IAuditLogService duoc resolve.
        // (TV5 se mo rong Encryption/Audit/Email module theo ke hoach.)
        services.AddSingleton<IEncryptionService, AesEncryptionService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        // TV3 (Orders/Disputes/Returns)
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IDisputeService, DisputeService>();
        services.AddScoped<IReturnRequestService, ReturnRequestService>();

        return services;
    }
}
