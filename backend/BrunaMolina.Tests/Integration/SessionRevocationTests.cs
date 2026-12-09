using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using FluentAssertions;

namespace BrunaMolina.Tests.Integration;

/// <summary>Revalida a sessão em toda requisição, para o teste não depender do relógio.</summary>
public sealed class ImmediateRevalidationFactory : TestWebApplicationFactory
{
    protected override IReadOnlyDictionary<string, string?> ExtraSettings { get; } = new Dictionary<string, string?>
    {
        ["Cookie:RevalidationIntervalSeconds"] = "0",
    };
}

/// <summary>
/// Um cookie de sessão copiado (computador compartilhado, extensão maliciosa, backup do
/// navegador) não pode continuar valendo depois que a administradora clica em "Sair".
/// </summary>
public sealed class SessionRevocationTests : IClassFixture<ImmediateRevalidationFactory>
{
    private const string Password = "Senha-Forte-123!";
    private readonly ImmediateRevalidationFactory _factory;

    public SessionRevocationTests(ImmediateRevalidationFactory factory) => _factory = factory;

    [Fact]
    public async Task Logout_RevokesCopiesOfTheSessionCookie()
    {
        await _factory.CreateUserAsync("revoke@example.test", Password, "Admin");
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });

        var login = await client.PostFromSiteAsync("/api/auth/login", new { email = "revoke@example.test", password = Password });
        login.EnsureSuccessStatusCode();
        var stolenCookie = login.Headers.GetValues("Set-Cookie")
            .Single(c => c.StartsWith("__Host-bm_session=", StringComparison.Ordinal))
            .Split(';')[0];

        var beforeLogout = await SendWithCookieAsync(client, HttpMethod.Get, "/api/auth/me", stolenCookie);
        var logout = await SendWithCookieAsync(client, HttpMethod.Post, "/api/auth/logout", stolenCookie);
        var afterLogout = await SendWithCookieAsync(client, HttpMethod.Get, "/api/auth/me", stolenCookie);

        beforeLogout.StatusCode.Should().Be(HttpStatusCode.OK);
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static Task<HttpResponseMessage> SendWithCookieAsync(
        HttpClient client, HttpMethod method, string url, string cookie)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", cookie);
        if (method == HttpMethod.Post)
        {
            request.Headers.Add("Origin", TestWebApplicationFactory.AllowedOrigin);
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }
        return client.SendAsync(request);
    }
}
