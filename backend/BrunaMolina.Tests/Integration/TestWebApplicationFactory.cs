using BrunaMolina.Domain.Entities;
using BrunaMolina.Infrastructure.Identity;
using BrunaMolina.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BrunaMolina.Tests.Integration;

/// <summary>
/// Test host that replaces the Npgsql DbContext with an InMemory one, so endpoint
/// integration tests can run without a real PostgreSQL instance.
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string AllowedOrigin = "https://www.example.test";

    // Um banco por fábrica. O nome precisa ser calculado UMA vez: se fosse gerado
    // dentro do lambda de AddDbContext, cada requisição veria um banco vazio diferente.
    private readonly string _databaseName = $"test-{Guid.NewGuid()}";

    /// <summary>Extra settings applied on top of the defaults (e.g. low rate limits).</summary>
    protected virtual IReadOnlyDictionary<string, string?> ExtraSettings { get; } =
        new Dictionary<string, string?>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var settings = new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = AllowedOrigin,
            ["RateLimiting:AuthPermitLimit"] = "1000",
            ["RateLimiting:EventsPermitLimit"] = "1000",
            ["Analytics:RetentionDays"] = "0",
        };
        foreach (var (key, value) in ExtraSettings)
        {
            settings[key] = value;
        }
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            // Desde o EF Core 9, cada AddDbContext registra também um
            // IDbContextOptionsConfiguration; sem removê-lo, a configuração do Npgsql
            // (que exige ConnectionStrings:Default) continuaria rodando.
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }

    public TestWebApplicationFactory()
    {
        // HTTPS para que o cookie de sessão (Secure) volte nas requisições seguintes.
        // (ConfigureClient não serve: a fábrica sobrescreve BaseAddress depois dele.)
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    public async Task<AdminUser> CreateUserAsync(string email, string password, params string[] roles)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        var user = new AdminUser { Email = email, UserName = email, DisplayName = "Teste", EmailConfirmed = true };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", created.Errors.Select(e => e.Description)));
        }

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
            await users.AddToRoleAsync(user, role);
        }
        return user;
    }

    public async Task SeedEventsAsync(params AnalyticsEvent[] events)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AnalyticsEvents.AddRange(events);
        await db.SaveChangesAsync();
    }

    public async Task<List<AnalyticsEvent>> GetEventsAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.AnalyticsEvents.AsNoTracking().ToListAsync();
    }
}
