using BrunaMolina.Application.DTOs;
using BrunaMolina.Domain.Entities;

namespace BrunaMolina.Application.Interfaces;

public sealed record DailyCount(DateOnly Date, int PageViews, int Visits);

public sealed record PathCount(string Path, int Count);

public sealed record ReferrerCount(string? Host, int Visits);

public sealed record DeviceCount(DeviceType Device, int Count);

public sealed record LocationCount(string City, string Region, string Country, int Count);

public sealed record WhatsAppClickGroup(DateOnly Date, string Path, DeviceType Device, int Count);

/// <summary>
/// Persistência dos eventos. Todas as consultas devolvem apenas agregados — nenhum
/// método expõe eventos individuais ao painel.
/// </summary>
public interface IAnalyticsRepository
{
    Task AddEventAsync(AnalyticsEvent evt, CancellationToken cancellationToken);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<DailyCount>> GetDailyPageViewsAsync(AnalyticsRange range, CancellationToken cancellationToken);
    Task<IReadOnlyList<PathCount>> GetTopPagesAsync(AnalyticsRange range, int limit, CancellationToken cancellationToken);
    Task<IReadOnlyList<ReferrerCount>> GetEntryReferrersAsync(AnalyticsRange range, CancellationToken cancellationToken);
    Task<IReadOnlyList<DeviceCount>> GetPageViewsByDeviceAsync(AnalyticsRange range, CancellationToken cancellationToken);
    Task<int> CountAsync(AnalyticsEventType type, AnalyticsRange range, CancellationToken cancellationToken);
    Task<DateTime?> GetLastEventAtAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<LocationCount>> GetLocationBreakdownAsync(
        AnalyticsRange range, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<WhatsAppClickGroup>> GetWhatsAppClicksAsync(
        AnalyticsRange range, CancellationToken cancellationToken);

    Task<int> DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken);
}
