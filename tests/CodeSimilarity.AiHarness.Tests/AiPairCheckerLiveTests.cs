using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.Api.Services;
using Xunit.Abstractions;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>
/// Gọi DeepSeek thật (chỉ chạy khi RUN_AI_TESTS=1): AI Lớp 2 chấm vài cặp có nhãn trong dataset/cplusplus/problem_1.
/// Dữ liệu gửi AI đi qua đúng luồng Lớp 1 (bỏ template, bỏ comment, tìm đoạn trùng) và gọi qua CheckAsync như API; AI có đủ 3 công cụ.
/// </summary>
[Trait("Category", "AI")]
public class AiPairCheckerLiveTests(ITestOutputHelper output)
{
    [AiTheory]
    [InlineData("chatgpt_sub", "chatgpt_L2", "high")]   // chép, đổi tên và cách viết
    [InlineData("chatgpt_sub", "chatgpt_L4", "high")]   // chép rồi nhờ AI viết lại (Mức 4)
    [InlineData("chatgpt_sub", "claude_sub", "low")]    // hai bài làm độc lập
    [InlineData("deepseek_sub", "gemini_sub", "low")]   // hai bài làm độc lập
    public async Task LabeledPair_GetsExpectedRisk(string first, string second, string expected)
    {
        var root = Layer1AiPipelineToolsTests.RepoRoot();
        var folder = Path.Combine(root, "dataset", "cplusplus", "problem_1");
        var template = File.ReadAllText(Path.Combine(folder, "template.cpp"));
        var files = Directory.GetFiles(Path.Combine(folder, "submissions"), "*.cpp")
            .Concat(Directory.GetFiles(Path.Combine(folder, "variants"), "*.cpp"))
            .Order(StringComparer.Ordinal)
            .Select(p => new InputFile(Path.GetFileNameWithoutExtension(p), File.ReadAllText(p))).ToList();

        // Lấy mọi cặp (không chỉ vùng xám) để chọn đúng cặp cần thử
        var all = new PairSelectionOptions { MinSimilarity = 0, MaxSimilarity = 101, MaxPairs = int.MaxValue };
        var pipeline = await AnalysisPipeline.RunAsync(files, template, "cpp", null, all);
        var request = pipeline.AiCandidates.SingleOrDefault(r =>
            (r.NameA == first && r.NameB == second) || (r.NameA == second && r.NameB == first));
        if (request == null)
        {
            // Lớp 1 không thấy đoạn trùng nào: vẫn cho AI xem cả hai bài
            request = new PairCheckRequest(first, second,
                AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == first).Code, template, "cpp"),
                AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == second).Code, template, "cpp"),
                0, [], [], template, "cpp");
        }
        // Đi đúng đường API: code cả lớp nằm trong request, gọi qua CheckAsync
        request = request with { ClassSubmissions = files.Select(f => new SessionSubmission(f.Name, f.Code)).ToList() };

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
        var options = new DeepSeekOptions
        {
            ApiKey = Layer1AiPipelineToolsTests.Setting(root, "AI_API_KEY") ?? throw new InvalidOperationException("Thiếu AI_API_KEY.")
        };
        if (Layer1AiPipelineToolsTests.Setting(root, "AI_MODEL") is { } model) options.Model = model;

        var result = await new AiPairChecker(new DeepSeekClient(http, options)).CheckAsync(request);
        var attempts = result.AttemptLogs ?? [];

        output.WriteLine($"Cặp {request.NameA} / {request.NameB}, Lớp 1 = {request.Similarity}%, model = {options.Model}, kỳ vọng = {expected}");
        output.WriteLine($"Kết quả: success={result.Success} risk={result.RiskLevel} matched_lines_A=[{string.Join(", ", result.MatchedLinesA.Select(r => $"{r.FromLine}-{r.ToLine}"))}]");
        output.WriteLine($"Giải thích: {result.Explanation}");
        if (result.Error != null) output.WriteLine($"Lỗi: {result.Error}");
        foreach (var a in attempts)
        {
            output.WriteLine($"-- Lần {a.AttemptNo}: {a.ToolCalls.Count} lần gọi công cụ, token {a.PromptTokens}+{a.CompletionTokens}, {a.LatencyMs} ms");
            foreach (var call in a.ToolCalls) output.WriteLine($"   tool {call.Name} {Short(call.Arguments)} -> {Short(call.Result)}");
            if (a.ValidationError != null) output.WriteLine($"   Self-check chặn: {a.ValidationError}");
        }

        Assert.True(result.Success, result.Error);
        Assert.Contains(attempts, a => a.ToolCalls.Count > 0);
        if (expected == "low") Assert.Equal("low", result.RiskLevel);
        else Assert.NotEqual("low", result.RiskLevel);
    }

    private static string Short(string text)
    {
        var flat = text.ReplaceLineEndings(" ");
        return flat.Length <= 160 ? flat : flat[..160] + "...";
    }
}
