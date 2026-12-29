using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.Api.Services;
using Xunit.Abstractions;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>
/// Gọi AI thật (chỉ chạy khi RUN_AI_TESTS=1): AI Lớp 2 chấm mọi cặp có nhãn của một thư mục trong dataset/cplusplus,
/// ghi bảng kết quả ra file (biến AI_REPORT_DIR, mặc định thư mục tạm).
/// Nhãn: dataset/expected_risk.json (cặp file - copiedFrom, expected_risk), cộng thêm mọi cặp giữa các bài gốc *_sub (kỳ vọng low).
/// AI_BATCH_ONLY="low,4,medium": chỉ chạy cặp có level hoặc expected_risk nằm trong danh sách (bỏ trống = chạy hết).
/// AI_NO_CLASS=1: không đưa code cả lớp cho AI (chỉ 2 công cụ). Luồng /scans và quét ZIP đều gửi code cả lớp nên có đủ 3 công cụ.
/// "Cả lớp" của một cặp = các bài tự làm + bài chép của chính cặp đó (xem EvaluationLog.ClassFor).
/// Cạnh mỗi báo cáo .md có file .jsonl ghi từng lần AI thử: công cụ đã gọi, câu trả lời nguyên văn, lỗi Self-check.
/// AI_BATCH_LANG=python: chấm dataset/python thay cho dataset/cplusplus.
/// AI_PROMPT_VERSION=v3: chấm bằng một phiên bản prompt khác (mặc định là bản API đang dùng).
/// AI_PARALLEL=2: số cặp chấm cùng lúc (mặc định 4). Cấu hình AI (AIProvider) xem LiveAi.
/// </summary>
[Trait("Category", "AI")]
public class AiPairCheckerBatchTests(ITestOutputHelper output)
{
    // AI_PARALLEL: số cặp chấm cùng lúc (mặc định 4); model qua 9router bản web nên để thấp để đỡ bị ngắt
    private static int Parallelism => int.TryParse(Environment.GetEnvironmentVariable("AI_PARALLEL"), out var p) && p > 0 ? p : 4;
    private static readonly string[] RiskOrder = ["high", "medium", "low"];

    /// <param name="Level">Mức chép (1-4), "medium", "noCopied"; null với cặp giữa hai bài gốc.</param>
    private sealed record Labeled(string A, string B, string Expected, string? Level);

    private sealed record Row(Labeled Pair, double Similarity, string[] ClassNames, PairCheckRun Run);

    [AiTheory]
    [InlineData("problem_1")]
    [InlineData("problem_2")]
    [InlineData("quicksort")]
    [InlineData("dfs")]
    public async Task AllLabeledPairs(string problem)
    {
        var root = Layer1AiPipelineToolsTests.RepoRoot();
        var isPy = Layer1AiPipelineToolsTests.Setting(root, "AI_BATCH_LANG") == "python";
        var (langFolder, ext, lang) = isPy ? ("python", ".py", "python") : ("cplusplus", ".cpp", "cpp");
        var folder = Path.Combine(root, "dataset", langFolder, problem);
        var templatePath = Path.Combine(folder, "template" + ext);
        var template = File.Exists(templatePath) ? File.ReadAllText(templatePath) : null;
        var files = Directory.GetFiles(folder, "*" + ext, SearchOption.AllDirectories)
            .Where(p => !Path.GetFileName(p).StartsWith("template", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(p => new InputFile(Path.GetFileNameWithoutExtension(p), File.ReadAllText(p))).ToList();
        var names = files.Select(f => f.Name).ToHashSet();

        var originals = files.Select(f => f.Name).Where(n => n.EndsWith("_sub")).ToList();
        var pairs = new List<Labeled>();
        var copies = new HashSet<string>();
        for (var i = 0; i < originals.Count; i++)
            for (var j = i + 1; j < originals.Count; j++)
                pairs.Add(new Labeled(originals[i], originals[j], "low", null));
        foreach (var label in JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "dataset", "expected_risk.json"))).RootElement.EnumerateArray())
        {
            if (!label.GetProperty("file").GetString()!.EndsWith(ext)) continue; // nhãn của ngôn ngữ khác cùng tên file
            var a = Path.GetFileNameWithoutExtension(label.GetProperty("copiedFrom").GetString()!);
            var b = Path.GetFileNameWithoutExtension(label.GetProperty("file").GetString()!);
            var level = label.GetProperty("level").ToString(); // số (0-4) hoặc chữ ("medium", "noCopied")
            if (level != "noCopied") copies.Add(b);
            if (!names.Contains(a) || !names.Contains(b) || level == "0") continue; // Mức 0 = chép nguyên văn, Lớp 1 tự bắt
            pairs.Add(new Labeled(a, b, label.GetProperty("expected_risk").GetString()!, level));
        }

        if (Layer1AiPipelineToolsTests.Setting(root, "AI_BATCH_ONLY") is { } only)
        {
            var keep = only.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            pairs = pairs.Where(p => keep.Contains(p.Level ?? p.Expected)).ToList();
        }
        if (pairs.Count == 0) return;

        var all = new PairSelectionOptions { MinSimilarity = 0, MaxSimilarity = 101, MaxPairs = int.MaxValue };
        var pipeline = await AnalysisPipeline.RunAsync(files, template, lang, null, all);
        var noClass = Layer1AiPipelineToolsTests.Setting(root, "AI_NO_CLASS") == "1";
        ScanSessionContext Session(string[] classNames) => new("batch", problem, isPy ? SourceLanguage.Python : SourceLanguage.Cpp, template,
            files.Where(f => classNames.Contains(f.Name)).Select(f => new SessionSubmission(f.Name, f.Code)).ToList());

        using var ai = LiveAi.Connect(root);
        var options = ai.Options;
        var version = Layer1AiPipelineToolsTests.Setting(root, "AI_PROMPT_VERSION") ?? PairCheckPrompt.CurrentVersion;
        var checker = new AiPairChecker(ai.Client, version);

        var rows = new ConcurrentBag<Row>();
        using var meter = AiUsageMeter.Start();
        using var gate = new SemaphoreSlim(Parallelism);
        await Task.WhenAll(pairs.Select(async pair =>
        {
            var request = pipeline.AiCandidates.SingleOrDefault(r =>
                              (r.NameA == pair.A && r.NameB == pair.B) || (r.NameA == pair.B && r.NameB == pair.A))
                          // Lớp 1 không thấy đoạn trùng nào: vẫn cho AI xem cả hai bài
                          ?? new PairCheckRequest(pair.A, pair.B,
                              AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == pair.A).Code, template, lang),
                              AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == pair.B).Code, template, lang),
                              0, [], [], template, lang);
            // Không đưa lớp học thì RunAsync lấy request.ClassSubmissions (cả bản chép), nên phải bỏ trống luôn
            request = request with { ClassSubmissions = null };
            var classNames = noClass ? [] : EvaluationLog.ClassFor(files.Select(f => f.Name), copies, pair.A, pair.B);
            await gate.WaitAsync();
            // Ghi A/B đúng thứ tự AI nhìn thấy, để số dòng trong câu trả lời khớp với tên bài
            try { rows.Add(new Row(pair with { A = request.NameA, B = request.NameB }, request.Similarity, classNames, await checker.RunAsync(request, noClass ? null : Session(classNames)))); }
            finally { gate.Release(); }
        }));

        var ordered = rows.OrderBy(r => Array.IndexOf(RiskOrder, r.Pair.Expected)).ThenBy(r => r.Pair.Level)
            .ThenBy(r => r.Pair.A).ThenBy(r => r.Pair.B).ToList();
        var report = Report(langFolder + "/" + problem + $", prompt {version}" + (noClass ? " (2 công cụ, không có dữ liệu cả lớp)" : ""), options.Model, ordered)
                     + $"- Số request gửi AI: {meter.Summary.RequestCount} (trung bình {(double)meter.Summary.RequestCount / ordered.Count:F1} request/cặp).{Environment.NewLine}";
        var dir = Layer1AiPipelineToolsTests.Setting(root, "AI_REPORT_DIR") ?? Path.GetTempPath();
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"ai-pair-check-{langFolder}-{problem}.md");
        File.WriteAllText(path, report, new UTF8Encoding(false));
        File.WriteAllLines(Path.ChangeExtension(path, ".jsonl"), ordered.SelectMany(r => EvaluationLog.Lines(options.Model, options.ReasoningEffort,
            $"{langFolder}/{problem}", r.Pair.A, r.Pair.B, r.Pair.Expected, r.Pair.Level, r.Similarity, r.ClassNames, r.Run)), new UTF8Encoding(false));
        output.WriteLine($"Báo cáo: {path}");
        output.WriteLine(report);

        Assert.All(ordered, r => Assert.True(r.Run.Result.Success, $"{r.Pair.A}/{r.Pair.B}: {r.Run.Result.Error}"));
    }

    private static string Report(string problem, string model, List<Row> rows)
    {
        static bool Correct(Row r) => r.Run.Result.RiskLevel == r.Pair.Expected;
        static bool InGray(Row r) => r.Similarity >= 50 && r.Similarity < 85;
        static string Counts(IEnumerable<Row> group) =>
            string.Join(", ", RiskOrder.Select(risk => $"{risk} {group.Count(r => r.Run.Result.RiskLevel == risk)}"));

        var sb = new StringBuilder();
        sb.AppendLine($"# AI Lớp 2 (model {model}) — dataset/{problem}");
        sb.AppendLine();
        foreach (var expected in RiskOrder)
        {
            var group = rows.Where(r => r.Pair.Expected == expected).ToList();
            if (group.Count == 0) continue;
            sb.AppendLine($"- Kỳ vọng {expected}: {group.Count} cặp, AI chấm đúng {group.Count(Correct)}/{group.Count} ({Counts(group)}).");
            foreach (var level in group.Select(r => r.Pair.Level).Where(l => l != null && l != expected).Distinct().Order())
            {
                var byLevel = group.Where(r => r.Pair.Level == level).ToList();
                sb.AppendLine($"  - Mức {level}: đúng {byLevel.Count(Correct)}/{byLevel.Count} ({Counts(byLevel)}), nằm trong vùng xám 50-85% của Lớp 1 {byLevel.Count(InGray)}/{byLevel.Count}.");
            }
        }
        sb.AppendLine($"- AI lỗi/không qua Self-check: {rows.Count(r => !r.Run.Result.Success)}. Số lần Self-check chặn lỗi: {rows.Sum(r => r.Run.Attempts.Count(a => a.ValidationError != null))}.");
        sb.AppendLine($"- Gọi công cụ: {string.Join(", ", rows.SelectMany(r => r.Run.Attempts).SelectMany(a => a.ToolCalls).GroupBy(c => c.Name).Select(g => $"{g.Key} {g.Count()}"))}.");
        sb.AppendLine($"- Token: {rows.Sum(r => r.Run.Attempts.Sum(a => a.PromptTokens)):N0} vào (trong đó {rows.Sum(r => r.Run.Attempts.Sum(a => a.CacheHitTokens)):N0} lấy từ bộ đệm) + {rows.Sum(r => r.Run.Attempts.Sum(a => a.CompletionTokens)):N0} ra. Thời gian trung bình mỗi cặp: {rows.Average(r => r.Run.Attempts.Sum(a => a.LatencyMs)) / 1000:F1} s.");
        sb.AppendLine();
        sb.AppendLine("| Bài A | Bài B | Kỳ vọng | Mức | Lớp 1 | AI | Đúng | Lần thử | Công cụ | Self-check chặn | Giải thích |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var r in rows)
        {
            var errors = string.Join("; ", r.Run.Attempts.Where(a => a.ValidationError != null).Select(a => a.ValidationError!.ReplaceLineEndings(" ")));
            var explanation = (r.Run.Result.Success ? r.Run.Result.Explanation : r.Run.Result.Error ?? "").ReplaceLineEndings(" ").Replace("|", "\\|");
            sb.AppendLine($"| {r.Pair.A} | {r.Pair.B} | {r.Pair.Expected} | {r.Pair.Level ?? "-"} | {r.Similarity:F1}% | {r.Run.Result.RiskLevel} | {(Correct(r) ? "✓" : "✗")} | {r.Run.Result.Attempts} | {r.Run.Attempts.Sum(a => a.ToolCalls.Count)} | {errors.Replace("|", "\\|")} | {explanation} |");
        }
        return sb.ToString();
    }
}
