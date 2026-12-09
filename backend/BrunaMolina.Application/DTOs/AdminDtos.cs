namespace BrunaMolina.Application.DTOs;

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record AdminUserResponse(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

public sealed record LoginResponse(AdminUserResponse User);

// ----- Acessos (coleta própria) -------------------------------------------------

public sealed record DailyAccessPointDto(DateOnly Date, int PageViews, int Visits);

public sealed record PageCountDto(string Path, int PageViews);

/// <summary>Origem agregada: "direct", "search", "social" ou "referral".</summary>
public sealed record SourceCountDto(string Source, int Visits);

public sealed record ReferrerCountDto(string Host, int Visits);

/// <summary>Tipo de dispositivo: "mobile", "tablet", "desktop" ou "unknown".</summary>
public sealed record DeviceCountDto(string Device, int PageViews);

public sealed record AccessOverviewDto(
    DateOnly RangeStart,
    DateOnly RangeEnd,
    string TimeZone,
    bool HasData,
    DateTime? LastEventAt,
    int PageViews,
    int Visits,
    int WhatsAppClicks,
    IReadOnlyList<DailyAccessPointDto> Series,
    IReadOnlyList<PageCountDto> TopPages,
    IReadOnlyList<SourceCountDto> Sources,
    IReadOnlyList<ReferrerCountDto> TopReferrers,
    IReadOnlyList<DeviceCountDto> Devices,
    bool IsMock);

public sealed record LocationBreakdownDto(string City, string Region, string Country, int Visits);

public sealed record LocationSummaryDto(IReadOnlyList<LocationBreakdownDto> Entries, bool IsMock);

public sealed record WhatsAppClickEntryDto(DateOnly Date, string Path, string Device, int Count);

public sealed record WhatsAppClicksSummaryDto(
    DateOnly RangeStart,
    DateOnly RangeEnd,
    int Total,
    IReadOnlyList<WhatsAppClickEntryDto> Entries,
    bool IsMock);

// ----- Cloudflare Web Analytics (opcional) ----------------------------------------

public sealed record ExternalCountDto(string Label, int Count);

/// <summary>
/// Resposta da integração opcional com o Cloudflare Web Analytics. Quando
/// <see cref="Configured"/> é falso, <see cref="MissingSettings"/> lista apenas os
/// NOMES das configurações ausentes — nunca valores.
/// </summary>
public sealed record CloudflareAnalyticsDto(
    bool Configured,
    IReadOnlyList<string> MissingSettings,
    DateOnly RangeStart,
    DateOnly RangeEnd,
    int PageViews,
    int Visits,
    double? SampleInterval,
    IReadOnlyList<DailyAccessPointDto> Series,
    IReadOnlyList<ExternalCountDto> TopPages,
    IReadOnlyList<ExternalCountDto> TopReferrers,
    IReadOnlyList<ExternalCountDto> Devices,
    IReadOnlyList<ExternalCountDto> Countries,
    DateTime? FetchedAt)
{
    public static CloudflareAnalyticsDto NotConfigured(PeriodQuery period, IReadOnlyList<string> missing) =>
        new(
            false,
            missing,
            period.From,
            period.To,
            0,
            0,
            null,
            Array.Empty<DailyAccessPointDto>(),
            Array.Empty<ExternalCountDto>(),
            Array.Empty<ExternalCountDto>(),
            Array.Empty<ExternalCountDto>(),
            Array.Empty<ExternalCountDto>(),
            null);
}
