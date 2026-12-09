namespace BrunaMolina.Api.Configuration;

/// <summary>Seção "ReverseProxy": como a API enxerga o cliente atrás de proxies.</summary>
public sealed class ReverseProxyOptions
{
    public const string SectionName = "ReverseProxy";

    /// <summary>
    /// Processa X-Forwarded-For/Proto do balanceador da plataforma (Render). Só use em
    /// hospedagens onde a API não recebe conexões diretas da internet.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Segredo enviado pelo Cloudflare no cabeçalho <see cref="OriginSecretHeader"/>
    /// (Transform Rule). Quando definido: (1) requisições sem ele recebem 403 — o
    /// endereço *.onrender.com deixa de ser um atalho que contorna o WAF; (2) os
    /// cabeçalhos CF-Connecting-IP e CF-IPCountry/CF-Region/CF-IPCity passam a ser
    /// confiáveis. Sem ele, esses cabeçalhos são ignorados (podem ser forjados).
    /// </summary>
    public string? CloudflareOriginSecret { get; set; }

    public const string OriginSecretHeader = "X-Origin-Verify";
}

/// <summary>Seção "RateLimiting" (limites por IP, janela fixa).</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int AuthPermitLimit { get; set; } = 5;
    public int AuthWindowSeconds { get; set; } = 60;
    public int EventsPermitLimit { get; set; } = 60;
    public int EventsWindowSeconds { get; set; } = 60;
}

public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Events = "public-events";
}

/// <summary>Origens do site autorizadas (Cors:AllowedOrigins), usadas por CORS e pela checagem de Origin.</summary>
public sealed class AllowedOrigins
{
    private readonly HashSet<string> _origins;

    public AllowedOrigins(IConfiguration configuration)
    {
        var configured = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        _origins = new HashSet<string>(
            configured.Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.Trim().TrimEnd('/')),
            StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyCollection<string> All => _origins;

    public bool IsAllowed(string? origin) =>
        !string.IsNullOrEmpty(origin) && _origins.Contains(origin.TrimEnd('/'));
}
