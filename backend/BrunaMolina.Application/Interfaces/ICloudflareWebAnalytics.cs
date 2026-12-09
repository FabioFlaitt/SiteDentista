using BrunaMolina.Application.DTOs;

namespace BrunaMolina.Application.Interfaces;

/// <summary>
/// Leitura opcional do Cloudflare Web Analytics (servidor → API do Cloudflare). O
/// token fica só no servidor; o navegador recebe apenas números agregados.
/// </summary>
public interface ICloudflareWebAnalytics
{
    /// <summary>Nomes das configurações ausentes ou inválidas (vazio = configurado).</summary>
    IReadOnlyList<string> MissingSettings { get; }

    Task<CloudflareAnalyticsDto> GetAsync(PeriodQuery period, CancellationToken cancellationToken);
}

/// <summary>Falha ao consultar um provedor externo de métricas (mensagem segura para exibir).</summary>
public sealed class ExternalAnalyticsException : Exception
{
    public ExternalAnalyticsException(string message) : base(message) { }

    public ExternalAnalyticsException() { }

    public ExternalAnalyticsException(string message, Exception innerException)
        : base(message, innerException) { }
}
