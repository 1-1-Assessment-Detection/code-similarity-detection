using CodeSimilarity.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Data;

/// <summary>Synthetic data for local development. Scores and AI output are made up, not detection results.</summary>
public static class SampleDataSeeder
{
    private const string SamplePublicId = "scan_sample_001";

    /// <returns>False when the sample scan already exists.</returns>
    public static async Task<bool> SeedAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Scans.AnyAsync(x => x.PublicId == SamplePublicId, cancellationToken))
        {
            return false;
        }

        var scan = new Scan
        {
            PublicId = SamplePublicId,
            Source = ScanSource.Api,
            AssignmentId = "assignment_sample",
            Language = ScanLanguage.Python,
            Status = ScanStatus.Done,
            StartedAt = DateTimeOffset.UtcNow,
            FinishedAt = DateTimeOffset.UtcNow
        };

        // Fixed ids keep submission A smaller than submission B, as the check constraint requires.
        var first = CreateSubmission("11111111-1111-1111-1111-111111111111", "sub_sample_001", "student_sample_001",
            "n = int(input())\nprint(sum(range(n + 1)))");
        var second = CreateSubmission("22222222-2222-2222-2222-222222222222", "sub_sample_002", "student_sample_002",
            "m = int(input())\nprint(sum(range(m + 1)))");
        scan.Submissions.Add(first);
        scan.Submissions.Add(second);

        var match = new PairMatch
        {
            SubmissionA = first,
            SubmissionB = second,
            Layer1Score = 95.50m,
            Segments = [new MatchSegment(1, 2, 1, 2)],
            AiStatus = AiStatus.Done,
            RiskLevel = RiskLevel.High,
            AiExplanation = "Dữ liệu mẫu: hai bài chỉ khác tên biến."
        };
        match.AiAttempts.Add(new AiAttempt { PromptVersion = "v1", AttemptNo = 1 });
        scan.PairMatches.Add(match);

        db.Scans.Add(scan);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static Submission CreateSubmission(string id, string externalId, string studentId, string sourceCode) => new()
    {
        Id = Guid.Parse(id),
        ExternalId = externalId,
        StudentId = studentId,
        SourceCode = sourceCode,
        LineCount = sourceCode.Split('\n').Length
    };
}
