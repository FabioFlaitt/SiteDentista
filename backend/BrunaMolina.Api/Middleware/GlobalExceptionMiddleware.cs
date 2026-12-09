using BrunaMolina.Application.Validation;

namespace BrunaMolina.Api.Middleware;

/// <summary>
/// Converte exceções em respostas problem+json. Só a mensagem de
/// <see cref="AnalyticsValidationException"/> (texto nosso) chega ao cliente; antes,
/// qualquer ArgumentException — inclusive de framework/banco — tinha a mensagem
/// devolvida, o que podia expor detalhes internos.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AnalyticsValidationException ex)
        {
            await ProblemResponses.WriteAsync(context, StatusCodes.Status400BadRequest, "Dados inválidos", ex.Message);
        }
        catch (BadHttpRequestException ex)
        {
            // Ex.: corpo maior que o limite (413) ou JSON malformado.
            await ProblemResponses.WriteAsync(context, ex.StatusCode, "Requisição inválida", null);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Cliente desistiu da requisição; nada a responder.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            await ProblemResponses.WriteAsync(
                context, StatusCodes.Status500InternalServerError, "Erro interno", "Ocorreu um erro inesperado.");
        }
    }
}
