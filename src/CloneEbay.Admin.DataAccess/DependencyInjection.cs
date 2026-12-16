using CloneEbay.Admin.DataAccess.Context;
using CloneEbay.Admin.DataAccess.Repositories.Implementations;
using CloneEbay.Admin.DataAccess.Repositories.Interfaces;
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
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();

        // TV1 (Auth/Security): admin repository + audit log repository (audit log needed by auth flow)
        services.AddScoped<IAdminRepository, AdminRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // TV3 (Orders/Disputes/Returns)
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IDisputeRepository, DisputeRepository>();
        services.AddScoped<IReturnRepository, ReturnRepository>();

        return services;
    }
}
