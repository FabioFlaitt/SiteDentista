using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BrunaMolina.Infrastructure.Analytics;

/// <summary>Seção "Cloudflare:WebAnalytics". Valores vêm só de variáveis de ambiente.</summary>
public sealed class CloudflareWebAnalyticsOptions
{
    public const string SectionName = "Cloudflare:WebAnalytics";

    /// <summary>Token de API com permissão somente leitura "Account Analytics: Read".</summary>
    public string? ApiToken { get; set; }

    /// <summary>ID da conta Cloudflare (32 caracteres hexadecimais).</summary>
    public string? AccountId { get; set; }

    /// <summary>Site tag do site no Web Analytics.</summary>
    public string? SiteTag { get; set; }

    public string GraphQlEndpoint { get; set; } = "https://api.cloudflare.com/client/v4/graphql";

    public int CacheMinutes { get; set; } = 5;
}

/// <summary>
/// Consulta o Cloudflare Web Analytics (dataset RUM <c>rumPageloadEventsAdaptiveGroups</c>)
/// pela API GraphQL. Sem as três configurações, responde "não configurado" — sem
/// chamar a API e sem inventar números.
/// </summary>
public sealed partial class CloudflareWebAnalyticsClient : ICloudflareWebAnalytics
{
    private const string SettingsPrefix = "Cloudflare:WebAnalytics:";

    private readonly HttpClient _http;
    private readonly CloudflareWebAnalyticsOptions _options;
    private readonly IMemoryCache _cache;
    private readonly TimeProvider _time;
    private readonly ILogger<CloudflareWebAnalyticsClient> _logger;

    public CloudflareWebAnalyticsClient(
        HttpClient http,
        IOptions<CloudflareWebAnalyticsOptions> options,
        IMemoryCache cache,
        TimeProvider time,
        ILogger<CloudflareWebAnalyticsClient> logger)
    {
        _http = http;
        _options = options.Value;
        _cache = cache;
        _time = time;
        _logger = logger;
    }

    [GeneratedRegex("^[a-f0-9]{32}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AccountIdFormat();

    [GeneratedRegex("^[A-Za-z0-9]{8,64}$", RegexOptions.CultureInvariant)]
    private static partial Regex SiteTagFormat();

    public IReadOnlyList<string> MissingSettings
    {
        get
        {
            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(_options.ApiToken))
            {
                missing.Add(SettingsPrefix + nameof(CloudflareWebAnalyticsOptions.ApiToken));
            }
            if (_options.AccountId is null || !AccountIdFormat().IsMatch(_options.AccountId))
            {
                missing.Add(SettingsPrefix + nameof(CloudflareWebAnalyticsOptions.AccountId));
            }
            if (_options.SiteTag is null || !SiteTagFormat().IsMatch(_options.SiteTag))
            {
                missing.Add(SettingsPrefix + nameof(CloudflareWebAnalyticsOptions.SiteTag));
            }
            return missing;
        }
    }

    public async Task<CloudflareAnalyticsDto> GetAsync(PeriodQuery period, CancellationToken cancellationToken)
    {
        var missing = MissingSettings;
        if (missing.Count > 0)
        {
            return CloudflareAnalyticsDto.NotConfigured(period, missing);
        }

        var key = $"cloudflare-web-analytics:{period.From:yyyy-MM-dd}:{period.To:yyyy-MM-dd}";
        if (_cache.TryGetValue(key, out CloudflareAnalyticsDto? cached) && cached is not null)
        {
            return cached;
        }

        var result = await FetchAsync(period, cancellationToken);
        _cache.Set(key, result, TimeSpan.FromMinutes(Math.Max(1, _options.CacheMinutes)));
        return result;
    }

    private async Task<CloudflareAnalyticsDto> FetchAsync(PeriodQuery period, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow().UtcDateTime;

        // O Cloudflare limita o intervalo de cada consulta (maxDuration) e a idade dos
        // dados (notOlderThan) conforme o plano. Períodos longos ficariam com erro: em vez
        // disso, consulta só a parte mais recente que cabe nos limites e informa o
        // intervalo efetivo em RangeStart/RangeEnd.
        var limits = await GetLimitsAsync(cancellationToken);
        var range = ClampToLimits(period.From, period.To, limits, now);
        if (range is null)
        {
            return Empty(period.From, period.To, now);
        }
        var (from, to) = range.Value;

        // Datas do Cloudflare são em UTC: consulta o dia inteiro em UTC.
        var fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = to.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);
        var query = BuildQuery(_options.AccountId!, _options.SiteTag!, fromUtc, toUtc);

        using var document = await PostAsync(query, cancellationToken);
        return Map(document.RootElement, new PeriodQuery(from, to), now, _logger);
    }

    private async Task<JsonDocument> PostAsync(string query, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.GraphQlEndpoint)
        {
            Content = JsonContent.Create(new { query }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiToken);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Cloudflare GraphQL indisponível: {Error}", ex.GetType().Name);
            throw new ExternalAnalyticsException("Não foi possível contatar a API do Cloudflare.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Cloudflare GraphQL respondeu HTTP {Status}.", (int)response.StatusCode);
                throw new ExternalAnalyticsException(
                    $"A API do Cloudflare respondeu HTTP {(int)response.StatusCode}. Confira o token e as permissões.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            try
            {
                return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            }
            catch (JsonException ex)
            {
                // Ex.: página de erro em HTML de um proxy no caminho.
                _logger.LogWarning("Cloudflare GraphQL devolveu uma resposta que não é JSON.");
                throw new ExternalAnalyticsException("A API do Cloudflare devolveu uma resposta inesperada.", ex);
            }
        }
    }

    /// <summary>Limites do dataset RUM no plano da conta, em segundos (null = desconhecido).</summary>
    internal sealed record DatasetLimits(long? MaxDurationSeconds, long? NotOlderThanSeconds)
    {
        public static readonly DatasetLimits Unknown = new(null, null);
    }

    private async Task<DatasetLimits> GetLimitsAsync(CancellationToken cancellationToken)
    {
        var key = $"cloudflare-web-analytics:limits:{_options.AccountId}";
        if (_cache.TryGetValue(key, out DatasetLimits? cached) && cached is not null)
        {
            return cached;
        }

        DatasetLimits limits;
        TimeSpan lifetime;
        try
        {
            using var document = await PostAsync(BuildLimitsQuery(_options.AccountId!), cancellationToken);
            limits = ParseLimits(document.RootElement);
            lifetime = TimeSpan.FromHours(6);
        }
        catch (Exception ex) when (ex is ExternalAnalyticsException or JsonException)
        {
            // Sem os limites, segue com o período pedido; se o Cloudflare recusar, a
            // consulta principal devolve o erro legível de sempre.
            limits = DatasetLimits.Unknown;
            lifetime = TimeSpan.FromMinutes(Math.Max(1, _options.CacheMinutes));
        }
        _cache.Set(key, limits, lifetime);
        return limits;
    }

    internal static string BuildLimitsQuery(string accountTag) => $$"""
        query {
          viewer {
            accounts(filter: { accountTag: "{{accountTag}}" }) {
              settings { rumPageloadEventsAdaptiveGroups { maxDuration notOlderThan } }
            }
          }
        }
        """;

    internal static DatasetLimits ParseLimits(JsonElement root)
    {
        if (!TryGetObject(root, "data", out var data)
            || !TryGetObject(data, "viewer", out var viewer)
            || !viewer.TryGetProperty("accounts", out var accounts)
            || accounts.ValueKind != JsonValueKind.Array
            || accounts.GetArrayLength() == 0
            || !TryGetObject(accounts[0], "settings", out var settings)
            || !TryGetObject(settings, "rumPageloadEventsAdaptiveGroups", out var dataset))
        {
            return DatasetLimits.Unknown;
        }
        return new DatasetLimits(Seconds(dataset, "maxDuration"), Seconds(dataset, "notOlderThan"));

        static long? Seconds(JsonElement obj, string name) =>
            obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
            && v.TryGetInt64(out var n) && n > 0 ? n : null;
    }

    /// <summary>
    /// Ajusta [from, to] (dias inteiros em UTC) aos limites: descarta dias antigos demais
    /// e, se o intervalo ainda for longo demais, mantém os dias mais recentes. Null quando
    /// nenhum dia do período pode ser consultado.
    /// </summary>
    internal static (DateOnly From, DateOnly To)? ClampToLimits(
        DateOnly from, DateOnly to, DatasetLimits limits, DateTime nowUtc)
    {
        if (limits.NotOlderThanSeconds is { } notOlderThan)
        {
            // Primeiro dia cuja meia-noite (UTC) ainda está dentro da retenção.
            var oldest = nowUtc.AddSeconds(-notOlderThan);
            var earliest = DateOnly.FromDateTime(oldest);
            if (earliest.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) < oldest)
            {
                earliest = earliest.AddDays(1);
            }
            if (from < earliest)
            {
                from = earliest;
            }
        }

        if (limits.MaxDurationSeconds is { } maxDuration)
        {
            // Cada dia consultado cobre 00:00:00–23:59:59, ou seja, dias*86400 - 1 segundos.
            var maxDays = (int)Math.Max(1, Math.Min(int.MaxValue, (maxDuration + 1) / 86400));
            var days = to.DayNumber - from.DayNumber + 1;
            if (days > maxDays)
            {
                from = to.AddDays(-(maxDays - 1));
            }
        }

        return from > to ? null : (from, to);
    }

    private static CloudflareAnalyticsDto Empty(DateOnly from, DateOnly to, DateTime fetchedAt) =>
        new(
            true,
            Array.Empty<string>(),
            from,
            to,
            0,
            0,
            null,
            Array.Empty<DailyAccessPointDto>(),
            Array.Empty<ExternalCountDto>(),
            Array.Empty<ExternalCountDto>(),
            Array.Empty<ExternalCountDto>(),
            Array.Empty<ExternalCountDto>(),
            fetchedAt);

    internal static string BuildQuery(string accountTag, string siteTag, DateTime fromUtc, DateTime toUtc)
    {
        // Os valores entram literalmente na consulta, mas só depois de validados
        // (hexadecimal/alfanumérico e datas geradas aqui), então não há injeção.
        var from = fromUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        var to = toUtc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        var filter = $"{{ AND: [{{ datetime_geq: \"{from}\", datetime_leq: \"{to}\" }}, {{ siteTag: \"{siteTag}\" }}] }}";

        return $$"""
            query {
              viewer {
                accounts(filter: { accountTag: "{{accountTag}}" }) {
                  total: rumPageloadEventsAdaptiveGroups(filter: {{filter}}, limit: 1) { count sum { visits } avg { sampleInterval } }
                  series: rumPageloadEventsAdaptiveGroups(filter: {{filter}}, limit: 400, orderBy: [date_ASC]) { count sum { visits } dimensions { date } }
                  topPaths: rumPageloadEventsAdaptiveGroups(filter: {{filter}}, limit: 10, orderBy: [count_DESC]) { count dimensions { metric: requestPath } }
                  topReferers: rumPageloadEventsAdaptiveGroups(filter: {{filter}}, limit: 10, orderBy: [count_DESC]) { count sum { visits } dimensions { metric: refererHost } }
                  devices: rumPageloadEventsAdaptiveGroups(filter: {{filter}}, limit: 10, orderBy: [count_DESC]) { count dimensions { metric: deviceType } }
                  countries: rumPageloadEventsAdaptiveGroups(filter: {{filter}}, limit: 10, orderBy: [count_DESC]) { count dimensions { metric: countryName } }
                }
              }
            }
            """;
    }

    internal static CloudflareAnalyticsDto Map(JsonElement root, PeriodQuery period, DateTime fetchedAt, ILogger logger)
    {
        if (root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("errors", out var errors)
            && errors.ValueKind == JsonValueKind.Array
            && errors.GetArrayLength() > 0)
        {
            var message = errors[0].ValueKind == JsonValueKind.Object
                && errors[0].TryGetProperty("message", out var m)
                && m.ValueKind == JsonValueKind.String
                    ? m.GetString()
                    : null;
            message = string.IsNullOrWhiteSpace(message) ? "erro desconhecido" : Shorten(message, 200);
            logger.LogWarning("Cloudflare GraphQL retornou erro: {Message}", message);
            throw new ExternalAnalyticsException($"O Cloudflare recusou a consulta: {message}");
        }

        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Object
            || !data.TryGetProperty("viewer", out var viewer)
            || viewer.ValueKind != JsonValueKind.Object
            || !viewer.TryGetProperty("accounts", out var accounts)
            || accounts.ValueKind != JsonValueKind.Array
            || accounts.GetArrayLength() == 0)
        {
            throw new ExternalAnalyticsException(
                "A conta informada não foi encontrada ou o token não tem a permissão Account Analytics: Read.");
        }

        var account = accounts[0];
        var total = Rows(account, "total").FirstOrDefault();
        double? sampleInterval = null;
        if (TryGetObject(total, "avg", out var avg)
            && avg.TryGetProperty("sampleInterval", out var si)
            && si.ValueKind == JsonValueKind.Number)
        {
            sampleInterval = si.GetDouble();
        }

        var series = Rows(account, "series")
            .Select(r => (Date: DateOnly.TryParse(Dimension(r, "date"), CultureInfo.InvariantCulture, out var d) ? d : (DateOnly?)null, Row: r))
            .Where(x => x.Date is not null)
            .Select(x => new DailyAccessPointDto(x.Date!.Value, Count(x.Row), Visits(x.Row)))
            .ToList();

        return new CloudflareAnalyticsDto(
            true,
            Array.Empty<string>(),
            period.From,
            period.To,
            total.ValueKind == JsonValueKind.Object ? Count(total) : 0,
            total.ValueKind == JsonValueKind.Object ? Visits(total) : 0,
            sampleInterval,
            series,
            Labeled(account, "topPaths", Count),
            Labeled(account, "topReferers", r => Visits(r) > 0 ? Visits(r) : Count(r), emptyLabel: "(direto)"),
            Labeled(account, "devices", Count, emptyLabel: "unknown"),
            Labeled(account, "countries", Count, emptyLabel: "?"),
            fetchedAt);
    }

    private static IReadOnlyList<ExternalCountDto> Labeled(
        JsonElement account, string alias, Func<JsonElement, int> value, string emptyLabel = "")
    {
        return Rows(account, alias)
            .Select(r =>
            {
                var label = Dimension(r, "metric");
                return new ExternalCountDto(string.IsNullOrWhiteSpace(label) ? emptyLabel : Shorten(label, 120), value(r));
            })
            .Where(x => x.Label.Length > 0)
            .ToList();
    }

    // GraphQL pode trazer null (ou outro tipo) em qualquer campo: toda leitura confere o
    // tipo antes, porque TryGetProperty/TryGetInt64 lançam exceção no tipo errado.
    private static bool TryGetObject(JsonElement parent, string name, out JsonElement value)
    {
        value = default;
        return parent.ValueKind == JsonValueKind.Object
            && parent.TryGetProperty(name, out value)
            && value.ValueKind == JsonValueKind.Object;
    }

    private static IEnumerable<JsonElement> Rows(JsonElement account, string alias) =>
        account.ValueKind == JsonValueKind.Object
        && account.TryGetProperty(alias, out var rows)
        && rows.ValueKind == JsonValueKind.Array
            ? rows.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.Object)
            : Enumerable.Empty<JsonElement>();

    private static string? Dimension(JsonElement row, string name) =>
        TryGetObject(row, "dimensions", out var dims) && dims.TryGetProperty(name, out var value)
            ? value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Null => null,
                _ => value.ToString(),
            }
            : null;

    private static int Count(JsonElement row) =>
        row.ValueKind == JsonValueKind.Object
        && row.TryGetProperty("count", out var count)
        && count.ValueKind == JsonValueKind.Number
        && count.TryGetInt64(out var n)
            ? Clamp(n)
            : 0;

    private static int Visits(JsonElement row) =>
        TryGetObject(row, "sum", out var sum)
        && sum.TryGetProperty("visits", out var visits)
        && visits.ValueKind == JsonValueKind.Number
        && visits.TryGetInt64(out var n)
            ? Clamp(n)
            : 0;

    private static int Clamp(long value) => (int)Math.Clamp(value, 0, int.MaxValue);

    private static string Shorten(string value, int max) => value.Length > max ? value[..max] : value;
}
