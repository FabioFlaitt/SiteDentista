using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Interfaces;
using BrunaMolina.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrunaMolina.Api.Controllers;

/// <summary>
/// Métricas do painel. Exige sessão válida E o papel Admin (verificado no servidor em
/// cada requisição). Só devolve agregados: nenhum IP, user-agent ou evento individual.
/// </summary>
[ApiController]
[Route("api/admin/analytics")]
[Authorize(Policy = AuthorizationPolicies.Admin)]
public sealed class AdminAnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;
    private readonly ICloudflareWebAnalytics _cloudflare;

    public AdminAnalyticsController(IAnalyticsService analytics, ICloudflareWebAnalytics cloudflare)
    {
        _analytics = analytics;
        _cloudflare = cloudflare;
    }

    /// <summary>Visualizações, visitas, páginas mais vistas, origens e dispositivos.</summary>
    [HttpGet("overview")]
    public async Task<ActionResult<AccessOverviewDto>> Overview(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!TryGetPeriod(from, to, out var period, out var invalid))
        {
            return invalid;
        }
        return Ok(await _analytics.GetOverviewAsync(period, ct));
    }

    [HttpGet("locations")]
    public async Task<ActionResult<LocationSummaryDto>> Locations(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!TryGetPeriod(from, to, out var period, out var invalid))
        {
            return invalid;
        }
        return Ok(await _analytics.GetLocationSummaryAsync(period, ct));
    }

    [HttpGet("whatsapp-clicks")]
    public async Task<ActionResult<WhatsAppClicksSummaryDto>> WhatsAppClicks(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!TryGetPeriod(from, to, out var period, out var invalid))
        {
            return invalid;
        }
        return Ok(await _analytics.GetWhatsAppClicksAsync(period, ct));
    }

    /// <summary>
    /// Cloudflare Web Analytics (opcional). Sem configuração: 200 com configured=false e
    /// a lista dos NOMES das variáveis que faltam. Falha no Cloudflare: 502.
    /// </summary>
    [HttpGet("cloudflare")]
    public async Task<ActionResult<CloudflareAnalyticsDto>> Cloudflare(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!TryGetPeriod(from, to, out var period, out var invalid))
        {
            return invalid;
        }
        try
        {
            return Ok(await _cloudflare.GetAsync(period, ct));
        }
        catch (ExternalAnalyticsException ex)
        {
            return Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Falha ao consultar o Cloudflare",
                detail: ex.Message);
        }
    }

    private bool TryGetPeriod(DateOnly? from, DateOnly? to, out PeriodQuery period, out ActionResult invalid)
    {
        if (PeriodQuery.TryCreate(from, to, _analytics.LocalToday(), out period, out var error))
        {
            invalid = null!;
            return true;
        }
        invalid = Problem(statusCode: StatusCodes.Status400BadRequest, title: "Período inválido", detail: error);
        return false;
    }
}
