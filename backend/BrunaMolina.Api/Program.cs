using System.Text;
using System.Threading.RateLimiting;
using BrunaMolina.Api.Configuration;
using BrunaMolina.Api.Middleware;
using BrunaMolina.Api.Security;
using BrunaMolina.Infrastructure;
using BrunaMolina.Infrastructure.Identity;
using BrunaMolina.Infrastructure.Persistence;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    // A API só recebe JSON pequeno; o limite padrão do Kestrel é ~30 MB.
    options.Limits.MaxRequestBodySize = 64 * 1024;
    // Os cabeçalhos de localização do Cloudflare podem trazer cidades com acento (UTF-8);
    // por padrão o Kestrel rejeitaria a requisição inteira.
    options.RequestHeaderEncodingSelector = name =>
        name.StartsWith("CF-", StringComparison.OrdinalIgnoreCase) ? Encoding.UTF8 : null;
});

// --- Services ---------------------------------------------------------------

builder.Services.AddControllers();
builder.Services.AddProblemDetails();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(opts =>
    {
        opts.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Bruna Molina API",
            Version = "v1",
            Description = "API do site e painel administrativo da Dra. Bruna Molina.",
        });
    });
}

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.Configure<ReverseProxyOptions>(builder.Configuration.GetSection(ReverseProxyOptions.SectionName));
builder.Services.Configure<RateLimitingOptions>(builder.Configuration.GetSection(RateLimitingOptions.SectionName));
builder.Services.AddSingleton<AllowedOrigins>();
builder.Services.AddSingleton<LoginFailureTracker>();

// Render (e o Cloudflare, quando usado) ficam na frente da API: sem isto o app não
// sabe que a requisição original era HTTPS nem qual é o IP do cliente.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// CORS: só as origens configuradas (nunca "*"), só o que a SPA usa.
builder.Services.AddCors();
builder.Services.AddOptions<CorsOptions>().Configure<AllowedOrigins>((options, origins) =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (origins.All.Count == 0)
        {
            return; // sem origens configuradas, nenhuma requisição cross-origin é aceita
        }
        policy.WithOrigins(origins.All.ToArray())
              .WithMethods("GET", "POST")
              .WithHeaders("Content-Type")
              .AllowCredentials()
              .SetPreflightMaxAge(TimeSpan.FromHours(1));
    });
});

// Sessão: o cookie de aplicação do próprio Identity (o mesmo esquema que autentica
// as requisições). Antes, o login gravava um cookie de outro esquema que nunca era
// lido, e todo acesso ao painel após o login respondia 401.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = builder.Configuration["Cookie:Name"] ?? "__Host-bm_session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.Path = "/";
    options.ExpireTimeSpan = TimeSpan.FromHours(builder.Configuration.GetValue("Cookie:SlidingExpirationHours", 2.0));
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Revalida a sessão no banco (logout, senha trocada, usuário removido/bloqueado, papéis)
// a cada minuto: é o prazo máximo em que um cookie revogado ainda é aceito.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval =
    TimeSpan.FromSeconds(Math.Max(0, builder.Configuration.GetValue("Cookie:RevalidationIntervalSeconds", 60))));

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthorizationPolicies.Admin, policy => policy.RequireAuthenticatedUser().RequireRole(AppRoles.Admin));

// Limites POR IP (antes era um único balde global: 10 tentativas de qualquer pessoa
// bastavam para bloquear o login da administradora). O IP fica só em memória.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, _) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await ProblemResponses.WriteAsync(
            context.HttpContext,
            StatusCodes.Status429TooManyRequests,
            "Muitas requisições",
            "Aguarde um minuto e tente novamente.");
    };
    options.AddPolicy(RateLimitPolicies.Auth, http =>
    {
        var settings = http.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
        return RateLimitPartition.GetFixedWindowLimiter(
            "auth|" + ClientRequestInfo.GetClientIp(http),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, settings.AuthPermitLimit),
                Window = TimeSpan.FromSeconds(Math.Max(1, settings.AuthWindowSeconds)),
                QueueLimit = 0,
            });
    });
    options.AddPolicy(RateLimitPolicies.Events, http =>
    {
        var settings = http.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
        return RateLimitPartition.GetFixedWindowLimiter(
            "events|" + ClientRequestInfo.GetClientIp(http),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, settings.EventsPermitLimit),
                Window = TimeSpan.FromSeconds(Math.Max(1, settings.EventsWindowSeconds)),
                QueueLimit = 0,
            });
    });
});

var app = builder.Build();

// --- Pipeline ---------------------------------------------------------------

if (app.Services.GetRequiredService<IOptions<ReverseProxyOptions>>().Value.Enabled)
{
    app.UseForwardedHeaders();
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<CloudflareOriginMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseMiddleware<OriginCheckMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// --- Startup tasks ----------------------------------------------------------

// Sem try/catch de propósito: se o banco não puder ser migrado, a API não sobe (o
// deploy falha visivelmente) em vez de rodar sem tabelas.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

    await AdminSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, app.Logger);
}

app.Run();

public partial class Program;
