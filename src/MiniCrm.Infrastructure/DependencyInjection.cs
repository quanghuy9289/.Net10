using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniCrm.Infrastructure.Interceptors;
using MiniCrm.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MiniCrm.Domain.Abstractions;

namespace MiniCrm.Infrastructure;
public static class DependencyInjection
{
    public static IServiceCollection AddMiniCrmInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditInterceptor>(); // singleton vì interceptor không giữ state, chỉ dùng để stamp các entity
        services.AddScoped<CustomerCommands>();
        services.TryAddScoped<ICustomerRepository, EfCustomerRepository>();

        var connectionString = configuration.GetConnectionString("MiniCrm")
            ?? throw new InvalidOperationException("Connection string 'MiniCrm' not found.");
        
        services.AddDbContext<MiniCrmDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null
            ));
            options.AddInterceptors(sp.GetRequiredService<AuditInterceptor>());
            
            if (sp.GetRequiredService<IHostEnvironment>().IsDevelopment())
            {
                options.EnableSensitiveDataLogging().EnableDetailedErrors();
            }
        });
        return services;
    }
}