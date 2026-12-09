using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BrunaMolina.Domain.Entities;
using FluentAssertions;

namespace BrunaMolina.Tests.Integration;

public sealed class AdminAnalyticsOverviewTests : IClassFixture<TestWebApplicationFactory>
{
    private const string Password = "Senha-Forte-123!";
    private readonly TestWebApplicationFactory _factory;

    public AdminAnalyticsOverviewTests(TestWebApplicationFactory factory) => _factory = factory;

    private static AnalyticsEvent PageView(DateTime utc, string path, bool entry = false, string? referrer = null,
        DeviceType device = DeviceType.Mobile) =>
        AnalyticsEvent.Create(AnalyticsEventType.PageView, path, referrer, entry, device, null, null, null, utc);

    private async Task<HttpClient> AdminAsync(string email)
    {
        await _factory.CreateUserAsync(email, Password, "Admin");
        return await _factory.CreateLoggedInClientAsync(email, Password);
    }

    [Fact]
    public async Task Overview_AggregatesByLocalDay_PagesSourcesAndDevices()
    {
        // Período próprio (2025-03) para não colidir com outros testes da classe.
        await _factory.SeedEventsAsync(
            // 01/03 23:30 em Brasília = 02/03 02:30 UTC → conta no dia 01/03 local.
            PageView(new DateTime(2025, 3, 2, 2, 30, 0, DateTimeKind.Utc), "/", entry: true, referrer: "google.com"),
            PageView(new DateTime(2025, 3, 2, 12, 0, 0, DateTimeKind.Utc), "/servicos", entry: true),
            PageView(new DateTime(2025, 3, 2, 12, 5, 0, DateTimeKind.Utc), "/servicos", device: DeviceType.Desktop),
            AnalyticsEvent.Create(AnalyticsEventType.WhatsAppClick, "/servicos", null, false, DeviceType.Mobile,
                null, null, null, new DateTime(2025, 3, 2, 12, 6, 0, DateTimeKind.Utc)),
            // fora do período
            PageView(new DateTime(2025, 4, 10, 12, 0, 0, DateTimeKind.Utc), "/fora"));
        using var client = await AdminAsync("overview@example.test");

        var response = await client.GetAsync("/api/admin/analytics/overview?from=2025-03-01&to=2025-03-02");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("hasData").GetBoolean().Should().BeTrue();
        body.GetProperty("pageViews").GetInt32().Should().Be(3);
        body.GetProperty("visits").GetInt32().Should().Be(2);
        body.GetProperty("whatsAppClicks").GetInt32().Should().Be(1);

        var series = body.GetProperty("series").EnumerateArray().ToList();
        series.Select(p => p.GetProperty("date").GetString()).Should().Equal("2025-03-01", "2025-03-02");
        series.Select(p => p.GetProperty("pageViews").GetInt32()).Should().Equal(1, 2);

        body.GetProperty("topPages")[0].GetProperty("path").GetString().Should().Be("/servicos");
        var sources = body.GetProperty("sources").EnumerateArray()
            .ToDictionary(s => s.GetProperty("source").GetString()!, s => s.GetProperty("visits").GetInt32());
        sources["search"].Should().Be(1);
        sources["direct"].Should().Be(1);
        body.GetProperty("devices").EnumerateArray().Select(d => d.GetProperty("device").GetString())
            .Should().Contain(["mobile", "desktop"]);
        body.GetRawText().Should().NotContainAny("userAgent", "ip\"", "referrer\"");
    }

    [Fact]
    public async Task Overview_WithoutEvents_SaysThereIsNoData()
    {
        using var client = await AdminAsync("empty@example.test");

        var body = await client.GetFromJsonAsync<JsonElement>("/api/admin/analytics/overview?from=2010-01-01&to=2010-01-10");

        body.GetProperty("hasData").GetBoolean().Should().BeFalse();
        body.GetProperty("series").GetArrayLength().Should().Be(10);
        body.GetProperty("isMock").GetBoolean().Should().BeFalse();
    }

    [Theory]
    [InlineData("from=2026-02-10&to=2026-02-01")]
    [InlineData("from=2024-01-01&to=2026-01-01")]
    // Datas nos extremos do DateOnly: antes estouravam em AddDays e viravam 500.
    [InlineData("to=0001-01-01")]
    [InlineData("from=9999-12-31&to=9999-12-31")]
    [InlineData("from=2026-01-01&to=9999-12-31")]
    public async Task Overview_RejectsInvalidPeriods(string query)
    {
        using var client = await AdminAsync($"period-{Guid.NewGuid():N}@example.test");

        var response = await client.GetAsync($"/api/admin/analytics/overview?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cloudflare_WithoutConfiguration_ReportsMissingSettingNamesOnly()
    {
        using var client = await AdminAsync("cloudflare@example.test");

        var response = await client.GetAsync("/api/admin/analytics/cloudflare?from=2026-01-01&to=2026-01-31");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("configured").GetBoolean().Should().BeFalse();
        body.GetProperty("missingSettings").EnumerateArray().Select(s => s.GetString())
            .Should().BeEquivalentTo(
                "Cloudflare:WebAnalytics:ApiToken",
                "Cloudflare:WebAnalytics:AccountId",
                "Cloudflare:WebAnalytics:SiteTag");
        body.GetProperty("pageViews").GetInt32().Should().Be(0);
    }
}
