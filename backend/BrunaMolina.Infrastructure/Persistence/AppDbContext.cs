using BrunaMolina.Domain.Entities;
using BrunaMolina.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BrunaMolina.Infrastructure.Persistence;

public sealed class AppDbContext
    : IdentityDbContext<AdminUser, IdentityRole<Guid>, Guid>, IDataProtectionKeyContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AnalyticsEvent> AnalyticsEvents => Set<AnalyticsEvent>();

    /// <summary>
    /// Chaves do ASP.NET Data Protection (que cifram o cookie de sessão). Ficam no banco
    /// porque o disco do contêiner é efêmero: sem isso, cada reinício/deploy invalidaria
    /// todas as sessões do painel.
    /// </summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AnalyticsEvent>(e =>
        {
            e.ToTable("analytics_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<int>().IsRequired();
            e.Property(x => x.Device).HasConversion<int>().IsRequired();
            e.Property(x => x.Path).HasMaxLength(AnalyticsEvent.PathMaxLength).IsRequired();
            e.Property(x => x.ReferrerHost).HasMaxLength(AnalyticsEvent.ReferrerHostMaxLength);
            e.Property(x => x.IsEntry).IsRequired();
            e.Property(x => x.Country).HasMaxLength(2);
            e.Property(x => x.Region).HasMaxLength(AnalyticsEvent.RegionMaxLength);
            e.Property(x => x.City).HasMaxLength(AnalyticsEvent.CityMaxLength);
            e.Property(x => x.OccurredAt).IsRequired();
            e.HasIndex(x => x.OccurredAt);
            e.HasIndex(x => new { x.Type, x.OccurredAt });
        });

        builder.Entity<AdminUser>(e =>
        {
            e.Property(u => u.DisplayName).HasMaxLength(120).IsRequired();
            e.Property(u => u.CreatedAt).IsRequired();
        });
    }
}
