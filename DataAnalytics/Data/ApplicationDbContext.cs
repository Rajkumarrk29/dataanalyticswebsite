using DataAnalytics.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DataAnalytics.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Dataset> Datasets => Set<Dataset>();
    public DbSet<DatasetColumn> DatasetColumns => Set<DatasetColumn>();
    public DbSet<DatasetRow> DatasetRows => Set<DatasetRow>();
    public DbSet<AnalyticsReport> AnalyticsReports => Set<AnalyticsReport>();
    public DbSet<ForecastResult> ForecastResults => Set<ForecastResult>();
    public DbSet<ChatHistory> ChatHistory => Set<ChatHistory>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<GeneratedReport> GeneratedReports => Set<GeneratedReport>();
    public DbSet<ScheduledReport> ScheduledReports => Set<ScheduledReport>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Dataset>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.OriginalFileName).HasMaxLength(260);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasMany(x => x.Columns).WithOne(x => x.Dataset).HasForeignKey(x => x.DatasetId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Rows).WithOne(x => x.Dataset).HasForeignKey(x => x.DatasetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DatasetColumn>(entity =>
        {
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.DataType).HasMaxLength(50);
        });

        builder.Entity<ForecastResult>().Property(x => x.ConfidenceLevel).HasPrecision(5, 2);

        builder.Entity<GeneratedReport>(entity =>
        {
            entity.Property(x => x.ReportName).HasMaxLength(260);
            entity.Property(x => x.ReportType).HasConversion<string>().HasMaxLength(50);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(x => x.ContentType).HasMaxLength(150);
            entity.Property(x => x.ShareToken).HasMaxLength(80);
            entity.HasIndex(x => x.ShareToken).IsUnique().HasFilter("[ShareToken] IS NOT NULL");
        });

        builder.Entity<ScheduledReport>(entity =>
        {
            entity.Property(x => x.ReportType).HasConversion<string>().HasMaxLength(50);
            entity.Property(x => x.Frequency).HasConversion<string>().HasMaxLength(50);
            entity.Property(x => x.Recipients).HasMaxLength(1000);
        });
    }
}
