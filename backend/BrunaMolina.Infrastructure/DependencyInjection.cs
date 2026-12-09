using BrunaMolina.Application;
using BrunaMolina.Application.Interfaces;
using BrunaMolina.Application.Services;
using BrunaMolina.Infrastructure.Analytics;
using BrunaMolina.Infrastructure.Identity;
using BrunaMolina.Infrastructure.Persistence;
using BrunaMolina.Infrastructure.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace BrunaMolina.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = PostgresConnectionString.Normalize(configuration.GetConnectionString("Default"));

        services.AddDbContext<AppDbContext>(options =>
        {
            // Checado aqui (e não antes) para que os testes, que trocam o DbContext por
            // um banco em memória, não precisem de uma conexão real.
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:Default não está definida. Configure a variável de ambiente " +
                    "ConnectionStrings__Default com a conexão do PostgreSQL.");
            }
            options.UseNpgsql(connectionString, npg =>
                npg.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
        });

        services
            .AddIdentity<AdminUser, IdentityRole<Guid>>(opts =>
            {
                opts.Password.RequiredLength = 12;
                opts.Password.RequireDigit = true;
                opts.Password.RequireUppercase = true;
                opts.Password.RequireLowercase = true;
                opts.Password.RequireNonAlphanumeric = true;
                // O login não usa o bloqueio por falhas do Identity (trancaria a conta para
                // qualquer IP); quem erra a senha é bloqueado por (conta, IP) na API —
                // ver LoginFailureTracker. Um LockoutEnd definido no banco continua valendo.
                opts.Lockout.AllowedForNewUsers = true;
                opts.Lockout.MaxFailedAccessAttempts = 5;
                opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                opts.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddErrorDescriber<PortugueseIdentityErrorDescriber>()
            .AddDefaultTokenProviders();

        // Chaves que cifram o cookie de sessão: persistidas no banco (o disco do
        // contêiner é apagado a cada deploy/reinício na Render).
        services
            .AddDataProtection()
            .SetApplicationName(configuration["DataProtection:ApplicationName"] ?? "BrunaMolina")
            .PersistKeysToDbContext<AppDbContext>();

        services.TryAddSingleton(TimeProvider.System);

        services
            .AddOptions<AnalyticsOptions>()
            .Bind(configuration.GetSection(AnalyticsOptions.SectionName))
            .PostConfigure(options =>
            {
                if (options.SiteHosts.Length == 0)
                {
                    options.SiteHosts = HostsFromAllowedOrigins(configuration);
                }
            });
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<AnalyticsOptions>>().Value);
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddHostedService<AnalyticsRetentionWorker>();

        services.AddMemoryCache();
        services
            .AddOptions<CloudflareWebAnalyticsOptions>()
            .Bind(configuration.GetSection(CloudflareWebAnalyticsOptions.SectionName));
        services.AddHttpClient<ICloudflareWebAnalytics, CloudflareWebAnalyticsClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        return services;
    }

    private static string[] HostsFromAllowedOrigins(IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        return origins
            .Select(o => Uri.TryCreate(o, UriKind.Absolute, out var uri) ? uri.Host : null)
            .Where(h => !string.IsNullOrEmpty(h))
            .Select(h => h!)
            .Append("localhost")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
