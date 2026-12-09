using System.Net;
using BrunaMolina.Application.DTOs;
using FluentAssertions;

namespace BrunaMolina.Tests.Integration;

public sealed class AdminAuthorizationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AdminAuthorizationTests(TestWebApplicationFactory factory) => _factory = factory;

    [Theory]
    [InlineData("/api/admin/analytics/overview?from=2026-01-01&to=2026-01-31")]
    [InlineData("/api/admin/analytics/locations?from=2026-01-01&to=2026-01-31")]
    [InlineData("/api/admin/analytics/whatsapp-clicks?from=2026-01-01&to=2026-01-31")]
    [InlineData("/api/admin/analytics/cloudflare?from=2026-01-01&to=2026-01-31")]
    public async Task Admin_Endpoints_Return401_WhenNotAuthenticated(string url)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_Returns401_ForUnknownUser()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostFromSiteAsync("/api/auth/login", new LoginRequest(
            "nobody@example.com", "wrong-password-12!A"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Analytics_Events_Accepts_PublicPayload()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AnalyticsEventsEndpointTests.MobileBrowserUserAgent);

        var response = await client.PostFromSiteAsync("/api/analytics/events", new AnalyticsEventRequest
        {
            Type = "page_view",
            Path = "/sobre",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Analytics_Events_Rejects_InvalidType()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostFromSiteAsync("/api/analytics/events", new AnalyticsEventRequest
        {
            Type = "malicious_payload",
            Path = "/",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
