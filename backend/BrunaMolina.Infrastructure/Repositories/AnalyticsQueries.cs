using BrunaMolina.Application.DTOs;
using BrunaMolina.Domain.Entities;

namespace BrunaMolina.Infrastructure.Repositories;

internal sealed class DailyRow
{
    public DateTime Day { get; init; }
    public int PageViews { get; init; }
    public int Visits { get; init; }
}

internal sealed class KeyCountRow<TKey>
{
    public TKey Key { get; init; } = default!;
    public int Count { get; init; }
}

internal sealed class LocationRow
{
    public string City { get; init; } = string.Empty;
    public string? Region { get; init; }
    public string? Country { get; init; }
    public int Count { get; init; }
}

internal sealed class WhatsAppRow
{
    public DateTime Day { get; init; }
    public string Path { get; init; } = "/";
    public DeviceType Device { get; init; }
    public int Count { get; init; }
}

/// <summary>
/// Consultas de agregação, separadas do repositório para que os testes verifiquem a
/// tradução para SQL do Npgsql (ToQueryString) sem precisar de um PostgreSQL rodando.
/// Tudo é agrupado no banco; só os totais trafegam para a aplicação.
/// </summary>
internal static class AnalyticsQueries
{
    public static IQueryable<AnalyticsEvent> InRange(IQueryable<AnalyticsEvent> source, AnalyticsRange range) =>
        source.Where(e => e.OccurredAt >= range.FromUtc && e.OccurredAt < range.ToUtcExclusive);

    public static IQueryable<DailyRow> DailyPageViews(IQueryable<AnalyticsEvent> source, AnalyticsRange range)
    {
        double offset = range.UtcOffsetHours;
        return InRange(source, range)
            .Where(e => e.Type == AnalyticsEventType.PageView)
            .GroupBy(e => e.OccurredAt.AddHours(offset).Date)
            .Select(g => new DailyRow
            {
                Day = g.Key,
                PageViews = g.Count(),
                Visits = g.Count(e => e.IsEntry),
            });
    }

    public static IQueryable<KeyCountRow<string>> TopPages(IQueryable<AnalyticsEvent> source, AnalyticsRange range, int limit) =>
        InRange(source, range)
            .Where(e => e.Type == AnalyticsEventType.PageView)
            .GroupBy(e => e.Path)
            .Select(g => new KeyCountRow<string> { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Key)
            .Take(limit);

    public static IQueryable<KeyCountRow<string?>> EntryReferrers(IQueryable<AnalyticsEvent> source, AnalyticsRange range) =>
        InRange(source, range)
            .Where(e => e.Type == AnalyticsEventType.PageView && e.IsEntry)
            .GroupBy(e => e.ReferrerHost)
            .Select(g => new KeyCountRow<string?> { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(500);

    public static IQueryable<KeyCountRow<DeviceType>> PageViewsByDevice(IQueryable<AnalyticsEvent> source, AnalyticsRange range) =>
        InRange(source, range)
            .Where(e => e.Type == AnalyticsEventType.PageView)
            .GroupBy(e => e.Device)
            .Select(g => new KeyCountRow<DeviceType> { Key = g.Key, Count = g.Count() });

    public static IQueryable<LocationRow> Locations(IQueryable<AnalyticsEvent> source, AnalyticsRange range, int limit) =>
        InRange(source, range)
            .Where(e => e.Type == AnalyticsEventType.PageView && e.City != null)
            .GroupBy(e => new { e.City, e.Region, e.Country })
            .Select(g => new LocationRow
            {
                City = g.Key.City!,
                Region = g.Key.Region,
                Country = g.Key.Country,
                Count = g.Count(),
            })
            .OrderByDescending(x => x.Count)
            .Take(limit);

    public static IQueryable<WhatsAppRow> WhatsAppClicks(IQueryable<AnalyticsEvent> source, AnalyticsRange range)
    {
        double offset = range.UtcOffsetHours;
        return InRange(source, range)
            .Where(e => e.Type == AnalyticsEventType.WhatsAppClick)
            .GroupBy(e => new { Day = e.OccurredAt.AddHours(offset).Date, e.Path, e.Device })
            .Select(g => new WhatsAppRow
            {
                Day = g.Key.Day,
                Path = g.Key.Path,
                Device = g.Key.Device,
                Count = g.Count(),
            })
            .OrderBy(x => x.Day)
            .ThenBy(x => x.Path)
            .Take(1000);
    }
}
