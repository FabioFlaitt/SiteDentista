namespace BrunaMolina.Application.DTOs;

/// <summary>Período de consulta em datas locais (inclusivas).</summary>
public sealed record PeriodQuery(DateOnly From, DateOnly To)
{
    public const int MaxDays = 366;
    public const int DefaultDays = 30;

    /// <summary>
    /// Datas aceitas. Fora disso, as contas com datas (AddDays, conversão para UTC)
    /// estourariam nos extremos do DateOnly e a API responderia 500 em vez de 400.
    /// </summary>
    public static readonly DateOnly MinDate = new(2000, 1, 1);
    public static readonly DateOnly MaxDate = new(2100, 12, 31);

    public int Days => To.DayNumber - From.DayNumber + 1;

    /// <summary>
    /// Valida o período pedido. Sem datas, usa os últimos <see cref="DefaultDays"/> dias
    /// até <paramref name="today"/>.
    /// </summary>
    public static bool TryCreate(
        DateOnly? from,
        DateOnly? to,
        DateOnly today,
        out PeriodQuery period,
        out string? error)
    {
        var end = to ?? today;
        if (end < MinDate || end > MaxDate)
        {
            period = new PeriodQuery(today, today);
            error = "Data final inválida.";
            return false;
        }

        var start = from ?? end.AddDays(-(DefaultDays - 1));
        period = new PeriodQuery(start, end);

        if (start < MinDate || start > MaxDate)
        {
            error = "Data inicial inválida.";
            return false;
        }
        if (start > end)
        {
            error = "A data inicial deve ser anterior ou igual à data final.";
            return false;
        }
        if (period.Days > MaxDays)
        {
            error = $"O período máximo é de {MaxDays} dias.";
            return false;
        }

        error = null;
        return true;
    }
}

/// <summary>
/// Intervalo em UTC equivalente a um período de datas locais, com deslocamento fixo
/// (o Brasil não adota horário de verão desde 2019; America/Sao_Paulo = UTC-3).
/// </summary>
public sealed record AnalyticsRange(DateTime FromUtc, DateTime ToUtcExclusive, int UtcOffsetHours)
{
    public static AnalyticsRange For(PeriodQuery period, int utcOffsetHours) =>
        new(
            LocalMidnightToUtc(period.From, utcOffsetHours),
            LocalMidnightToUtc(period.To.AddDays(1), utcOffsetHours),
            utcOffsetHours);

    public static DateOnly LocalToday(DateTimeOffset utcNow, int utcOffsetHours) =>
        DateOnly.FromDateTime(utcNow.UtcDateTime.AddHours(utcOffsetHours));

    public static string FormatOffset(int utcOffsetHours) =>
        utcOffsetHours >= 0 ? $"UTC+{utcOffsetHours:00}:00" : $"UTC-{-utcOffsetHours:00}:00";

    private static DateTime LocalMidnightToUtc(DateOnly localDate, int utcOffsetHours) =>
        DateTime.SpecifyKind(
            localDate.ToDateTime(TimeOnly.MinValue).AddHours(-utcOffsetHours),
            DateTimeKind.Utc);
}
