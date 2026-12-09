using BrunaMolina.Api.Configuration;
using BrunaMolina.Api.Security;
using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BrunaMolina.Api.Controllers;

[ApiController]
[Route("api/analytics")]
[AllowAnonymous]
public sealed class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;

    public AnalyticsController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    /// <summary>
    /// Endpoint público usado pela SPA para registrar visualizações e cliques. Não aceita
    /// identificadores do cliente: tipo de dispositivo e localização são derivados no
    /// servidor, e nada que identifique a pessoa é gravado.
    /// </summary>
    [HttpPost("events")]
    [EnableRateLimiting(RateLimitPolicies.Events)]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> CreateEvent([FromBody] AnalyticsEventRequest request, CancellationToken ct)
    {
        // Global Privacy Control: o navegador pediu para não ser medido.
        if (Request.Headers.TryGetValue("Sec-GPC", out var gpc) && gpc.ToString() == "1")
        {
            return Accepted();
        }

        var (country, region, city) = ClientRequestInfo.GetGeo(HttpContext);
        var context = new AnalyticsRequestContext(Request.Headers.UserAgent.ToString(), country, region, city);

        await _analytics.RecordEventAsync(request, context, ct);
        return Accepted();
    }
}
