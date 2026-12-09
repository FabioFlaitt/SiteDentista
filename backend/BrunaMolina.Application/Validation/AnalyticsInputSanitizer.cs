using System.Text.RegularExpressions;
using BrunaMolina.Domain.Entities;

namespace BrunaMolina.Application.Validation;

/// <summary>
/// Normaliza o que vem do navegador antes de gravar. O endpoint de eventos é público,
/// então tudo aqui parte do princípio de que a entrada pode ser hostil: só passa o que
/// tem formato de caminho de página ou de domínio, e nada que identifique a pessoa.
/// </summary>
public static partial class AnalyticsInputSanitizer
{
    [GeneratedRegex("^/[a-z0-9/_.-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex AllowedPath();

    [GeneratedRegex("/{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex RepeatedSlashes();

    /// <summary>
    /// Mantém só o caminho (sem query string nem fragmento, que podem conter dados
    /// pessoais), em minúsculas, sem barra final e com caracteres seguros.
    /// </summary>
    public static bool TryNormalizePath(string? raw, out string normalized)
    {
        normalized = "/";
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var value = raw.Trim();
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var absolute))
            {
                return false;
            }
            value = absolute.AbsolutePath;
        }

        var cut = value.IndexOfAny(['?', '#']);
        if (cut >= 0)
        {
            value = value[..cut];
        }

        value = RepeatedSlashes().Replace(value.ToLowerInvariant(), "/");
        if (value.Length > 1)
        {
            value = value.TrimEnd('/');
        }
        if (value.Length == 0)
        {
            value = "/";
        }

        if (value.Length > AnalyticsEvent.PathMaxLength || !AllowedPath().IsMatch(value) || value.Contains(".."))
        {
            return false;
        }

        normalized = value;
        return true;
    }

    /// <summary>
    /// Reduz uma URL de origem ao domínio (ex.: "https://www.google.com/search?q=..." →
    /// "google.com"). Endereços IP, domínios inválidos e o próprio site viram null.
    /// </summary>
    public static string? NormalizeReferrerHost(string? referrer, IReadOnlyCollection<string> siteHosts)
    {
        if (string.IsNullOrWhiteSpace(referrer))
        {
            return null;
        }

        var value = referrer.Trim();
        string host;
        if (value.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }
            host = uri.Host;
        }
        else
        {
            var slash = value.IndexOf('/', StringComparison.Ordinal);
            host = slash >= 0 ? value[..slash] : value;
        }

        host = host.Trim().TrimEnd('.').ToLowerInvariant();
        if (Uri.CheckHostName(host) != UriHostNameType.Dns || !host.Contains('.'))
        {
            return null;
        }

        var bare = StripWww(host);
        if (bare.Length > AnalyticsEvent.ReferrerHostMaxLength)
        {
            return null;
        }

        foreach (var siteHost in siteHosts)
        {
            if (string.Equals(StripWww(siteHost.ToLowerInvariant()), bare, StringComparison.Ordinal))
            {
                return null;
            }
        }

        return bare;
    }

    /// <summary>Código de país ISO de 2 letras vindo do CDN ("XX"/"T1" = desconhecido/Tor).</summary>
    public static string? NormalizeCountry(string? value)
    {
        if (value is not { Length: 2 })
        {
            return null;
        }
        var upper = value.ToUpperInvariant();
        if (upper is "XX" or "T1" || !char.IsAsciiLetter(upper[0]) || !char.IsAsciiLetter(upper[1]))
        {
            return null;
        }
        return upper;
    }

    /// <summary>Texto curto (região/cidade) sem caracteres de controle.</summary>
    public static string? NormalizeLabel(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        var clean = new string(value.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length == 0)
        {
            return null;
        }
        return clean.Length > maxLength ? clean[..maxLength] : clean;
    }

    private static string StripWww(string host) =>
        host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
}
