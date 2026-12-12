using Microsoft.Extensions.DependencyInjection;

namespace CloneEbay.Admin.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddAdminServices(this IServiceCollection services)
    {
        // TODO (Cac thanh vien dang ky Service & Widget cua module minh tai day):
        // services.AddScoped<IUserModerationService, UserModerationService>();

        return services;
    }
}
