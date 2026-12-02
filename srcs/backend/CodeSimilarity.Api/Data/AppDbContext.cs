using System.Text.Json;
using CodeSimilarity.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CodeSimilarity.Api.Data;

/// <summary>Maps the schema described in docs/database/schema.dbml.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Scan> Scans => Set<Scan>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<PairMatch> PairMatches => Set<PairMatch>();
    public DbSet<AiAttempt> AiAttempts => Set<AiAttempt>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        TouchModifiedPairMatches();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        TouchModifiedPairMatches();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresEnum<ScanSource>();
        modelBuilder.HasPostgresEnum<ScanLanguage>();
        modelBuilder.HasPostgresEnum<ScanStatus>();
        modelBuilder.HasPostgresEnum<AiStatus>();
        modelBuilder.HasPostgresEnum<RiskLevel>();

        ConfigureScan(modelBuilder);
        ConfigureSubmission(modelBuilder);
        ConfigurePairMatch(modelBuilder);
        ConfigureAiAttempt(modelBuilder);
        UseSnakeCaseColumnNames(modelBuilder);
    }

    private static void ConfigureScan(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Scan>(entity =>
        {
            entity.ToTable("scans");
            entity.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(x => x.PublicId).HasMaxLength(64);
            entity.Property(x => x.AssignmentId).HasMaxLength(64);
            entity.Property(x => x.Status).HasDefaultValue(ScanStatus.Queued);
            entity.Property(x => x.PipelineConfig).HasColumnType("jsonb");
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

            entity.HasIndex(x => x.PublicId).IsUnique();
            entity.HasIndex(x => x.Status);
        });
    }

    private static void ConfigureSubmission(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Submission>(entity =>
        {
            entity.ToTable("submissions");
            entity.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(x => x.ExternalId).HasMaxLength(64);
            entity.Property(x => x.StudentId).HasMaxLength(64);
            entity.Property(x => x.ParseFailed).HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

            entity.HasOne(x => x.Scan).WithMany(x => x.Submissions)
                .HasForeignKey(x => x.ScanId).OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.ScanId, x.ExternalId }).IsUnique();
        });
    }

    private static void ConfigurePairMatch(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PairMatch>(entity =>
        {
            entity.ToTable("pair_matches", table => table.HasCheckConstraint(
                "CK_pair_matches_submission_order", "submission_a_id < submission_b_id"));
            entity.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(x => x.Layer1Score).HasPrecision(5, 2);
            entity.Property(x => x.Segments)
                .HasColumnType("jsonb")
                .HasConversion(
                    segments => JsonSerializer.Serialize(segments, JsonSerializerOptions.Default),
                    json => JsonSerializer.Deserialize<List<MatchSegment>>(json, JsonSerializerOptions.Default) ?? new(),
                    new ValueComparer<List<MatchSegment>>(
                        (left, right) => left!.SequenceEqual(right!),
                        segments => segments.Aggregate(0, (hash, segment) => HashCode.Combine(hash, segment)),
                        segments => segments.ToList()))
                .HasDefaultValueSql("'[]'::jsonb");
            entity.Property(x => x.AiStatus).HasDefaultValue(AiStatus.Skipped);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

            entity.HasOne(x => x.Scan).WithMany(x => x.PairMatches)
                .HasForeignKey(x => x.ScanId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.SubmissionA).WithMany()
                .HasForeignKey(x => x.SubmissionAId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SubmissionB).WithMany()
                .HasForeignKey(x => x.SubmissionBId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.ScanId, x.SubmissionAId, x.SubmissionBId }).IsUnique();
            entity.HasIndex(x => new { x.ScanId, x.SubmissionAId });
            entity.HasIndex(x => new { x.ScanId, x.SubmissionBId });
            entity.HasIndex(x => new { x.ScanId, x.Layer1Score });
        });
    }

    private static void ConfigureAiAttempt(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AiAttempt>(entity =>
        {
            entity.ToTable("ai_attempts");
            entity.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(x => x.PromptVersion).HasMaxLength(16);
            entity.Property(x => x.ToolCalls).HasColumnType("jsonb");
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

            entity.HasOne(x => x.PairMatch).WithMany(x => x.AiAttempts)
                .HasForeignKey(x => x.PairMatchId).OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.PairMatchId, x.AttemptNo }).IsUnique();
            entity.HasIndex(x => x.PromptVersion);
        });
    }

    private static void UseSnakeCaseColumnNames(ModelBuilder modelBuilder)
    {
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(type => type.GetProperties()))
        {
            property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
        }
    }

    private void TouchModifiedPairMatches()
    {
        foreach (var entry in ChangeTracker.Entries<PairMatch>().Where(entry => entry.State == EntityState.Modified))
        {
            entry.Entity.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }
}
