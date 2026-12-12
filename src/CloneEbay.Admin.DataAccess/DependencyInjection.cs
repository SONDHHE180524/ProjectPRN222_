using CloneEbay.Admin.DataAccess.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CloneEbay.Admin.DataAccess;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var connStr = configuration.GetConnectionString("CloneEbayConnection")
            ?? throw new InvalidOperationException("Missing connection string 'CloneEbayConnection'.");

        services.AddDbContext<CloneEbayDbContext>(options =>
            options.UseSqlServer(connStr));

        // TODO (Cac thanh vien dang ky Repository cua module minh tai day):
        // services.AddScoped<IUserRepository, UserRepository>();

        return services;
    }
}
