using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Interfaces;
using BrunaMolina.Domain.Entities;
using BrunaMolina.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BrunaMolina.Infrastructure.Repositories;

public sealed class AnalyticsRepository : IAnalyticsRepository
{
    private readonly AppDbContext _db;

    public AnalyticsRepository(AppDbContext db) => _db = db;

    private IQueryable<AnalyticsEvent> Events => _db.AnalyticsEvents.AsNoTracking();

    public async Task AddEventAsync(AnalyticsEvent evt, CancellationToken cancellationToken) =>
        await _db.AnalyticsEvents.AddAsync(evt, cancellationToken);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
        _db.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<DailyCount>> GetDailyPageViewsAsync(
        AnalyticsRange range, CancellationToken cancellationToken)
    {
        var rows = await AnalyticsQueries.DailyPageViews(Events, range).ToListAsync(cancellationToken);
        return rows.Select(r => new DailyCount(DateOnly.FromDateTime(r.Day), r.PageViews, r.Visits)).ToList();
    }

    public async Task<IReadOnlyList<PathCount>> GetTopPagesAsync(
        AnalyticsRange range, int limit, CancellationToken cancellationToken)
    {
        var rows = await AnalyticsQueries.TopPages(Events, range, limit).ToListAsync(cancellationToken);
        return rows.Select(r => new PathCount(r.Key, r.Count)).ToList();
    }

    public async Task<IReadOnlyList<ReferrerCount>> GetEntryReferrersAsync(
        AnalyticsRange range, CancellationToken cancellationToken)
    {
        var rows = await AnalyticsQueries.EntryReferrers(Events, range).ToListAsync(cancellationToken);
        return rows.Select(r => new ReferrerCount(r.Key, r.Count)).ToList();
    }

    public async Task<IReadOnlyList<DeviceCount>> GetPageViewsByDeviceAsync(
        AnalyticsRange range, CancellationToken cancellationToken)
    {
        var rows = await AnalyticsQueries.PageViewsByDevice(Events, range).ToListAsync(cancellationToken);
        return rows.Select(r => new DeviceCount(r.Key, r.Count)).ToList();
    }

    public Task<int> CountAsync(AnalyticsEventType type, AnalyticsRange range, CancellationToken cancellationToken) =>
        AnalyticsQueries.InRange(Events, range).CountAsync(e => e.Type == type, cancellationToken);

    public Task<DateTime?> GetLastEventAtAsync(CancellationToken cancellationToken) =>
        Events.MaxAsync(e => (DateTime?)e.OccurredAt, cancellationToken);

    public async Task<IReadOnlyList<LocationCount>> GetLocationBreakdownAsync(
        AnalyticsRange range, int limit, CancellationToken cancellationToken)
    {
        var rows = await AnalyticsQueries.Locations(Events, range, limit).ToListAsync(cancellationToken);
        return rows.Select(r => new LocationCount(r.City, r.Region ?? "", r.Country ?? "", r.Count)).ToList();
    }

    public async Task<IReadOnlyList<WhatsAppClickGroup>> GetWhatsAppClicksAsync(
        AnalyticsRange range, CancellationToken cancellationToken)
    {
        var rows = await AnalyticsQueries.WhatsAppClicks(Events, range).ToListAsync(cancellationToken);
        return rows
            .Select(r => new WhatsAppClickGroup(DateOnly.FromDateTime(r.Day), r.Path, r.Device, r.Count))
            .ToList();
    }

    public async Task<int> DeleteOlderThanAsync(DateTime cutoffUtc, CancellationToken cancellationToken)
    {
        var old = _db.AnalyticsEvents.Where(e => e.OccurredAt < cutoffUtc);
        if (_db.Database.IsRelational())
        {
            return await old.ExecuteDeleteAsync(cancellationToken);
        }

        // Provedor em memória (testes) não suporta ExecuteDelete.
        var rows = await old.ToListAsync(cancellationToken);
        _db.AnalyticsEvents.RemoveRange(rows);
        await _db.SaveChangesAsync(cancellationToken);
        return rows.Count;
    }
}
