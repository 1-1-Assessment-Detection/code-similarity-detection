using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.Api.Services;
using Xunit.Abstractions;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>
/// Gọi DeepSeek thật (chỉ chạy khi RUN_AI_TESTS=1): AI Lớp 2 chấm mọi cặp có nhãn của một đề trong dataset/cplusplus,
/// ghi bảng kết quả ra file (biến AI_REPORT_DIR, mặc định thư mục tạm). Cặp kỳ vọng:
/// bài gốc với bản chép Mức 1-4 của chính nó (variants/labels.json) là high; hai bài gốc khác nhau là low.
/// </summary>
[Trait("Category", "AI")]
public class AiPairCheckerBatchTests(ITestOutputHelper output)
{
    private const int Parallelism = 4;

    private sealed record Labeled(string A, string B, string Expected, int? Level);

    private sealed record Row(Labeled Pair, double Similarity, PairCheckRun Run);

    [AiTheory]
    [InlineData("problem_1")]
    [InlineData("problem_2")]
    public async Task AllLabeledPairs(string problem)
    {
        var root = Layer1AiPipelineToolsTests.RepoRoot();
        var folder = Path.Combine(root, "dataset", "cplusplus", problem);
        var template = File.ReadAllText(Path.Combine(folder, "template.cpp"));
        var variants = Path.Combine(folder, "variants");
        var files = Directory.GetFiles(Path.Combine(folder, "submissions"), "*.cpp")
            .Concat(Directory.Exists(variants) ? Directory.GetFiles(variants, "*.cpp") : [])
            .Order(StringComparer.Ordinal)
            .Select(p => new InputFile(Path.GetFileNameWithoutExtension(p), File.ReadAllText(p))).ToList();

        var originals = files.Select(f => f.Name).Where(n => n.EndsWith("_sub")).ToList();
        var pairs = new List<Labeled>();
        for (var i = 0; i < originals.Count; i++)
            for (var j = i + 1; j < originals.Count; j++)
                pairs.Add(new Labeled(originals[i], originals[j], "low", null));
        var labels = Path.Combine(variants, "labels.json");
        if (File.Exists(labels))
        {
            foreach (var label in JsonDocument.Parse(File.ReadAllText(labels)).RootElement.EnumerateArray())
            {
                var level = label.GetProperty("level").GetInt32();
                if (level == 0) continue; // bản chép nguyên văn: trùng 100%, không gửi AI
                pairs.Add(new Labeled(Path.GetFileNameWithoutExtension(label.GetProperty("copiedFrom").GetString()!),
                    Path.GetFileNameWithoutExtension(label.GetProperty("file").GetString()!), "high", level));
            }
        }

        // AI_BATCH_ONLY="low,4": chỉ chạy cặp làm độc lập và cặp chép Mức 4 (bỏ trống = chạy hết)
        if (Layer1AiPipelineToolsTests.Setting(root, "AI_BATCH_ONLY") is { } only)
        {
            var keep = only.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            pairs = pairs.Where(p => keep.Contains(p.Level?.ToString() ?? p.Expected)).ToList();
        }

        var all = new PairSelectionOptions { MinSimilarity = 0, MaxSimilarity = 101, MaxPairs = int.MaxValue };
        var pipeline = await AnalysisPipeline.RunAsync(files, template, "cpp", null, all);
        var session = new ScanSessionContext("batch", problem, SourceLanguage.Cpp, template,
            files.Select(f => new SessionSubmission(f.Name, f.Code)).ToList());

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
        var options = new DeepSeekOptions
        {
            ApiKey = Layer1AiPipelineToolsTests.Setting(root, "AI_API_KEY") ?? throw new InvalidOperationException("Thiếu AI_API_KEY.")
        };
        if (Layer1AiPipelineToolsTests.Setting(root, "AI_MODEL") is { } model) options.Model = model;
        var checker = new AiPairChecker(new DeepSeekClient(http, options));

        var rows = new ConcurrentBag<Row>();
        using var gate = new SemaphoreSlim(Parallelism);
        await Task.WhenAll(pairs.Select(async pair =>
        {
            var request = pipeline.AiCandidates.SingleOrDefault(r =>
                              (r.NameA == pair.A && r.NameB == pair.B) || (r.NameA == pair.B && r.NameB == pair.A))
                          // Lớp 1 không thấy đoạn trùng nào: vẫn cho AI xem cả hai bài
                          ?? new PairCheckRequest(pair.A, pair.B,
                              AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == pair.A).Code, template, "cpp"),
                              AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == pair.B).Code, template, "cpp"),
                              0, [], [], template, "cpp");
            await gate.WaitAsync();
            try { rows.Add(new Row(pair, request.Similarity, await checker.RunAsync(request, session))); }
            finally { gate.Release(); }
        }));

        var ordered = rows.OrderBy(r => r.Pair.Expected).ThenBy(r => r.Pair.Level).ThenBy(r => r.Pair.A).ThenBy(r => r.Pair.B).ToList();
        var report = Report(problem, options.Model, ordered);
        var dir = Layer1AiPipelineToolsTests.Setting(root, "AI_REPORT_DIR") ?? Path.GetTempPath();
        var path = Path.Combine(dir, $"ai-pair-check-{problem}.md");
        File.WriteAllText(path, report, new UTF8Encoding(false));
        output.WriteLine($"Báo cáo: {path}");
        output.WriteLine(report);

        Assert.All(ordered, r => Assert.True(r.Run.Result.Success, $"{r.Pair.A}/{r.Pair.B}: {r.Run.Result.Error}"));
    }

    private static string Report(string problem, string model, List<Row> rows)
    {
        bool Correct(Row r) => r.Pair.Expected == "low" ? r.Run.Result.RiskLevel == "low" : r.Run.Result.RiskLevel == "high";
        bool Flagged(Row r) => r.Run.Result.RiskLevel is "medium" or "high";
        bool InGray(Row r) => r.Similarity >= 50 && r.Similarity < 85;

        var sb = new StringBuilder();
        sb.AppendLine($"# AI Lớp 2 (prompt {PairCheckPrompt.CurrentVersion}, model {model}) — dataset/cplusplus/{problem}");
        sb.AppendLine();
        var copies = rows.Where(r => r.Pair.Expected == "high").ToList();
        var independent = rows.Where(r => r.Pair.Expected == "low").ToList();
        if (copies.Count > 0)
        {
            sb.AppendLine($"- Cặp chép: {copies.Count}. AI chấm high: {copies.Count(Correct)}; medium: {copies.Count(r => r.Run.Result.RiskLevel == "medium")}; low (bỏ sót): {copies.Count(r => r.Run.Result.RiskLevel == "low")}.");
            foreach (var level in copies.Select(r => r.Pair.Level).Distinct().Order())
            {
                var group = copies.Where(r => r.Pair.Level == level).ToList();
                sb.AppendLine($"  - Mức {level}: high {group.Count(Correct)}/{group.Count}, báo nghi vấn (medium/high) {group.Count(Flagged)}/{group.Count}, nằm trong vùng xám 50-85% của Lớp 1 {group.Count(InGray)}/{group.Count}.");
            }
        }
        sb.AppendLine($"- Cặp làm độc lập: {independent.Count}. AI chấm low: {independent.Count(Correct)}; medium: {independent.Count(r => r.Run.Result.RiskLevel == "medium")}; high (báo nhầm): {independent.Count(r => r.Run.Result.RiskLevel == "high")}.");
        sb.AppendLine($"- AI lỗi/không qua Self-check: {rows.Count(r => !r.Run.Result.Success)}. Số lần Self-check chặn lỗi: {rows.Sum(r => r.Run.Attempts.Count(a => a.ValidationError != null))}.");
        sb.AppendLine($"- Gọi công cụ: {string.Join(", ", rows.SelectMany(r => r.Run.Attempts).SelectMany(a => a.ToolCalls).GroupBy(c => c.Name).Select(g => $"{g.Key} {g.Count()}"))}.");
        sb.AppendLine($"- Token: {rows.Sum(r => r.Run.Attempts.Sum(a => a.PromptTokens)):N0} vào + {rows.Sum(r => r.Run.Attempts.Sum(a => a.CompletionTokens)):N0} ra. Thời gian trung bình mỗi cặp: {rows.Average(r => r.Run.Attempts.Sum(a => a.LatencyMs)) / 1000:F1} s.");
        sb.AppendLine();
        sb.AppendLine("| Bài A | Bài B | Kỳ vọng | Mức | Lớp 1 | AI | Đúng | Lần thử | Công cụ | Self-check chặn | Giải thích |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var r in rows)
        {
            var errors = string.Join("; ", r.Run.Attempts.Where(a => a.ValidationError != null).Select(a => a.ValidationError!.ReplaceLineEndings(" ")));
            var explanation = (r.Run.Result.Success ? r.Run.Result.Explanation : r.Run.Result.Error ?? "").ReplaceLineEndings(" ").Replace("|", "\\|");
            sb.AppendLine($"| {r.Pair.A} | {r.Pair.B} | {r.Pair.Expected} | {r.Pair.Level?.ToString() ?? "-"} | {r.Similarity:F1}% | {r.Run.Result.RiskLevel} | {(Correct(r) ? "✓" : "✗")} | {r.Run.Result.Attempts} | {r.Run.Attempts.Sum(a => a.ToolCalls.Count)} | {errors.Replace("|", "\\|")} | {explanation} |");
        }
        return sb.ToString();
    }
}
