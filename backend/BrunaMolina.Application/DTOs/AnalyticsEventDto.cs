using BrunaMolina.Domain.Entities;

namespace BrunaMolina.Application.DTOs;

/// <summary>
/// Payload sent by the public SPA when a tracked event happens.
/// Device type and location are never taken from the client: the server derives them.
/// </summary>
public sealed record AnalyticsEventRequest
{
    public required string Type { get; init; }
    public required string Path { get; init; }

    /// <summary>
    /// Domínio (ou URL) de onde a visita veio. Só é considerado quando <see cref="Entry"/>
    /// é verdadeiro, e apenas o domínio é armazenado.
    /// </summary>
    public string? Referrer { get; init; }

    /// <summary>Primeira página de uma visita vinda de fora do site.</summary>
    public bool? Entry { get; init; }

    public bool TryMapType(out AnalyticsEventType mapped)
    {
        mapped = AnalyticsEventType.PageView;
        return Type switch
        {
            "whatsapp_click" => Set(ref mapped, AnalyticsEventType.WhatsAppClick),
            "page_view" => Set(ref mapped, AnalyticsEventType.PageView),
            "service_inquiry" => Set(ref mapped, AnalyticsEventType.ServiceInquiry),
            "maps_click" => Set(ref mapped, AnalyticsEventType.MapsClick),
            _ => false,
        };

        static bool Set(ref AnalyticsEventType target, AnalyticsEventType value)
        {
            target = value;
            return true;
        }
    }
}

/// <summary>
/// Dados da requisição usados de forma transitória para classificar o evento. O
/// user-agent serve só para descartar robôs e identificar o tipo de dispositivo; ele
/// não é armazenado. A localização só vem preenchida quando a origem é confiável
/// (Cloudflare verificado).
/// </summary>
public sealed record AnalyticsRequestContext(
    string? UserAgent,
    string? Country,
    string? Region,
    string? City);
