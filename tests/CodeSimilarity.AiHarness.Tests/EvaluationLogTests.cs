using System.Text.Json;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

public class EvaluationLogTests
{
    [Fact]
    public void ClassFor_KeepsIndependentWork_AndOnlyTheCopyBeingChecked()
    {
        string[] files = ["a_L1", "a_L2", "a_sub", "b_L1", "b_sub", "c_sub"];
        HashSet<string> copies = ["a_L1", "a_L2", "b_L1"];

        Assert.Equal(["a_L2", "a_sub", "b_sub", "c_sub"], EvaluationLog.ClassFor(files, copies, "a_sub", "a_L2"));
        Assert.Equal(["a_sub", "b_sub", "c_sub"], EvaluationLog.ClassFor(files, copies, "a_sub", "b_sub"));
    }

    [Fact]
    public void Lines_WritesOneReadableJsonLinePerAttempt()
    {
        var run = new PairCheckRun(new PairCheckResult(true, "low", [], [], "Khác nhau", "v4", 2),
        [
            new AiAttemptLog(1, "v4", [new AiToolCallLog("dem_tan_suat_ca_lop", "{}", "4/5 bài\ncó đoạn này")], "hỏng", "- Thiếu trường", 10, 2, 30),
            new AiAttemptLog(2, "v4", [], """{"risk_level":"low"}""", null, 11, 3, 40),
        ]);

        var lines = EvaluationLog.Lines("model-x", "low", "cplusplus/problem_2", "a_sub", "b_sub", "low", null, 47.2, ["a_sub", "b_sub"], run).ToList();

        Assert.Equal(2, lines.Count);
        Assert.All(lines, l => Assert.DoesNotContain('\n', l));
        Assert.Contains("4/5 bài", lines[0]); // tiếng Việt để nguyên, không thành \uXXXX
        var first = JsonDocument.Parse(lines[0]).RootElement;
        Assert.Equal("dem_tan_suat_ca_lop", first.GetProperty("tool_calls")[0].GetProperty("name").GetString());
        Assert.Equal("- Thiếu trường", first.GetProperty("validation_error").GetString());
        var last = JsonDocument.Parse(lines[1]).RootElement;
        Assert.Equal(("cplusplus/problem_2", "a_sub", "b_sub", "low", "low", 2), (last.GetProperty("problem").GetString(),
            last.GetProperty("submission_a").GetString(), last.GetProperty("submission_b").GetString(),
            last.GetProperty("expected_risk").GetString(), last.GetProperty("final_risk").GetString(), last.GetProperty("attempt_no").GetInt32()));
        Assert.Equal(JsonValueKind.Null, last.GetProperty("validation_error").ValueKind);
        Assert.Equal(2, last.GetProperty("class_submissions").GetArrayLength());
        Assert.Equal("low", last.GetProperty("reasoning_effort").GetString());
    }
}
