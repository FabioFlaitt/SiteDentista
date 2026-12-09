using System.Net;
using System.Net.Http.Json;
using BrunaMolina.Domain.Entities;
using FluentAssertions;

namespace BrunaMolina.Tests.Integration;

public sealed class AnalyticsEventsEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    public const string MobileBrowserUserAgent =
        "Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Mobile Safari/537.36";

    private readonly TestWebApplicationFactory _factory;

    public AnalyticsEventsEndpointTests(TestWebApplicationFactory factory) => _factory = factory;

    private HttpClient BrowserClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(MobileBrowserUserAgent);
        return client;
    }

    private async Task<List<AnalyticsEvent>> EventsForPathAsync(string path) =>
        (await _factory.GetEventsAsync()).Where(e => e.Path == path).ToList();

    [Fact]
    public async Task StoresAPageViewWithoutPersonalData()
    {
        using var client = BrowserClient();

        var response = await client.PostFromSiteAsync("/api/analytics/events", new
        {
            type = "page_view",
            path = "/localizacao?nome=Maria",
            referrer = "https://l.instagram.com/?u=abc",
            entry = true,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var stored = (await EventsForPathAsync("/localizacao")).Single();
        stored.ReferrerHost.Should().Be("l.instagram.com");
        stored.IsEntry.Should().BeTrue();
        stored.Device.Should().Be(DeviceType.Mobile);
        stored.OccurredAt.Minute.Should().Be(0);
        stored.OccurredAt.Second.Should().Be(0);
    }

    [Fact]
    public async Task RejectsRequestsWithoutOrigin()
    {
        using var client = BrowserClient();

        var response = await client.PostFromSiteAsync(
            "/api/analytics/events", new { type = "page_view", path = "/sem-origem" }, origin: null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await EventsForPathAsync("/sem-origem")).Should().BeEmpty();
    }

    [Fact]
    public async Task RejectsRequestsFromOtherSites()
    {
        using var client = BrowserClient();

        var response = await client.PostFromSiteAsync(
            "/api/analytics/events", new { type = "page_view", path = "/outro-site" }, origin: "https://evil.example");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task IgnoresBots()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm)");

        var response = await client.PostFromSiteAsync("/api/analytics/events", new { type = "page_view", path = "/robo" });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await EventsForPathAsync("/robo")).Should().BeEmpty();
    }

    [Fact]
    public async Task HonorsGlobalPrivacyControl()
    {
        using var client = BrowserClient();
        client.DefaultRequestHeaders.Add("Sec-GPC", "1");

        var response = await client.PostFromSiteAsync("/api/analytics/events", new { type = "page_view", path = "/gpc" });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await EventsForPathAsync("/gpc")).Should().BeEmpty();
    }

    [Fact]
    public async Task IgnoresCloudflareGeoHeadersWhenOriginIsNotVerified()
    {
        using var client = BrowserClient();
        client.DefaultRequestHeaders.Add("CF-IPCountry", "BR");
        client.DefaultRequestHeaders.Add("CF-IPCity", "Forjada");

        await client.PostFromSiteAsync("/api/analytics/events", new { type = "page_view", path = "/geo-forjado" });

        var stored = (await EventsForPathAsync("/geo-forjado")).Single();
        stored.Country.Should().BeNull();
        stored.City.Should().BeNull();
    }

    [Fact]
    public async Task ReturnsProblemDetailsForInvalidPaths()
    {
        using var client = BrowserClient();

        var response = await client.PostFromSiteAsync(
            "/api/analytics/events", new { type = "page_view", path = "javascript:alert(1)" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        body!.Should().ContainKey("detail");
        body!["detail"]!.ToString().Should().NotContain("Parameter");
    }
}
