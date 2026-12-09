using System.Net;

namespace BrunaMolina.Api.Security;

/// <summary>
/// IP e localização aproximada do cliente. O IP é usado apenas em memória, para
/// limitar a taxa de requisições — nunca é gravado nem registrado em log.
/// </summary>
public static class ClientRequestInfo
{
    private const string VerifiedItemKey = "bm.cloudflare-verified";

    public static void MarkVerifiedCloudflare(HttpContext context) => context.Items[VerifiedItemKey] = true;

    /// <summary>A requisição passou pelo Cloudflare com o segredo de origem correto.</summary>
    public static bool IsVerifiedCloudflare(HttpContext context) =>
        context.Items.TryGetValue(VerifiedItemKey, out var value) && value is true;

    public static string GetClientIp(HttpContext context)
    {
        if (IsVerifiedCloudflare(context)
            && context.Request.Headers.TryGetValue("CF-Connecting-IP", out var header)
            && IPAddress.TryParse(header.ToString(), out var cloudflareIp))
        {
            return cloudflareIp.ToString();
        }
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    /// <summary>
    /// País/região/cidade vindos do Cloudflare (CF-IPCountry e a Managed Transform
    /// "Add visitor location headers"). Só são lidos de origem verificada.
    /// </summary>
    public static (string? Country, string? Region, string? City) GetGeo(HttpContext context)
    {
        if (!IsVerifiedCloudflare(context))
        {
            return (null, null, null);
        }
        return (Header(context, "CF-IPCountry"), Header(context, "CF-Region"), Header(context, "CF-IPCity"));
    }

    private static string? Header(HttpContext context, string name) =>
        context.Request.Headers.TryGetValue(name, out var values) ? values.ToString() : null;
}
