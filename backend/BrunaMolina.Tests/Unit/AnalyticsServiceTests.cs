using BrunaMolina.Application;
using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Interfaces;
using BrunaMolina.Application.Services;
using BrunaMolina.Application.Validation;
using BrunaMolina.Domain.Entities;
using FluentAssertions;

namespace BrunaMolina.Tests.Unit;

public sealed class AnalyticsServiceTests
{
    private const string MobileUa =
        "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";

    private static readonly DateTimeOffset Now = new(2026, 11, 20, 14, 37, 12, TimeSpan.Zero);

    private static AnalyticsService CreateService(FakeRepository repo, AnalyticsOptions? options = null) =>
        new(repo, options ?? new AnalyticsOptions { SiteHosts = ["www.drabrunamolina.com.br"] }, new FixedTimeProvider(Now));

    private static AnalyticsRequestContext Browser(string? ua = MobileUa) => new(ua, "BR", "SP", "Araraquara");

    [Fact]
    public async Task RecordEvent_RejectsUnknownType()
    {
        var repo = new FakeRepository();
        var service = CreateService(repo);
        var request = new AnalyticsEventRequest { Type = "totally_made_up", Path = "/" };

        var act = async () => await service.RecordEventAsync(request, Browser(), CancellationToken.None);

        await act.Should().ThrowAsync<AnalyticsValidationException>();
        repo.SavedCount.Should().Be(0);
    }

    [Fact]
    public async Task RecordEvent_StoresOnlyMinimalData()
    {
        var repo = new FakeRepository();
        var service = CreateService(repo);
        var request = new AnalyticsEventRequest
        {
            Type = "page_view",
            Path = "/Servicos/?utm_source=x&email=paciente@example.com#topo",
            Referrer = "https://www.google.com.br/search?q=dentista+araraquara",
            Entry = true,
        };

        var recorded = await service.RecordEventAsync(request, Browser(), CancellationToken.None);

        recorded.Should().BeTrue();
        var evt = repo.Added.Single();
        evt.Path.Should().Be("/servicos");
        evt.ReferrerHost.Should().Be("google.com.br");
        evt.IsEntry.Should().BeTrue();
        evt.Device.Should().Be(DeviceType.Mobile);
        evt.City.Should().Be("Araraquara");
        evt.OccurredAt.Should().Be(new DateTime(2026, 11, 20, 14, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task RecordEvent_IgnoresReferrerWhenNotAnEntry()
    {
        var repo = new FakeRepository();
        var service = CreateService(repo);

        await service.RecordEventAsync(
            new AnalyticsEventRequest { Type = "page_view", Path = "/sobre", Referrer = "https://facebook.com/x", Entry = false },
            Browser(),
            CancellationToken.None);

        repo.Added.Single().ReferrerHost.Should().BeNull();
        repo.Added.Single().IsEntry.Should().BeFalse();
    }

    [Fact]
    public async Task RecordEvent_TreatsOwnSiteAsDirect()
    {
        var repo = new FakeRepository();
        var service = CreateService(repo);

        await service.RecordEventAsync(
            new AnalyticsEventRequest { Type = "page_view", Path = "/", Referrer = "https://www.drabrunamolina.com.br/sobre", Entry = true },
            Browser(),
            CancellationToken.None);

        repo.Added.Single().ReferrerHost.Should().BeNull();
    }

    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/120.0 Safari/537.36")]
    [InlineData("curl/8.5.0")]
    [InlineData("")]
    public async Task RecordEvent_DiscardsBotsAndTools(string userAgent)
    {
        var repo = new FakeRepository();
        var service = CreateService(repo);

        var recorded = await service.RecordEventAsync(
            new AnalyticsEventRequest { Type = "page_view", Path = "/" }, Browser(userAgent), CancellationToken.None);

        recorded.Should().BeFalse();
        repo.Added.Should().BeEmpty();
    }

    [Fact]
    public async Task RecordEvent_RejectsPathsWithUnexpectedCharacters()
    {
        var service = CreateService(new FakeRepository());

        var act = async () => await service.RecordEventAsync(
            new AnalyticsEventRequest { Type = "page_view", Path = "/<script>alert(1)</script>" }, Browser(), CancellationToken.None);

        await act.Should().ThrowAsync<AnalyticsValidationException>();
    }

    [Fact]
    public async Task Overview_FillsEveryDayAndAggregatesSourcesAndDevices()
    {
        var repo = new FakeRepository
        {
            Daily = [new DailyCount(new DateOnly(2026, 11, 2), 10, 4)],
            TopPages = [new PathCount("/", 7), new PathCount("/servicos", 3)],
            Referrers = [new ReferrerCount(null, 2), new ReferrerCount("google.com", 1), new ReferrerCount("instagram.com", 1)],
            Devices = [new DeviceCount(DeviceType.Desktop, 3), new DeviceCount(DeviceType.Mobile, 7)],
            WhatsAppCount = 2,
        };
        var service = CreateService(repo);

        var overview = await service.GetOverviewAsync(
            new PeriodQuery(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 3)), CancellationToken.None);

        overview.HasData.Should().BeTrue();
        overview.Series.Select(s => s.Date.Day).Should().Equal(1, 2, 3);
        overview.Series.Select(s => s.PageViews).Should().Equal(0, 10, 0);
        overview.PageViews.Should().Be(10);
        overview.Visits.Should().Be(4);
        overview.WhatsAppClicks.Should().Be(2);
        overview.TopPages.First().Path.Should().Be("/");
        overview.Sources.Should().ContainEquivalentOf(new SourceCountDto("direct", 2));
        overview.Sources.Should().ContainEquivalentOf(new SourceCountDto("search", 1));
        overview.Sources.Should().ContainEquivalentOf(new SourceCountDto("social", 1));
        overview.TopReferrers.Select(r => r.Host).Should().BeEquivalentTo("google.com", "instagram.com");
        overview.Devices.First().Device.Should().Be("mobile");
        overview.TimeZone.Should().Be("UTC-03:00");
    }

    [Fact]
    public async Task Overview_WithoutEvents_ReportsNoData()
    {
        var service = CreateService(new FakeRepository());

        var overview = await service.GetOverviewAsync(
            new PeriodQuery(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 7)), CancellationToken.None);

        overview.HasData.Should().BeFalse();
        overview.Series.Should().HaveCount(7).And.OnlyContain(p => p.PageViews == 0 && p.Visits == 0);
        overview.IsMock.Should().BeFalse();
    }

    [Fact]
    public async Task Retention_DeletesEventsOlderThanConfiguredDays()
    {
        var repo = new FakeRepository();
        var service = CreateService(repo, new AnalyticsOptions { RetentionDays = 30 });

        await service.ApplyRetentionAsync(CancellationToken.None);

        repo.DeleteCutoff.Should().Be(Now.UtcDateTime.AddDays(-30));
    }

    [Fact]
    public async Task Retention_IsDisabledWithZeroDays()
    {
        var repo = new FakeRepository();
        var service = CreateService(repo, new AnalyticsOptions { RetentionDays = 0 });

        (await service.ApplyRetentionAsync(CancellationToken.None)).Should().Be(0);
        repo.DeleteCutoff.Should().BeNull();
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private sealed class FakeRepository : IAnalyticsRepository
    {
        public List<AnalyticsEvent> Added { get; } = new();
        public int SavedCount { get; private set; }
        public DateTime? DeleteCutoff { get; private set; }

        public IReadOnlyList<DailyCount> Daily { get; init; } = [];
        public IReadOnlyList<PathCount> TopPages { get; init; } = [];
        public IReadOnlyList<ReferrerCount> Referrers { get; init; } = [];
        public IReadOnlyList<DeviceCount> Devices { get; init; } = [];
        public int WhatsAppCount { get; init; }

        public Task AddEventAsync(AnalyticsEvent evt, CancellationToken cancellationToken)
        {
            Added.Add(evt);
            return Task.CompletedTask;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            SavedCount++;
            return Task.FromResult(Added.Count);
        }

        public Task<IReadOnlyList<DailyCount>> GetDailyPageViewsAsync(AnalyticsRange range, CancellationToken cancellationToken) =>
            Task.FromResult(Daily);

        public Task<IReadOnlyList<PathCount>> GetTopPagesAsync(AnalyticsRange range, int limit, CancellationToken cancellationToken) =>
            Task.FromResult(TopPages);

        public Task<IReadOnlyList<ReferrerCount>> GetEntryReferrersAsync(AnalyticsRange range, CancellationToken cancellationToken) =>
            Task.FromResult(Referrers);

        public Task<IReadOnlyList<DeviceCount>> GetPageViewsByDeviceAsync(AnalyticsRange range, CancellationToken cancellationToken) =>
            Task.FromResult(Devices);

        public Task<int> CountAsync(AnalyticsEventType type, AnalyticsRange range, CancellationToken cancellationToken) =>
            Task.FromResult(type == AnalyticsEventType.WhatsAppClick ? WhatsAppCount : 0);

        public Task<DateTime?> GetLastEventAtAsync(CancellationToken cancellationToken) =>
            Task.FromResult<DateTime?>(null);

        public Task<IReadOnlyList<LocationCount>> GetLocationBreakdownAsync(AnalyticsRange range, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LocationCount>>([]);

        public Task<IReadOnlyList<WhatsAppClickGroup>> GetWhatsAppClicksAsync(AnalyticsRange range, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<WhatsAppClickGroup>>([]);

        public Task<int> DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken)
        {
            DeleteCutoff = cutoffUtc;
            return Task.FromResult(0);
        }
    }
}
