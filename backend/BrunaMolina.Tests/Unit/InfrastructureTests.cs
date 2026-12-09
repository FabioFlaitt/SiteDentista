using BrunaMolina.Application.DTOs;
using BrunaMolina.Infrastructure.Persistence;
using BrunaMolina.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BrunaMolina.Tests.Unit;

public sealed class PostgresConnectionStringTests
{
    [Fact]
    public void ConvertsRenderStyleUrls()
    {
        var result = PostgresConnectionString.Normalize(
            "postgresql://bruna:s%3Fenh%40@dpg-abc.oregon-postgres.render.com:6543/brunamolina?sslmode=require");

        var builder = new NpgsqlConnectionStringBuilder(result);
        builder.Host.Should().Be("dpg-abc.oregon-postgres.render.com");
        builder.Port.Should().Be(6543);
        builder.Database.Should().Be("brunamolina");
        builder.Username.Should().Be("bruna");
        builder.Password.Should().Be("s?enh@");
        builder.SslMode.Should().Be(SslMode.Require);
    }

    [Fact]
    public void DefaultsPortAndPreferSsl()
    {
        var builder = new NpgsqlConnectionStringBuilder(
            PostgresConnectionString.Normalize("postgres://user:pass@db-host/app"));

        builder.Port.Should().Be(5432);
        builder.SslMode.Should().Be(SslMode.Prefer);
    }

    [Fact]
    public void KeepsKeyValueConnectionStrings()
    {
        const string value = "Host=localhost;Port=5432;Database=x;Username=y;Password=z";

        PostgresConnectionString.Normalize(value).Should().Be(value);
        PostgresConnectionString.Normalize(null).Should().BeEmpty();
    }
}

/// <summary>
/// Garante que as agregações são traduzidas para SQL pelo Npgsql (e não falham em
/// tempo de execução no PostgreSQL). ToQueryString compila a consulta sem conectar.
/// </summary>
public sealed class NpgsqlQueryTranslationTests : IDisposable
{
    private readonly AppDbContext _db = new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=translation_only;Username=x;Password=y")
            .Options);

    private static readonly AnalyticsRange Range =
        AnalyticsRange.For(new PeriodQuery(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)), -3);

    public void Dispose() => _db.Dispose();

    [Fact]
    public void DailyPageViews_GroupsInTheDatabase()
    {
        var sql = AnalyticsQueries.DailyPageViews(_db.AnalyticsEvents, Range).ToQueryString();

        sql.Should().Contain("GROUP BY").And.Contain("analytics_events");
    }

    [Fact]
    public void AllAggregations_AreTranslatable()
    {
        var events = _db.AnalyticsEvents;
        var act = () => new[]
        {
            AnalyticsQueries.TopPages(events, Range, 10).ToQueryString(),
            AnalyticsQueries.EntryReferrers(events, Range).ToQueryString(),
            AnalyticsQueries.PageViewsByDevice(events, Range).ToQueryString(),
            AnalyticsQueries.Locations(events, Range, 50).ToQueryString(),
            AnalyticsQueries.WhatsAppClicks(events, Range).ToQueryString(),
        };

        act.Should().NotThrow();
        act().Should().OnlyContain(sql => sql.Contains("GROUP BY"));
    }
}
