using CodeSimilarity.Api.Contracts;
using CodeSimilarity.Api.Data.Entities;
using CodeSimilarity.Api.Scanning;

namespace CodeSimilarity.Api.Tests;

public class ScanResultBuilderTests
{
    [Fact]
    public void ReportsHighestPairPerSubmissionWithItsOwnLines()
    {
        var a = Create("sub_a");
        var b = Create("sub_b");
        var c = Create("sub_c");
        var results = ScanResultBuilder.Build(
        [
            new PairMatch { SubmissionA = a, SubmissionB = b, Layer1Score = 90, Segments = [new(1, 3, 10, 12), new(4, 5, 20, 21)] },
            new PairMatch { SubmissionA = a, SubmissionB = c, Layer1Score = 40, Segments = [new(7, 8, 1, 2)] }
        ]);

        Assert.Equal(["sub_a", "sub_b", "sub_c"], results.Select(x => x.SubmissionId));
        Assert.Equal("sub_b", results[0].MatchedWithSubmissionId);
        Assert.Equal([new LineRange(1, 5)], results[0].MatchedLines);
        Assert.Equal([new LineRange(10, 12), new LineRange(20, 21)], results[1].MatchedLines);
        Assert.Equal(40, results[2].MaxSimilarity);
        Assert.Null(results[2].RiskLevel);
    }

    [Fact]
    public void NoMatchesGivesNoResults() => Assert.Empty(ScanResultBuilder.Build([]));

    private static Submission Create(string id) => new() { ExternalId = id, StudentId = id, SourceCode = "" };
}
