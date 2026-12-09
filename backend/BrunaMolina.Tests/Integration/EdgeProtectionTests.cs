using System.Net;
using BrunaMolina.Domain.Entities;
using FluentAssertions;

namespace BrunaMolina.Tests.Integration;

/// <summary>Fábrica com limites baixos, para exercitar o rate limiting.</summary>
public sealed class LowRateLimitFactory : TestWebApplicationFactory
{
    protected override IReadOnlyDictionary<string, string?> ExtraSettings { get; } = new Dictionary<string, string?>
    {
        ["RateLimiting:AuthPermitLimit"] = "3",
        ["RateLimiting:AuthWindowSeconds"] = "60",
    };
}

/// <summary>Fábrica simulando a API atrás do Cloudflare com segredo de origem.</summary>
public sealed class CloudflareOriginFactory : TestWebApplicationFactory
{
    public const string Secret = "segredo-de-teste-0123456789";

    protected override IReadOnlyDictionary<string, string?> ExtraSettings { get; } = new Dictionary<string, string?>
    {
        ["ReverseProxy:CloudflareOriginSecret"] = Secret,
    };
}

public sealed class RateLimitingTests : IClassFixture<LowRateLimitFactory>
{
    private readonly LowRateLimitFactory _factory;

    public RateLimitingTests(LowRateLimitFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_IsThrottled_AfterTheConfiguredNumberOfAttempts()
    {
        using var client = _factory.CreateClient();
        var statuses = new List<HttpStatusCode>();

        for (var i = 0; i < 4; i++)
        {
            var response = await client.PostFromSiteAsync(
                "/api/auth/login", new { email = "alguem@example.test", password = "Qualquer-123456!" });
            statuses.Add(response.StatusCode);
        }

        statuses.Take(3).Should().OnlyContain(s => s == HttpStatusCode.Unauthorized);
        statuses[3].Should().Be(HttpStatusCode.TooManyRequests);
    }
}

public sealed class CloudflareOriginTests : IClassFixture<CloudflareOriginFactory>
{
    private readonly CloudflareOriginFactory _factory;

    public CloudflareOriginTests(CloudflareOriginFactory factory) => _factory = factory;

    [Fact]
    public async Task DirectRequestsWithoutTheSecret_AreRejected()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostFromSiteAsync("/api/analytics/events", new { type = "page_view", path = "/" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task HealthCheck_StaysAvailableForThePlatform()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task VerifiedRequests_UseCloudflareLocationHeaders()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AnalyticsEventsEndpointTests.MobileBrowserUserAgent);
        client.DefaultRequestHeaders.Add("X-Origin-Verify", CloudflareOriginFactory.Secret);
        client.DefaultRequestHeaders.Add("CF-IPCountry", "BR");
        client.DefaultRequestHeaders.Add("CF-Region", "São Paulo");
        client.DefaultRequestHeaders.Add("CF-IPCity", "Araraquara");

        var response = await client.PostFromSiteAsync("/api/analytics/events", new { type = "page_view", path = "/geo" });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var stored = (await _factory.GetEventsAsync()).Single(e => e.Path == "/geo");
        stored.Country.Should().Be("BR");
        stored.Region.Should().Be("São Paulo");
        stored.City.Should().Be("Araraquara");
        stored.Type.Should().Be(AnalyticsEventType.PageView);
    }
}
