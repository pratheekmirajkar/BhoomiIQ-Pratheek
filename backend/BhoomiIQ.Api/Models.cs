using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BhoomiIQ;

public sealed class AppUser : IdentityUser
{
    public DateTimeOffset? RegisteredAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
    public bool IsBlocked { get; set; }
}
public sealed class AdminAudit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(450)] public string ActorId { get; set; } = "";
    [MaxLength(450)] public string TargetId { get; set; } = "";
    [MaxLength(40)] public string Action { get; set; } = "";
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class Evidence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(180)] public string Title { get; set; } = "";
    [MaxLength(40)] public string Category { get; set; } = "";
    [MaxLength(40)] public string Status { get; set; } = "";
    [MaxLength(40)] public string SourceType { get; set; } = "";
    [MaxLength(220)] public string Area { get; set; } = "";
    [MaxLength(1400)] public string Summary { get; set; } = "";
    [MaxLength(1600)] public string SourceUrl { get; set; } = "";
    [MaxLength(200)] public string SourceName { get; set; } = "";
    public DateOnly? PublishedOn { get; set; }
    public DateOnly CheckedOn { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    [MaxLength(20)] public string LocationPrecision { get; set; } = "Area";
    [MaxLength(40)] public string? PropertyType { get; set; }
    public decimal? AskingPricePerSqFt { get; set; }
    public decimal? ListingAreaSqFt { get; set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class SavedReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(450)] public string OwnerId { get; set; } = "";
    [MaxLength(120)] public string Title { get; set; } = "";
    public string SnapshotJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class AppDb(DbContextOptions<AppDb> options) : IdentityDbContext<AppUser>(options), IDataProtectionKeyContext
{
    public DbSet<AdminAudit> AdminAudits => Set<AdminAudit>();
    public DbSet<Evidence> Evidence => Set<Evidence>();
    public DbSet<SavedReport> SavedReports => Set<SavedReport>();
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<AdminAudit>().HasIndex(x=>x.At);
        b.Entity<Evidence>().HasIndex(x => new { x.Active, x.Latitude, x.Longitude });
        b.Entity<Evidence>().Property(x => x.AskingPricePerSqFt).HasPrecision(16, 2);
        b.Entity<Evidence>().Property(x => x.ListingAreaSqFt).HasPrecision(16, 2);
        b.Entity<SavedReport>().HasIndex(x => new { x.OwnerId, x.CreatedAt });
        b.Entity<SavedReport>().Property(x => x.SnapshotJson).HasColumnType("jsonb");
        b.Entity<SavedReport>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
    }
}
public record EvidenceInput(string Title, string Category, string Status, string SourceType, string Area, string Summary,
    string SourceUrl, string SourceName, DateOnly? PublishedOn, DateOnly CheckedOn, double Latitude, double Longitude,
    string LocationPrecision, string? PropertyType, decimal? AskingPricePerSqFt, decimal? ListingAreaSqFt, bool Active = true);
public record ReportInput(string Title, double Latitude, double Longitude, double RadiusKm, string PropertyType,
    decimal? AreaSqFt, decimal? QuotedPrice, int? Years, decimal[]? GrowthRates);
public record EvidenceHit(Guid Id, string Title, string Category, string Status, string SourceType, string Area, string Summary,
    string SourceUrl, string SourceName, DateOnly? PublishedOn, DateOnly CheckedOn, double Latitude, double Longitude,
    string LocationPrecision, string? PropertyType, decimal? AskingPricePerSqFt, decimal? ListingAreaSqFt, double DistanceKm, string Origin = "Reviewed");
public record Estimate(int Count, decimal? MedianAskingRate, decimal? LowestAskingRate, decimal? HighestAskingRate,
    decimal? IndicatedValue, decimal? QuotedRate, string Explanation, string Basis = "Reviewed");
public record Growth(decimal AnnualRate, int Years, decimal FutureValue);
public record ReportResult(ReportInput Input, DateTimeOffset GeneratedAt, Estimate Estimate, IReadOnlyList<EvidenceHit> Evidence,
    IReadOnlyList<Growth> Scenarios, string[] Limitations, MarketDataInfo? MarketData = null);
public record SavedSummary(Guid Id, string Title, DateTimeOffset CreatedAt);
