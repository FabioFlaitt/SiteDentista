namespace BrunaMolina.Domain.Entities;

/// <summary>
/// Um evento anônimo de navegação (visualização de página ou clique de conversão).
///
/// Minimização de dados (LGPD): não há IP, user-agent, cookie, identificador de
/// visitante nem URL completa de origem. O horário é truncado para a hora cheia,
/// o que basta para séries diárias e dificulta correlacionar um evento a uma pessoa.
/// </summary>
public sealed class AnalyticsEvent
{
    public const int PathMaxLength = 128;
    public const int ReferrerHostMaxLength = 100;
    public const int RegionMaxLength = 64;
    public const int CityMaxLength = 128;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public AnalyticsEventType Type { get; private set; }

    /// <summary>Caminho da página, já normalizado (sem query string nem fragmento).</summary>
    public string Path { get; private set; } = "/";

    /// <summary>Somente o domínio de origem (ex.: "google.com"), apenas no início de uma visita.</summary>
    public string? ReferrerHost { get; private set; }

    /// <summary>Verdadeiro na primeira página vista em uma visita vinda de fora do site.</summary>
    public bool IsEntry { get; private set; }

    public DeviceType Device { get; private set; } = DeviceType.Unknown;
    public string? Country { get; private set; }
    public string? Region { get; private set; }
    public string? City { get; private set; }

    /// <summary>UTC, truncado para a hora cheia.</summary>
    public DateTime OccurredAt { get; private set; }

    private AnalyticsEvent() { }

    public static AnalyticsEvent Create(
        AnalyticsEventType type,
        string path,
        string? referrerHost,
        bool isEntry,
        DeviceType device,
        string? country,
        string? region,
        string? city,
        DateTime occurredAtUtc)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            path = "/";
        }

        var utc = occurredAtUtc.Kind == DateTimeKind.Utc
            ? occurredAtUtc
            : DateTime.SpecifyKind(occurredAtUtc.ToUniversalTime(), DateTimeKind.Utc);

        return new AnalyticsEvent
        {
            Type = type,
            Path = Truncate(path, PathMaxLength)!,
            ReferrerHost = Truncate(referrerHost, ReferrerHostMaxLength),
            IsEntry = type == AnalyticsEventType.PageView && isEntry,
            Device = device,
            Country = country is { Length: 2 } ? country : null,
            Region = Truncate(region, RegionMaxLength),
            City = Truncate(city, CityMaxLength),
            OccurredAt = new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc),
        };
    }

    private static string? Truncate(string? value, int max) =>
        value is null ? null : value.Length > max ? value[..max] : value;
}
