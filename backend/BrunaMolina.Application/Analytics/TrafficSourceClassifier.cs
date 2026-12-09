namespace BrunaMolina.Application.Analytics;

/// <summary>Agrupa o domínio de origem de uma visita em categorias amplas.</summary>
public static class TrafficSourceClassifier
{
    public const string Direct = "direct";
    public const string Search = "search";
    public const string Social = "social";
    public const string Referral = "referral";

    public static readonly IReadOnlyList<string> AllSources = [Direct, Search, Social, Referral];

    private static readonly string[] SearchHosts =
    [
        "google.", "bing.com", "duckduckgo.com", "search.yahoo.", "yahoo.com", "ecosia.org",
        "yandex.", "baidu.com", "search.brave.com", "startpage.com", "qwant.com",
    ];

    private static readonly string[] SocialHosts =
    [
        "facebook.com", "fb.com", "fb.me", "instagram.com", "threads.net", "whatsapp.com", "wa.me",
        "t.co", "twitter.com", "x.com", "linkedin.com", "lnkd.in", "youtube.com", "youtu.be",
        "tiktok.com", "pinterest.", "linktr.ee", "telegram.org", "t.me", "reddit.com",
    ];

    /// <summary>
    /// Apps Android enviam a origem como "android-app://pacote/"; o navegador entrega o
    /// nome do pacote como domínio. Conferidos antes dos padrões acima, porque
    /// "com.google.android.gm" (Gmail) casaria com "google.".
    /// </summary>
    private static readonly Dictionary<string, string> AndroidApps = new(StringComparer.Ordinal)
    {
        ["com.google.android.googlequicksearchbox"] = Search, // app Google / Discover
        ["com.google.android.gm"] = Referral,                 // Gmail
        ["com.google.android.apps.maps"] = Referral,          // Google Maps
        ["com.google.android.youtube"] = Social,
        ["com.facebook.katana"] = Social,
        ["com.facebook.lite"] = Social,
        ["com.instagram.android"] = Social,
        ["com.instagram.barcelona"] = Social,                 // Threads
        ["com.whatsapp"] = Social,
        ["com.whatsapp.w4b"] = Social,
        ["com.linkedin.android"] = Social,
        ["com.twitter.android"] = Social,
        ["com.zhiliaoapp.musically"] = Social,                // TikTok
        ["com.pinterest"] = Social,
        ["com.reddit.frontpage"] = Social,
        ["org.telegram.messenger"] = Social,
    };

    /// <summary>null/vazio = acesso direto (digitado, favorito, app que não envia origem).</summary>
    public static string Classify(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return Direct;
        }
        if (AndroidApps.TryGetValue(host, out var appSource))
        {
            return appSource;
        }
        if (host.StartsWith("com.google.android.", StringComparison.Ordinal))
        {
            return Referral; // outros apps do Google não são busca
        }
        if (Matches(host, SearchHosts))
        {
            return Search;
        }
        return Matches(host, SocialHosts) ? Social : Referral;
    }

    private static bool Matches(string host, string[] patterns)
    {
        foreach (var pattern in patterns)
        {
            if (pattern.EndsWith('.'))
            {
                // "google." cobre google.com, google.com.br, news.google.com...
                if (host.StartsWith(pattern, StringComparison.Ordinal)
                    || host.Contains("." + pattern, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            else if (host == pattern || host.EndsWith("." + pattern, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
