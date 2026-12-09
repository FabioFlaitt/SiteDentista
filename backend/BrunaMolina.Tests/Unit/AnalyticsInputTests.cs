using System.Globalization;
using BrunaMolina.Application.Analytics;
using BrunaMolina.Application.DTOs;
using BrunaMolina.Application.Validation;
using BrunaMolina.Domain.Entities;
using FluentAssertions;

namespace BrunaMolina.Tests.Unit;

public sealed class AnalyticsInputTests
{
    private static readonly string[] SiteHosts = ["www.drabrunamolina.com.br", "localhost"];

    [Theory]
    [InlineData("/", "/")]
    [InlineData("/Servicos/", "/servicos")]
    [InlineData("/contato?nome=Ana&tel=1699999", "/contato")]
    [InlineData("/sobre#formacao", "/sobre")]
    [InlineData("//sobre//", "/sobre")]
    [InlineData("https://www.drabrunamolina.com.br/localizacao?x=1", "/localizacao")]
    [InlineData("/admin/login", "/admin/login")]
    public void NormalizePath_KeepsOnlyASafePath(string raw, string expected)
    {
        AnalyticsInputSanitizer.TryNormalizePath(raw, out var path).Should().BeTrue();
        path.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sobre")]
    [InlineData("/<script>")]
    [InlineData("/servi%C3%A7os")]
    [InlineData("/../etc/passwd")]
    [InlineData("javascript:alert(1)")]
    public void NormalizePath_RejectsUnexpectedInput(string raw)
    {
        AnalyticsInputSanitizer.TryNormalizePath(raw, out _).Should().BeFalse();
    }

    [Fact]
    public void NormalizePath_RejectsVeryLongPaths()
    {
        AnalyticsInputSanitizer.TryNormalizePath("/" + new string('a', AnalyticsEvent.PathMaxLength + 1), out _)
            .Should().BeFalse();
    }

    [Theory]
    [InlineData("https://www.google.com/search?q=dentista", "google.com")]
    [InlineData("https://l.instagram.com/?u=https%3A%2F%2Fx", "l.instagram.com")]
    [InlineData("google.com.br", "google.com.br")]
    [InlineData("WWW.Bing.com/", "bing.com")]
    public void NormalizeReferrer_KeepsOnlyTheDomain(string referrer, string expected)
    {
        AnalyticsInputSanitizer.NormalizeReferrerHost(referrer, SiteHosts).Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://www.drabrunamolina.com.br/sobre")]
    [InlineData("http://localhost:4200/")]
    [InlineData("https://192.168.0.10/painel")]
    [InlineData("android-app://com.google.android.gm/")]
    [InlineData("not a host")]
    public void NormalizeReferrer_DropsInternalInvalidOrIpReferrers(string? referrer)
    {
        AnalyticsInputSanitizer.NormalizeReferrerHost(referrer, SiteHosts).Should().BeNull();
    }

    [Theory]
    [InlineData("br", "BR")]
    [InlineData("XX", null)]
    [InlineData("T1", null)]
    [InlineData("BRA", null)]
    [InlineData("1A", null)]
    public void NormalizeCountry_AcceptsOnlyIsoCodes(string value, string? expected)
    {
        AnalyticsInputSanitizer.NormalizeCountry(value).Should().Be(expected);
    }

    [Theory]
    [InlineData(null, "direct")]
    [InlineData("google.com.br", "search")]
    [InlineData("news.google.com", "search")]
    [InlineData("duckduckgo.com", "search")]
    [InlineData("l.instagram.com", "social")]
    [InlineData("m.facebook.com", "social")]
    [InlineData("linktr.ee", "social")]
    [InlineData("doctoralia.com.br", "referral")]
    [InlineData("com.google.android.googlequicksearchbox", "search")]
    [InlineData("com.google.android.gm", "referral")]
    [InlineData("com.google.android.apps.docs", "referral")]
    [InlineData("com.instagram.android", "social")]
    [InlineData("com.whatsapp", "social")]
    public void TrafficSource_IsClassifiedByDomain(string? host, string expected)
    {
        TrafficSourceClassifier.Classify(host).Should().Be(expected);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 Mobile/15E148", DeviceType.Mobile)]
    [InlineData("Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 Chrome/130.0 Mobile Safari/537.36", DeviceType.Mobile)]
    [InlineData("Mozilla/5.0 (Linux; Android 13; SM-X200) AppleWebKit/537.36 Chrome/130.0 Safari/537.36", DeviceType.Tablet)]
    [InlineData("Mozilla/5.0 (iPad; CPU OS 17_0 like Mac OS X) AppleWebKit/605.1.15", DeviceType.Tablet)]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/130.0 Safari/537.36", DeviceType.Desktop)]
    [InlineData(null, DeviceType.Unknown)]
    public void Device_IsDerivedFromUserAgent(string? userAgent, DeviceType expected)
    {
        UserAgentClassifier.ClassifyDevice(userAgent).Should().Be(expected);
    }

    [Fact]
    public void Period_DefaultsToTheLast30Days()
    {
        var today = new DateOnly(2026, 11, 21);

        PeriodQuery.TryCreate(null, null, today, out var period, out var error).Should().BeTrue();

        error.Should().BeNull();
        period.To.Should().Be(today);
        period.Days.Should().Be(30);
    }

    [Theory]
    [InlineData(null, "0001-01-01")]
    [InlineData("1999-12-31", "2000-01-10")]
    [InlineData("9999-12-31", "9999-12-31")]
    [InlineData("2100-12-31", "2101-01-01")]
    public void Period_RejectsDatesOutsideTheSupportedRange(string? from, string to)
    {
        var today = new DateOnly(2026, 11, 21);

        var ok = PeriodQuery.TryCreate(
            from is null ? null : DateOnly.Parse(from, CultureInfo.InvariantCulture),
            DateOnly.Parse(to, CultureInfo.InvariantCulture),
            today,
            out _,
            out var error);

        ok.Should().BeFalse();
        error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Range_ConvertsLocalDaysToUtcBoundaries()
    {
        var range = AnalyticsRange.For(new PeriodQuery(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 1)), -3);

        range.FromUtc.Should().Be(new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc));
        range.ToUtcExclusive.Should().Be(new DateTime(2026, 11, 2, 3, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Event_TruncatesTimestampToTheHour()
    {
        var evt = AnalyticsEvent.Create(
            AnalyticsEventType.WhatsAppClick, "/", null, isEntry: true, DeviceType.Desktop, "BR", null, null,
            new DateTime(2026, 5, 4, 10, 59, 59, DateTimeKind.Utc));

        evt.OccurredAt.Should().Be(new DateTime(2026, 5, 4, 10, 0, 0, DateTimeKind.Utc));
        evt.IsEntry.Should().BeFalse("só visualizações de página iniciam visitas");
    }
}
