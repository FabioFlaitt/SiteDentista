using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace BrunaMolina.Tests.Integration;

public sealed class AuthFlowTests : IClassFixture<TestWebApplicationFactory>
{
    private const string Password = "Senha-Forte-123!";
    private readonly TestWebApplicationFactory _factory;

    public AuthFlowTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_ThenMe_ReturnsTheSignedInUserWithRoles()
    {
        await _factory.CreateUserAsync("admin1@example.test", Password, "Admin");
        using var client = await _factory.CreateLoggedInClientAsync("admin1@example.test", Password);

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("email").GetString().Should().Be("admin1@example.test");
        body.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).Should().Contain("Admin");
    }

    [Fact]
    public async Task Me_Returns401_WithoutSession()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminEndpoint_Returns403_ForAuthenticatedUserWithoutAdminRole()
    {
        await _factory.CreateUserAsync("viewer@example.test", Password);
        using var client = await _factory.CreateLoggedInClientAsync("viewer@example.test", Password);

        var response = await client.GetAsync("/api/admin/analytics/overview?from=2026-01-01&to=2026-01-31");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminEndpoint_Returns200_ForAdmin_AndIsNeverCached()
    {
        await _factory.CreateUserAsync("admin2@example.test", Password, "Admin");
        using var client = await _factory.CreateLoggedInClientAsync("admin2@example.test", Password);

        var response = await client.GetAsync("/api/admin/analytics/overview?from=2026-01-01&to=2026-01-31");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        response.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
    }

    [Fact]
    public async Task Login_FromForeignOrigin_IsRejected()
    {
        await _factory.CreateUserAsync("admin3@example.test", Password, "Admin");
        using var client = _factory.CreateClient();

        var response = await client.PostFromSiteAsync(
            "/api/auth/login",
            new { email = "admin3@example.test", password = Password },
            origin: "https://evil.example");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401_WithGenericMessage()
    {
        await _factory.CreateUserAsync("admin4@example.test", Password, "Admin");
        using var client = _factory.CreateClient();

        var wrong = await client.PostFromSiteAsync(
            "/api/auth/login", new { email = "admin4@example.test", password = "Errada-123456!" });
        var unknown = await client.PostFromSiteAsync(
            "/api/auth/login", new { email = "ninguem@example.test", password = "Errada-123456!" });

        wrong.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        unknown.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await wrong.Content.ReadAsStringAsync()).Should().Be(await unknown.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        await _factory.CreateUserAsync("admin5@example.test", Password, "Admin");
        using var client = await _factory.CreateLoggedInClientAsync("admin5@example.test", Password);

        var logout = await client.PostFromSiteAsync("/api/auth/logout", new { });
        var me = await client.GetAsync("/api/auth/me");

        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ChangePassword_RequiresTheCurrentPassword()
    {
        await _factory.CreateUserAsync("admin6@example.test", Password, "Admin");
        using var client = await _factory.CreateLoggedInClientAsync("admin6@example.test", Password);

        var response = await client.PostFromSiteAsync(
            "/api/auth/change-password",
            new { currentPassword = "Nao-E-Essa-123!", newPassword = "Nova-Senha-Forte-456!" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangePassword_ReplacesThePassword()
    {
        await _factory.CreateUserAsync("admin7@example.test", Password, "Admin");
        using var client = await _factory.CreateLoggedInClientAsync("admin7@example.test", Password);

        var change = await client.PostFromSiteAsync(
            "/api/auth/change-password",
            new { currentPassword = Password, newPassword = "Nova-Senha-Forte-456!" });
        using var fresh = _factory.CreateClient();
        var oldLogin = await fresh.PostFromSiteAsync(
            "/api/auth/login", new { email = "admin7@example.test", password = Password });
        var newLogin = await fresh.PostFromSiteAsync(
            "/api/auth/login", new { email = "admin7@example.test", password = "Nova-Senha-Forte-456!" });

        change.StatusCode.Should().Be(HttpStatusCode.NoContent);
        oldLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        newLogin.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RepeatedWrongPasswords_BlockOnlyTheOffendingIp_NotTheAccount()
    {
        await _factory.CreateUserAsync("admin8@example.test", Password, "Admin");
        using var client = _factory.CreateClient();

        for (var i = 0; i < 6; i++)
        {
            await LoginFromIpAsync(client, "203.0.113.10", "admin8@example.test", "Errada-123456!");
        }
        var attackerWithRightPassword = await LoginFromIpAsync(client, "203.0.113.10", "admin8@example.test", Password);
        var admin = await LoginFromIpAsync(client, "198.51.100.20", "admin8@example.test", Password);

        attackerWithRightPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        admin.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> LoginFromIpAsync(HttpClient client, string ip, string email, string password)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email, password }),
        };
        request.Headers.Add("Origin", TestWebApplicationFactory.AllowedOrigin);
        request.Headers.Add("X-Forwarded-For", ip);
        return client.SendAsync(request);
    }
}
