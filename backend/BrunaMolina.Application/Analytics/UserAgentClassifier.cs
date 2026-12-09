using System.Text.RegularExpressions;
using BrunaMolina.Domain.Entities;

namespace BrunaMolina.Application.Analytics;

/// <summary>
/// Usa o user-agent apenas no momento da requisição — ele não é gravado — para
/// (1) não contar robôs/ferramentas como visitas e (2) saber o tipo de dispositivo.
/// </summary>
public static partial class UserAgentClassifier
{
    [GeneratedRegex(
        @"bot|crawl|spider|slurp|preview|facebookexternalhit|whatsapp|telegram|discord|headless|lighthouse|pagespeed|pingdom|uptime|monitor|python|curl|wget|httpclient|okhttp|axios|go-http|java/|libwww|phantomjs|selenium|puppeteer|playwright",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BotPattern();

    [GeneratedRegex(@"ipad|tablet|playbook|silk|kindle|android(?!.*mobile)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TabletPattern();

    [GeneratedRegex(@"mobi|iphone|ipod|android.*mobile|windows phone|opera mini", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MobilePattern();

    /// <summary>Sem user-agent também é tratado como automatizado: navegadores sempre enviam.</summary>
    public static bool IsBot(string? userAgent) =>
        string.IsNullOrWhiteSpace(userAgent) || BotPattern().IsMatch(userAgent);

    public static DeviceType ClassifyDevice(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return DeviceType.Unknown;
        }
        if (TabletPattern().IsMatch(userAgent))
        {
            return DeviceType.Tablet;
        }
        return MobilePattern().IsMatch(userAgent) ? DeviceType.Mobile : DeviceType.Desktop;
    }

    public static string ToName(DeviceType device) => device switch
    {
        DeviceType.Mobile => "mobile",
        DeviceType.Tablet => "tablet",
        DeviceType.Desktop => "desktop",
        _ => "unknown",
    };
}
