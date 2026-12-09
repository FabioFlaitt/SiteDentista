using BrunaMolina.Application.Analytics;
using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Interfaces;
using BrunaMolina.Application.Validation;
using BrunaMolina.Domain.Entities;

namespace BrunaMolina.Application.Services;

public sealed class AnalyticsService : IAnalyticsService
{
    private const int TopPagesLimit = 10;
    private const int TopReferrersLimit = 10;
    private const int LocationsLimit = 50;

    private readonly IAnalyticsRepository _repository;
    private readonly AnalyticsOptions _options;
    private readonly TimeProvider _time;

    public AnalyticsService(IAnalyticsRepository repository, AnalyticsOptions options, TimeProvider time)
    {
        _repository = repository;
        _options = options;
        _time = time;
    }

    public DateOnly LocalToday() => AnalyticsRange.LocalToday(_time.GetUtcNow(), _options.UtcOffsetHours);

    public async Task<bool> RecordEventAsync(
        AnalyticsEventRequest request,
        AnalyticsRequestContext context,
        CancellationToken cancellationToken)
    {
        var (valid, error) = AnalyticsEventValidator.Validate(request);
        if (!valid)
        {
            throw new AnalyticsValidationException(error ?? "Payload inválido.");
        }
        if (!request.TryMapType(out var type))
        {
            throw new AnalyticsValidationException("Tipo de evento desconhecido.");
        }
        if (!AnalyticsInputSanitizer.TryNormalizePath(request.Path, out var path))
        {
            throw new AnalyticsValidationException("Caminho de página inválido.");
        }

        // Robôs e ferramentas automatizadas não são visitas: descartados sem gravar nada.
        if (UserAgentClassifier.IsBot(context.UserAgent))
        {
            return false;
        }

        var isEntry = type == AnalyticsEventType.PageView && request.Entry == true;
        var referrerHost = isEntry
            ? AnalyticsInputSanitizer.NormalizeReferrerHost(request.Referrer, _options.SiteHosts)
            : null;

        var evt = AnalyticsEvent.Create(
            type,
            path,
            referrerHost,
            isEntry,
            UserAgentClassifier.ClassifyDevice(context.UserAgent),
            AnalyticsInputSanitizer.NormalizeCountry(context.Country),
            AnalyticsInputSanitizer.NormalizeLabel(context.Region, AnalyticsEvent.RegionMaxLength),
            AnalyticsInputSanitizer.NormalizeLabel(context.City, AnalyticsEvent.CityMaxLength),
            _time.GetUtcNow().UtcDateTime);

        await _repository.AddEventAsync(evt, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<AccessOverviewDto> GetOverviewAsync(PeriodQuery query, CancellationToken cancellationToken)
    {
        var range = AnalyticsRange.For(query, _options.UtcOffsetHours);

        // Consultas sequenciais: o DbContext não aceita operações concorrentes.
        var daily = await _repository.GetDailyPageViewsAsync(range, cancellationToken);
        var topPages = await _repository.GetTopPagesAsync(range, TopPagesLimit, cancellationToken);
        var referrers = await _repository.GetEntryReferrersAsync(range, cancellationToken);
        var devices = await _repository.GetPageViewsByDeviceAsync(range, cancellationToken);
        var whatsAppClicks = await _repository.CountAsync(AnalyticsEventType.WhatsAppClick, range, cancellationToken);
        var lastEventAt = await _repository.GetLastEventAtAsync(cancellationToken);

        var byDay = daily.ToDictionary(d => d.Date);
        var series = Enumerable.Range(0, query.Days)
            .Select(offset => query.From.AddDays(offset))
            .Select(day => byDay.TryGetValue(day, out var count)
                ? new DailyAccessPointDto(day, count.PageViews, count.Visits)
                : new DailyAccessPointDto(day, 0, 0))
            .ToList();

        var pageViews = series.Sum(p => p.PageViews);
        var visits = series.Sum(p => p.Visits);

        var sources = TrafficSourceClassifier.AllSources
            .Select(source => new SourceCountDto(
                source,
                referrers.Where(r => TrafficSourceClassifier.Classify(r.Host) == source).Sum(r => r.Visits)))
            .ToList();

        var topReferrers = referrers
            .Where(r => r.Host is not null)
            .OrderByDescending(r => r.Visits)
            .ThenBy(r => r.Host, StringComparer.Ordinal)
            .Take(TopReferrersLimit)
            .Select(r => new ReferrerCountDto(r.Host!, r.Visits))
            .ToList();

        var deviceCounts = devices
            .OrderByDescending(d => d.Count)
            .Select(d => new DeviceCountDto(UserAgentClassifier.ToName(d.Device), d.Count))
            .ToList();

        return new AccessOverviewDto(
            query.From,
            query.To,
            AnalyticsRange.FormatOffset(_options.UtcOffsetHours),
            HasData: pageViews > 0 || whatsAppClicks > 0,
            lastEventAt,
            pageViews,
            visits,
            whatsAppClicks,
            series,
            topPages.Select(p => new PageCountDto(p.Path, p.Count)).ToList(),
            sources,
            topReferrers,
            deviceCounts,
            IsMock: false);
    }

    public async Task<LocationSummaryDto> GetLocationSummaryAsync(PeriodQuery query, CancellationToken cancellationToken)
    {
        var range = AnalyticsRange.For(query, _options.UtcOffsetHours);
        var entries = await _repository.GetLocationBreakdownAsync(range, LocationsLimit, cancellationToken);
        return new LocationSummaryDto(
            entries.Select(e => new LocationBreakdownDto(e.City, e.Region, e.Country, e.Count)).ToList(),
            IsMock: false);
    }

    public async Task<WhatsAppClicksSummaryDto> GetWhatsAppClicksAsync(
        PeriodQuery query,
        CancellationToken cancellationToken)
    {
        var range = AnalyticsRange.For(query, _options.UtcOffsetHours);
        var groups = await _repository.GetWhatsAppClicksAsync(range, cancellationToken);
        var entries = groups
            .Select(g => new WhatsAppClickEntryDto(g.Date, g.Path, UserAgentClassifier.ToName(g.Device), g.Count))
            .ToList();
        return new WhatsAppClicksSummaryDto(query.From, query.To, entries.Sum(e => e.Count), entries, IsMock: false);
    }

    public async Task<int> ApplyRetentionAsync(CancellationToken cancellationToken)
    {
        if (_options.RetentionDays <= 0)
        {
            return 0;
        }
        var cutoff = _time.GetUtcNow().UtcDateTime.AddDays(-_options.RetentionDays);
        return await _repository.DeleteOlderThanAsync(cutoff, cancellationToken);
    }
}
