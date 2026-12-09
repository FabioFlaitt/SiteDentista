using System.Net;
using System.Text;
using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Interfaces;
using BrunaMolina.Infrastructure.Analytics;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BrunaMolina.Tests.Unit;

public sealed class CloudflareWebAnalyticsClientTests
{
    private const string Token = "token-de-teste-nao-real";
    private const string AccountId = "0123456789abcdef0123456789abcdef";
    private const string SiteTag = "abcdef0123456789abcdef0123456789";

    private static readonly PeriodQuery Period = new(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 2));

    private const string SampleResponse = """
        {
          "data": {
            "viewer": {
              "accounts": [{
                "total": [{ "count": 120, "sum": { "visits": 45 }, "avg": { "sampleInterval": 1 } }],
                "series": [
                  { "count": 70, "sum": { "visits": 25 }, "dimensions": { "date": "2026-11-01" } },
                  { "count": 50, "sum": { "visits": 20 }, "dimensions": { "date": "2026-11-02" } }
                ],
                "topPaths": [{ "count": 80, "dimensions": { "metric": "/" } }],
                "topReferers": [{ "count": 30, "sum": { "visits": 12 }, "dimensions": { "metric": "www.google.com" } },
                                { "count": 20, "sum": { "visits": 9 }, "dimensions": { "metric": "" } }],
                "devices": [{ "count": 90, "dimensions": { "metric": "mobile" } }],
                "countries": [{ "count": 110, "dimensions": { "metric": "BR" } }]
              }]
            }
          },
          "errors": null
        }
        """;

    private const string NoLimits = """{ "data": { "viewer": { "accounts": [{ "settings": {} }] } } }""";

    private static (CloudflareWebAnalyticsClient Client, StubHandler Handler) Create(
        string? token = Token, string? account = AccountId, string? siteTag = SiteTag,
        HttpStatusCode status = HttpStatusCode.OK, string body = SampleResponse, string limitsBody = NoLimits)
    {
        var handler = new StubHandler(status, body, limitsBody);
        var options = Options.Create(new CloudflareWebAnalyticsOptions { ApiToken = token, AccountId = account, SiteTag = siteTag });
        var client = new CloudflareWebAnalyticsClient(
            new HttpClient(handler), options, new MemoryCache(new MemoryCacheOptions()), TimeProvider.System,
            NullLogger<CloudflareWebAnalyticsClient>.Instance);
        return (client, handler);
    }

    [Fact]
    public async Task WithoutSettings_ReturnsNotConfigured_WithoutCallingTheApi()
    {
        var (client, handler) = Create(token: null, account: "invalido", siteTag: "");

        var result = await client.GetAsync(Period, CancellationToken.None);

        result.Configured.Should().BeFalse();
        result.MissingSettings.Should().HaveCount(3);
        handler.Requests.Should().Be(0);
    }

    [Fact]
    public async Task MapsTheGraphQlResponse_AndSendsTheTokenOnlyInTheAuthorizationHeader()
    {
        var (client, handler) = Create();

        var result = await client.GetAsync(Period, CancellationToken.None);

        result.Configured.Should().BeTrue();
        result.PageViews.Should().Be(120);
        result.Visits.Should().Be(45);
        result.SampleInterval.Should().Be(1);
        result.Series.Select(s => s.PageViews).Should().Equal(70, 50);
        result.TopPages.Single().Label.Should().Be("/");
        result.TopReferrers.Select(r => (r.Label, r.Count)).Should().Equal(("www.google.com", 12), ("(direto)", 9));
        result.Devices.Single().Label.Should().Be("mobile");
        result.Countries.Single().Label.Should().Be("BR");

        handler.LastAuthorization.Should().Be($"Bearer {Token}");
        handler.LastBody.Should().Contain("rumPageloadEventsAdaptiveGroups")
            .And.Contain(AccountId)
            .And.Contain(SiteTag)
            .And.NotContain(Token);
    }

    [Fact]
    public async Task CachesResultsForTheSamePeriod()
    {
        var (client, handler) = Create();

        await client.GetAsync(Period, CancellationToken.None);
        await client.GetAsync(Period, CancellationToken.None);

        handler.Requests.Should().Be(1);
    }

    [Fact]
    public async Task GraphQlErrors_BecomeAReadableExternalError()
    {
        var (client, _) = Create(body: """{ "data": null, "errors": [{ "message": "not authorized for that account" }] }""");

        var act = async () => await client.GetAsync(Period, CancellationToken.None);

        (await act.Should().ThrowAsync<ExternalAnalyticsException>())
            .Which.Message.Should().Contain("not authorized").And.NotContain(Token);
    }

    [Fact]
    public async Task NullFieldsInTheResponse_AreTreatedAsMissing()
    {
        // GraphQL pode devolver null em qualquer campo; antes isso lançava
        // InvalidOperationException (500 genérico no painel).
        var (client, _) = Create(body: """
            {
              "data": { "viewer": { "accounts": [{
                "total": [{ "count": null, "sum": null, "avg": null }],
                "series": [{ "count": 5, "sum": { "visits": null }, "dimensions": null }],
                "topPaths": [{ "count": 3, "dimensions": { "metric": null } }],
                "topReferers": null,
                "devices": [null],
                "countries": [{ "count": "7", "dimensions": { "metric": "BR" } }]
              }] } }
            }
            """);

        var result = await client.GetAsync(Period, CancellationToken.None);

        result.Configured.Should().BeTrue();
        result.PageViews.Should().Be(0);
        result.Visits.Should().Be(0);
        result.SampleInterval.Should().BeNull();
        result.Series.Should().BeEmpty();
        result.TopReferrers.Should().BeEmpty();
        result.Devices.Should().BeEmpty();
        result.Countries.Single().Count.Should().Be(0);
    }

    [Fact]
    public async Task NonJsonResponses_BecomeAReadableExternalError()
    {
        var (client, _) = Create(body: "<html>502 Bad Gateway</html>");

        var act = async () => await client.GetAsync(Period, CancellationToken.None);

        await act.Should().ThrowAsync<ExternalAnalyticsException>();
    }

    [Fact]
    public async Task HttpErrors_BecomeAReadableExternalError()
    {
        var (client, _) = Create(status: HttpStatusCode.Forbidden, body: "{}");

        var act = async () => await client.GetAsync(Period, CancellationToken.None);

        (await act.Should().ThrowAsync<ExternalAnalyticsException>()).Which.Message.Should().Contain("403");
    }

    [Fact]
    public async Task LongPeriods_AreClampedToTheDatasetLimits_AndTheEffectiveRangeIsReported()
    {
        // maxDuration de 31 dias; período pedido de 90 dias.
        var limits = """
            { "data": { "viewer": { "accounts": [{ "settings": { "rumPageloadEventsAdaptiveGroups":
              { "maxDuration": 2678400, "notOlderThan": 15552000 } } }] } } }
            """;
        var (client, handler) = Create(limitsBody: limits);
        var to = DateOnly.FromDateTime(DateTime.UtcNow);
        var period = new PeriodQuery(to.AddDays(-89), to);

        var result = await client.GetAsync(period, CancellationToken.None);

        result.RangeEnd.Should().Be(to);
        result.RangeStart.Should().Be(to.AddDays(-30));
        handler.LastBody.Should().Contain($"{to.AddDays(-30):yyyy-MM-dd}T00:00:00Z");
    }

    [Fact]
    public async Task WhenTheLimitsQueryFails_StillQueriesTheRequestedPeriod()
    {
        var (client, _) = Create(limitsBody: """{ "data": null, "errors": [{ "message": "unknown field settings" }] }""");

        var result = await client.GetAsync(Period, CancellationToken.None);

        result.PageViews.Should().Be(120);
        result.RangeStart.Should().Be(Period.From);
    }

    [Theory]
    [InlineData(null, null, "2026-01-01", "2026-12-31")]
    [InlineData(2678400L, null, "2026-12-01", "2026-12-31")]  // 31 dias
    [InlineData(86400L, null, "2026-12-31", "2026-12-31")]    // 1 dia
    [InlineData(null, 2592000L, "2026-12-02", "2026-12-31")]  // 30 dias para trás a partir de 31/12 12:00
    public void ClampToLimits_KeepsTheMostRecentDaysThatFit(long? maxDuration, long? notOlderThan, string from, string to)
    {
        var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

        var range = CloudflareWebAnalyticsClient.ClampToLimits(
            new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
            new CloudflareWebAnalyticsClient.DatasetLimits(maxDuration, notOlderThan), now);

        range.Should().Be((DateOnly.Parse(from), DateOnly.Parse(to)));
    }

    [Fact]
    public void ClampToLimits_ReturnsNull_WhenThePeriodIsEntirelyTooOld()
    {
        var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

        var range = CloudflareWebAnalyticsClient.ClampToLimits(
            new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 31),
            new CloudflareWebAnalyticsClient.DatasetLimits(null, 15552000), now);

        range.Should().BeNull();
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;
        private readonly string _limitsBody;

        public StubHandler(HttpStatusCode status, string body, string limitsBody)
        {
            _status = status;
            _body = body;
            _limitsBody = limitsBody;
        }

        /// <summary>Requisições de dados (a consulta de limites não entra na conta).</summary>
        public int Requests { get; private set; }
        public string? LastAuthorization { get; private set; }
        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            if (body.Contains("settings"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_limitsBody, Encoding.UTF8, "application/json"),
                };
            }

            Requests++;
            LastAuthorization = request.Headers.Authorization?.ToString();
            LastBody = body;
            return new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
        }
    }
}
