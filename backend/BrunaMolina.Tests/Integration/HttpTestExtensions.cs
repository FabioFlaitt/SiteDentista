using System.Net.Http.Json;

namespace BrunaMolina.Tests.Integration;

internal static class HttpTestExtensions
{
    /// <summary>POST JSON como um navegador faria a partir do site (com cabeçalho Origin).</summary>
    public static Task<HttpResponseMessage> PostFromSiteAsync<T>(
        this HttpClient client,
        string url,
        T body,
        string? origin = TestWebApplicationFactory.AllowedOrigin)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body),
        };
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }
        return client.SendAsync(request);
    }

    public static async Task<HttpClient> CreateLoggedInClientAsync(
        this TestWebApplicationFactory factory,
        string email,
        string password)
    {
        var client = factory.CreateClient();
        var response = await client.PostFromSiteAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        return client;
    }
}
