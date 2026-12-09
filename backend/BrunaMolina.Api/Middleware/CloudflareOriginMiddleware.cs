using System.Security.Cryptography;
using System.Text;
using BrunaMolina.Api.Configuration;
using BrunaMolina.Api.Security;
using Microsoft.Extensions.Options;

namespace BrunaMolina.Api.Middleware;

/// <summary>
/// "Origem autenticada": com ReverseProxy:CloudflareOriginSecret definido, só aceita
/// requisições que trazem o cabeçalho secreto injetado por uma Transform Rule do
/// Cloudflare. Assim o WAF/limites do Cloudflare não podem ser contornados chamando
/// o endereço direto da Render, e os cabeçalhos CF-* passam a ser confiáveis.
/// /api/health fica liberado para a checagem de saúde da Render (que não passa pelo Cloudflare).
/// </summary>
public sealed class CloudflareOriginMiddleware
{
    private readonly RequestDelegate _next;
    private readonly byte[]? _secret;
    private readonly ILogger<CloudflareOriginMiddleware> _logger;
    private int _warnedMissingSecret;

    public CloudflareOriginMiddleware(
        RequestDelegate next,
        IOptions<ReverseProxyOptions> options,
        ILogger<CloudflareOriginMiddleware> logger)
    {
        _next = next;
        _logger = logger;
        var secret = options.Value.CloudflareOriginSecret;
        _secret = string.IsNullOrWhiteSpace(secret) ? null : Encoding.UTF8.GetBytes(secret.Trim());
    }

    public async Task Invoke(HttpContext context)
    {
        if (_secret is null)
        {
            // Requisições com CF-Connecting-IP indicam que o domínio passa pelo Cloudflare.
            // Sem o segredo, a API não pode confiar nesse cabeçalho e enxerga o IP do
            // Cloudflare: os limites "por IP" (login e eventos) passam a valer para todos
            // os visitantes que chegam pelo mesmo ponto do Cloudflare, e a localização
            // dos visitantes fica vazia. Avisa uma vez por processo.
            if (context.Request.Headers.ContainsKey("CF-Connecting-IP")
                && Interlocked.Exchange(ref _warnedMissingSecret, 1) == 0)
            {
                _logger.LogWarning(
                    "Requisição recebida via Cloudflare, mas ReverseProxy:CloudflareOriginSecret não está " +
                    "configurado. Os limites por IP estão agrupando visitantes pelo IP do Cloudflare e a " +
                    "localização não é registrada. Configure o segredo (docs/CLOUDFLARE.md, seção 2.3).");
            }
            await _next(context);
            return;
        }

        var provided = context.Request.Headers[ReverseProxyOptions.OriginSecretHeader].ToString();
        if (provided.Length > 0
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), _secret))
        {
            ClientRequestInfo.MarkVerifiedCloudflare(context);
            await _next(context);
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api/health"))
        {
            await _next(context);
            return;
        }

        await ProblemResponses.WriteAsync(
            context, StatusCodes.Status403Forbidden, "Acesso negado", "Use o endereço público do site.");
    }
}
