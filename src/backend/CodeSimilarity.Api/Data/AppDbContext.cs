using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Scan> Scans => Set<Scan>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<PairMatch> PairMatches => Set<PairMatch>();
    public DbSet<AiAttempt> AiAttempts => Set<AiAttempt>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Enum của PostgreSQL. Phải ghi rõ "name:": tham số đầu tiên của HasPostgresEnum là schema,
        // truyền thẳng chuỗi sẽ sinh schema thừa khi tạo DB từ model (EnsureCreated/migration)
        b.HasPostgresEnum<ScanSource>(name: "scan_source");
        b.HasPostgresEnum<ScanLanguage>(name: "scan_language");
        b.HasPostgresEnum<ScanStatus>(name: "scan_status");
        b.HasPostgresEnum<AiStatus>(name: "ai_status");
        b.HasPostgresEnum<RiskLevel>(name: "risk_level");

        b.Entity<Scan>(e =>
        {
            e.HasIndex(x => x.PublicId).IsUnique();
            e.Property(x => x.PipelineConfig).HasColumnType("jsonb");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        });

        b.Entity<Submission>(e =>
        {
            e.HasOne(x => x.Scan).WithMany(x => x.Submissions)
                .HasForeignKey(x => x.ScanId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<PairMatch>(e =>
        {
            e.Property(x => x.Layer1Score).HasColumnName("layer1_score");
            e.Property(x => x.Segments).HasColumnType("jsonb");
            e.HasOne(x => x.Scan).WithMany(x => x.PairMatches)
                .HasForeignKey(x => x.ScanId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SubmissionA).WithMany()
                .HasForeignKey(x => x.SubmissionAId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SubmissionB).WithMany()
                .HasForeignKey(x => x.SubmissionBId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AiAttempt>(e =>
        {
            e.Property(x => x.ToolCalls).HasColumnType("jsonb");
            e.HasOne(x => x.PairMatch).WithMany(x => x.AiAttempts)
                .HasForeignKey(x => x.PairMatchId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
