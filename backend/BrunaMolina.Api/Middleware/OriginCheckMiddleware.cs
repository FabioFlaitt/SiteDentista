using BrunaMolina.Api.Configuration;

namespace BrunaMolina.Api.Middleware;

/// <summary>
/// Defesa contra CSRF (além do cookie SameSite=Strict): requisições que alteram estado
/// (POST/PUT/PATCH/DELETE) vindas de navegador precisam ter Origin entre as origens
/// autorizadas. Navegadores sempre enviam Origin nesses casos; um Origin ausente só é
/// tolerado fora do endpoint público de eventos (clientes não-navegador não carregam
/// o cookie da vítima, então não há CSRF).
/// </summary>
public sealed class OriginCheckMiddleware
{
    private static readonly PathString EventsPath = new("/api/analytics/events");

    private readonly RequestDelegate _next;
    private readonly AllowedOrigins _origins;

    public OriginCheckMiddleware(RequestDelegate next, AllowedOrigins origins)
    {
        _next = next;
        _origins = origins;
    }

    public async Task Invoke(HttpContext context)
    {
        var method = context.Request.Method;
        var unsafeMethod = HttpMethods.IsPost(method) || HttpMethods.IsPut(method)
            || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

        if (unsafeMethod && context.Request.Path.StartsWithSegments("/api"))
        {
            var origin = context.Request.Headers.Origin.ToString();
            var missing = string.IsNullOrEmpty(origin);
            if ((missing && context.Request.Path.StartsWithSegments(EventsPath))
                || (!missing && !_origins.IsAllowed(origin)))
            {
                await ProblemResponses.WriteAsync(
                    context, StatusCodes.Status403Forbidden, "Origem não permitida", null);
                return;
            }
        }

        await _next(context);
    }
}
