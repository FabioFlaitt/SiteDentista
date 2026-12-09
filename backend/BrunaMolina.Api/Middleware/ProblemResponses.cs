using System.Text.Json;

namespace BrunaMolina.Api.Middleware;

internal static class ProblemResponses
{
    public static async Task WriteAsync(HttpContext context, int status, string title, string? detail)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        var problem = new { title, status, detail };
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
