using FluentAssertions;
using Microsoft.AspNetCore.Hosting;

namespace BrunaMolina.Tests.Integration;

public sealed class HealthEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public HealthEndpointTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Get_Health_ReturnsOk()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/health");
        var body = await response.Content.ReadAsStringAsync();

        response.IsSuccessStatusCode.Should().BeTrue();
        body.Should().Contain("\"status\":\"ok\"");
    }

    [Fact]
    public async Task Get_Health_ReportsTheShortCommitOfTheRunningVersion()
    {
        using var factory = _factory.WithWebHostBuilder(b =>
            b.UseSetting("RENDER_GIT_COMMIT", "0123456789abcdef0123456789abcdef01234567"));
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync("/api/health");

        body.Should().Contain("\"version\":\"0123456789ab\"");
    }
}
