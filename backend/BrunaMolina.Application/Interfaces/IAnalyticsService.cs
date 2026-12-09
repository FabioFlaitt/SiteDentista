using BrunaMolina.Application.DTOs;

namespace BrunaMolina.Application.Interfaces;

public interface IAnalyticsService
{
    /// <summary>Grava o evento. Retorna false quando ele é descartado (ex.: robô).</summary>
    Task<bool> RecordEventAsync(
        AnalyticsEventRequest request,
        AnalyticsRequestContext context,
        CancellationToken cancellationToken);

    Task<AccessOverviewDto> GetOverviewAsync(PeriodQuery query, CancellationToken cancellationToken);
    Task<LocationSummaryDto> GetLocationSummaryAsync(PeriodQuery query, CancellationToken cancellationToken);
    Task<WhatsAppClicksSummaryDto> GetWhatsAppClicksAsync(PeriodQuery query, CancellationToken cancellationToken);

    /// <summary>Remove eventos além do prazo de retenção. Retorna quantos foram apagados.</summary>
    Task<int> ApplyRetentionAsync(CancellationToken cancellationToken);

    /// <summary>"Hoje" no fuso configurado.</summary>
    DateOnly LocalToday();
}
