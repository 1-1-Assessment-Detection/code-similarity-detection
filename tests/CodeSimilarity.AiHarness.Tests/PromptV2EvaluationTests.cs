using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.Api.Services;
using Xunit.Abstractions;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Chỉ chạy khi đặt RUN_AI_TESTS=1, vì gọi DeepSeek thật (tốn phí).</summary>
public sealed class AiFactAttribute : FactAttribute
{
    public AiFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("RUN_AI_TESTS") != "1")
            Skip = "Đặt RUN_AI_TESTS=1 để chạy test gọi DeepSeek thật.";
    }
}

/// <summary>
/// Đánh giá AI Lớp 2 (Prompt v2) trên toàn bộ bộ dữ liệu có nhãn (C++ và Python), mặc định chạy 3 lần/cặp.
/// Chỉ chạy khi RUN_AI_TESTS=1. Sinh 1 báo cáo tổng hợp trực quan + 3 file log bàn giao Tuần 4 trong docs/reports/week-04/.
/// </summary>
[Trait("Category", "AI")]
public class PromptV2EvaluationTests(ITestOutputHelper output)
{
    private static readonly string[] Problems = ["problem_1", "problem_2", "quicksort", "dfs"];
    private static readonly string[] RiskOrder = ["high", "medium", "low"];

    private sealed record LabeledPair(string Lang, string Problem, string A, string B, string Expected, string? Level);
    private sealed record EvalRow(LabeledPair Pair, double Layer1Similarity, int LinesA, IReadOnlyList<PairCheckRun> Runs);

    [AiFact]
    public async Task EvaluatePromptV2_AndGenerateReportAndLogs()
    {
        var root = Layer1AiPipelineToolsTests.RepoRoot();
        var runsPerPair = int.TryParse(Layer1AiPipelineToolsTests.Setting(root, "AI_EVAL_RUNS"), out var r) && r > 0 ? r : 3;
        var parallelism = int.TryParse(Layer1AiPipelineToolsTests.Setting(root, "AI_EVAL_PARALLEL"), out var p) && p > 0 ? p : 4;
        var langs = (Layer1AiPipelineToolsTests.Setting(root, "AI_EVAL_LANGS") ?? "cpp,python")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var reportDir = Layer1AiPipelineToolsTests.Setting(root, "AI_REPORT_DIR")
                        ?? Path.Combine(root, "docs", "reports", "week-04");
        Directory.CreateDirectory(reportDir);

        var labels = LoadLabels(Path.Combine(root, "dataset", "expected_risk.json"));

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
        var options = new DeepSeekOptions
        {
            ApiKey = Layer1AiPipelineToolsTests.Setting(root, "AI_API_KEY")
                     ?? throw new InvalidOperationException("Thiếu AI_API_KEY trong biến môi trường hoặc .env.local.")
        };
        if (Layer1AiPipelineToolsTests.Setting(root, "AI_MODEL") is { } model) options.Model = model;
        var checker = new AiPairChecker(new DeepSeekClient(http, options));

        var allRows = new List<EvalRow>();
        foreach (var lang in langs)
        {
            foreach (var problem in Problems)
            {
                var rows = await EvaluateProblemAsync(root, lang, problem, labels, checker, runsPerPair, parallelism);
                allRows.AddRange(rows);
            }
        }

        Assert.NotEmpty(allRows);
        var failed = allRows.SelectMany(row => row.Runs.Select((run, idx) => (row, run, idx)))
            .Where(x => !x.run.Result.Success).ToList();
        var succeeded = allRows.Sum(x => x.Runs.Count) - failed.Count;
        Assert.True(succeeded > 0, $"Không có lượt gọi AI nào thành công (lỗi đầu tiên: {allRows[0].Runs[0].Result.Error}). Không ghi đè báo cáo.");

        // Nếu có lượt lỗi (vd hết số dư giữa chừng), ghi sang file *-partial.md để không ghi đè báo cáo sạch đã lưu
        var suffix = failed.Count > 0 ? "-partial" : "";
        var reportPath = Path.Combine(reportDir, $"prompt-v2-evaluation-report{suffix}.md");
        var log1Path = Path.Combine(reportDir, $"log-1-ai-tool-calls{suffix}.md");
        var log2Path = Path.Combine(reportDir, $"log-2-selfcheck-line-error{suffix}.md");
        var log3Path = Path.Combine(reportDir, $"log-3-level4-detection{suffix}.md");

        var utf8 = new UTF8Encoding(false);
        File.WriteAllText(reportPath, BuildMainReport(options.Model, runsPerPair, langs, allRows), utf8);
        File.WriteAllText(log1Path, BuildToolCallsLog(allRows), utf8);
        File.WriteAllText(log2Path, await BuildSelfCheckLogAsync(root, allRows), utf8);
        File.WriteAllText(log3Path, BuildLevel4Log(allRows), utf8);

        output.WriteLine($"Báo cáo tổng hợp: {reportPath}");
        output.WriteLine($"Log 1 (Tool calls): {log1Path}");
        output.WriteLine($"Log 2 (Self-check): {log2Path}");
        output.WriteLine($"Log 3 (Mức 4): {log3Path}");
        output.WriteLine($"Tổng cặp: {allRows.Count} | Tổng lượt: {allRows.Sum(x => x.Runs.Count)} | Lỗi: {failed.Count}");
        Assert.Empty(failed);
    }

    private sealed record LabelItem(string File, string CopiedFrom, string Level, string ExpectedRisk);

    private static List<LabelItem> LoadLabels(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.EnumerateArray().Select(e => new LabelItem(
            e.GetProperty("file").GetString()!,
            e.GetProperty("copiedFrom").GetString()!,
            e.GetProperty("level").ToString(),
            e.GetProperty("expected_risk").GetString()!)).ToList();
    }

    private async Task<List<EvalRow>> EvaluateProblemAsync(
        string root, string lang, string problem, List<LabelItem> labels,
        AiPairChecker checker, int runsPerPair, int parallelism)
    {
        var isPy = lang.Equals("python", StringComparison.OrdinalIgnoreCase);
        var langFolder = isPy ? "python" : "cplusplus";
        var ext = isPy ? ".py" : ".cpp";
        var folder = Path.Combine(root, "dataset", langFolder, problem);
        if (!Directory.Exists(folder)) return [];

        var templatePath = Path.Combine(folder, "template" + ext);
        var template = File.Exists(templatePath) ? File.ReadAllText(templatePath) : null;
        var files = Directory.GetFiles(folder, "*" + ext, SearchOption.AllDirectories)
            .Where(p => !Path.GetFileName(p).StartsWith("template", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .Select(p => new InputFile(Path.GetFileNameWithoutExtension(p), File.ReadAllText(p)))
            .ToList();
        var names = files.Select(f => f.Name).ToHashSet();

        var pairs = new List<LabeledPair>();
        var originals = files.Select(f => f.Name).Where(n => n.EndsWith("_sub")).ToList();
        for (var i = 0; i < originals.Count; i++)
            for (var j = i + 1; j < originals.Count; j++)
                pairs.Add(new LabeledPair(lang, problem, originals[i], originals[j], "low", null));

        foreach (var label in labels)
        {
            if (!label.File.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) continue;
            if (label.Level == "0") continue; // Mức 0 = chép nguyên văn, Lớp 1 tự bắt
            var a = Path.GetFileNameWithoutExtension(label.CopiedFrom);
            var b = Path.GetFileNameWithoutExtension(label.File);
            if (!names.Contains(a) || !names.Contains(b)) continue;
            pairs.Add(new LabeledPair(lang, problem, a, b, label.ExpectedRisk, label.Level));
        }
        if (pairs.Count == 0) return [];

        var all = new PairSelectionOptions { MinSimilarity = 0, MaxSimilarity = 101, MaxPairs = int.MaxValue };
        var pipeline = await AnalysisPipeline.RunAsync(files, template, isPy ? "python" : "cpp", null, all);
        var session = new ScanSessionContext("eval", problem,
            isPy ? SourceLanguage.Python : SourceLanguage.Cpp, template,
            files.Select(f => new SessionSubmission(f.Name, f.Code)).ToList());

        var bag = new ConcurrentBag<EvalRow>();
        using var gate = new SemaphoreSlim(parallelism);

        await Task.WhenAll(pairs.Select(async pair =>
        {
            var req = pipeline.AiCandidates.SingleOrDefault(c =>
                          (c.NameA == pair.A && c.NameB == pair.B) || (c.NameA == pair.B && c.NameB == pair.A));
            if (req == null)
            {
                var outcome = pipeline.Pairs.SingleOrDefault(p =>
                    (p.NameA == pair.A && p.NameB == pair.B) || (p.NameA == pair.B && p.NameB == pair.A));
                var sim = outcome == null ? 0 : Math.Round(outcome.Result.Jaccard * 100, 2);
                req = new PairCheckRequest(pair.A, pair.B,
                    AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == pair.A).Code, template, isPy ? "python" : "cpp"),
                    AnalysisPipeline.CleanForDisplay(files.Single(f => f.Name == pair.B).Code, template, isPy ? "python" : "cpp"),
                    sim, [], [], template, isPy ? "python" : "cpp");
            }

            var runs = new PairCheckRun[runsPerPair];
            await Task.WhenAll(Enumerable.Range(0, runsPerPair).Select(async idx =>
            {
                await gate.WaitAsync();
                try
                {
                    var run = await checker.RunAsync(req, session);
                    if (!run.Result.Success && run.Result.Error?.StartsWith("Gọi AI thất bại:") == true)
                        run = await checker.RunAsync(req, session);
                    runs[idx] = run;
                }
                finally { gate.Release(); }
            }));

            var linesA = req.CodeA.Split('\n').Length;
            bag.Add(new EvalRow(pair, req.Similarity, linesA, runs));
        }));

        return bag.OrderBy(r => Array.IndexOf(RiskOrder, r.Pair.Expected))
            .ThenBy(r => r.Pair.Level ?? "")
            .ThenBy(r => r.Pair.A).ThenBy(r => r.Pair.B).ToList();
    }

    private static string BuildMainReport(string model, int runsPerPair, string[] langs, List<EvalRow> rows)
    {
        var sb = new StringBuilder();
        var totalRuns = rows.Sum(r => r.Runs.Count);
        sb.AppendLine($"# Báo cáo Đánh giá AI Lớp 2 — Prompt {PairCheckPrompt.CurrentVersion} (Tuần 4)");
        sb.AppendLine();
        sb.AppendLine($"> **Model:** `{model}` · **Ngôn ngữ:** `{string.Join(", ", langs)}` · **Số lần chạy/cặp:** `{runsPerPair}` · **Tổng cặp:** `{rows.Count}` ({totalRuns} lượt gọi) · **Thời gian xuất:** `{DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}`");
        sb.AppendLine();
        sb.AppendLine("**Lệnh chạy lại báo cáo (1 lệnh duy nhất):**");
        sb.AppendLine("```powershell");
        sb.AppendLine("docker run --rm -v \"${PWD}:/repo\" -w /repo -e RUN_AI_TESTS=1 mcr.microsoft.com/dotnet/sdk:10.0 dotnet test tests/CodeSimilarity.AiHarness.Tests --filter \"FullyQualifiedName~EvaluatePromptV2_AndGenerateReportAndLogs\"");
        sb.AppendLine("```");
        sb.AppendLine();

        // 1. Tổng quan nhanh
        sb.AppendLine("## 1. Tổng quan nhanh (KPI)");
        sb.AppendLine();
        sb.AppendLine("| Phạm vi | Số cặp | Tổng lượt | Chấm đúng | Độ ổn định | Báo nhầm (FP) | Self-check chặn | TB giây/lượt |");
        sb.AppendLine("| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |");
        foreach (var lang in langs)
            AppendKpiRow(sb, lang == "cpp" ? "C++" : "Python", rows.Where(r => r.Pair.Lang == lang).ToList());
        if (langs.Length > 1)
            AppendKpiRow(sb, "**Tổng cộng**", rows);
        sb.AppendLine();

        // 2. Tỷ lệ phát hiện theo Mức 1-4 & Medium
        sb.AppendLine("## 2. Tỷ lệ phát hiện theo Mức độ sao chép (Mức 1–4 & Medium)");
        sb.AppendLine();
        sb.AppendLine("| Ngôn ngữ | Nhóm / Mức | Kỳ vọng | Số cặp | Đúng / Tổng lượt | Tỷ lệ | Độ ổn định | Phân bố (H / M / L) |");
        sb.AppendLine("| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |");
        foreach (var lang in langs)
        {
            var langName = lang == "cpp" ? "C++" : "Python";
            var lRows = rows.Where(r => r.Pair.Lang == lang).ToList();
            foreach (var level in new[] { "1", "2", "3", "4", "medium" })
            {
                var group = lRows.Where(r => r.Pair.Level == level).ToList();
                if (group.Count == 0) continue;
                var label = level == "medium" ? "Medium (chép 1 phần)" : $"Mức {level}";
                AppendGroupRow(sb, langName, label, group[0].Pair.Expected, group);
            }
        }
        sb.AppendLine();

        // 3. Tỷ lệ báo nhầm (False Positive) — tách 2 mục riêng
        sb.AppendLine("## 3. Tỷ lệ báo nhầm (False Positive — cặp kỳ vọng `low`)");
        sb.AppendLine();
        sb.AppendLine("### 3.1. 20 cặp tự làm (`problem_1` + `problem_2`)");
        sb.AppendLine();
        sb.AppendLine("| Ngôn ngữ | Bài toán | Số cặp | Đúng (`low`) | Báo nhầm (`medium`/`high`) | Tỷ lệ báo nhầm | Độ ổn định | Phân bố (H / M / L) |");
        sb.AppendLine("| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |");
        foreach (var lang in langs)
        {
            var langName = lang == "cpp" ? "C++" : "Python";
            foreach (var prob in new[] { "problem_1", "problem_2" })
            {
                var g = rows.Where(r => r.Pair.Lang == lang && r.Pair.Problem == prob && r.Pair.Expected == "low").ToList();
                if (g.Count == 0) continue;
                AppendFpRow(sb, langName, prob, g);
            }
            var gAll = rows.Where(r => r.Pair.Lang == lang && r.Pair.Problem is "problem_1" or "problem_2" && r.Pair.Expected == "low").ToList();
            if (gAll.Count > 0) AppendFpRow(sb, langName, "**Tổng 20 cặp tự làm**", gAll);
        }
        sb.AppendLine();

        sb.AppendLine("### 3.2. Các cặp thuật toán chuẩn (`QuickSort` và `DFS` độc lập)");
        sb.AppendLine();
        sb.AppendLine("| Ngôn ngữ | Cặp bài | Lớp 1 | Báo nhầm | Độ ổn định | Phân bố (H / M / L) |");
        sb.AppendLine("| :--- | :--- | :---: | :---: | :---: | :---: |");
        foreach (var r in rows.Where(r => r.Pair.Problem is "quicksort" or "dfs" && r.Pair.Expected == "low"))
        {
            var fpCount = r.Runs.Count(x => x.Result.RiskLevel != "low");
            sb.AppendLine($"| {(r.Pair.Lang == "cpp" ? "C++" : "Python")} | `{r.Pair.A}` vs `{r.Pair.B}` | {r.Layer1Similarity:F1}% | {fpCount}/{r.Runs.Count} | {StabilityBadge(r)} | {RiskDist(r.Runs)} |");
        }
        sb.AppendLine();

        // 4. Phân tích Mức 4 & vùng xám Lớp 1 (50-85%)
        sb.AppendLine("## 4. Mức 4 và vùng xám Lớp 1 (50–85%, `PairSelector`)");
        sb.AppendLine();
        var l4Rows = rows.Where(r => r.Pair.Level == "4").ToList();
        var inGray = l4Rows.Where(r => r.Layer1Similarity >= 50 && r.Layer1Similarity < 85).ToList();
        var missed = l4Rows.Where(r => r.Layer1Similarity < 50).ToList();
        var highL1 = l4Rows.Where(r => r.Layer1Similarity >= 85).ToList();
        sb.AppendLine($"- Tổng số cặp Mức 4: **{l4Rows.Count}** | Vào vùng xám 50–85%: **{inGray.Count}/{l4Rows.Count}** | Đạt >= 85%: **{highL1.Count}/{l4Rows.Count}** | Bị Lớp 1 chấm **< 50% (bị bỏ sót)**: **{missed.Count}/{l4Rows.Count}**");
        sb.AppendLine();
        sb.AppendLine("| Ngôn ngữ | Bài toán | Cặp Mức 4 | Điểm Lớp 1 | Trạng thái `PairSelector` | Độ ổn định | Phân bố (H / M / L) |");
        sb.AppendLine("| :--- | :--- | :--- | :---: | :--- | :---: | :---: |");
        foreach (var r in l4Rows)
        {
            var status = r.Layer1Similarity >= 85 ? ">= 85% (Lớp 1 bắt thẳng)"
                : r.Layer1Similarity >= 50 ? "Vùng xám 50–85% (gửi AI)"
                : "Bị bỏ sót (< 50%)";
            sb.AppendLine($"| {(r.Pair.Lang == "cpp" ? "C++" : "Python")} | `{r.Pair.Problem}` | `{r.Pair.A}` vs `{r.Pair.B}` | **{r.Layer1Similarity:F1}%** | {status} | {StabilityBadge(r)} | {RiskDist(r.Runs)} |");
        }
        sb.AppendLine();

        // 5. Thống kê Công cụ, Self-check, Token & Thời gian
        sb.AppendLine("## 5. Thống kê Công cụ (Tools), Self-check, Token & Thời gian");
        sb.AppendLine();
        var allAttempts = rows.SelectMany(r => r.Runs).SelectMany(run => run.Attempts).ToList();
        var toolGroups = allAttempts.SelectMany(a => a.ToolCalls).GroupBy(t => t.Name).OrderByDescending(g => g.Count()).ToList();
        sb.AppendLine("| Chỉ số | C++ | Python | Tổng cộng |");
        sb.AppendLine("| :--- | :---: | :---: | :---: |");
        foreach (var tg in toolGroups)
        {
            var cCount = CountTool(rows, "cpp", tg.Key);
            var pCount = CountTool(rows, "python", tg.Key);
            sb.AppendLine($"| Tool `{tg.Key}` | {cCount:N0} | {pCount:N0} | **{cCount + pCount:N0}** |");
        }
        var scCpp = CountSelfCheckBlocks(rows, "cpp");
        var scPy = CountSelfCheckBlocks(rows, "python");
        sb.AppendLine($"| Self-check chặn lỗi | {scCpp:N0} | {scPy:N0} | **{scCpp + scPy:N0}** |");
        sb.AppendLine($"| Token đầu vào (TB/lượt) | {AvgPromptTokens(rows, "cpp"):N0} | {AvgPromptTokens(rows, "python"):N0} | **{AvgPromptTokens(rows, null):N0}** |");
        sb.AppendLine($"| Token đầu ra (TB/lượt) | {AvgCompletionTokens(rows, "cpp"):N0} | {AvgCompletionTokens(rows, "python"):N0} | **{AvgCompletionTokens(rows, null):N0}** |");
        sb.AppendLine($"| Tổng Token (vào + ra) | {TotalTokens(rows, "cpp"):N0} | {TotalTokens(rows, "python"):N0} | **{TotalTokens(rows, null):N0}** |");
        sb.AppendLine($"| Thời gian TB / lượt chấm | {AvgLatencySec(rows, "cpp"):F1} s | {AvgLatencySec(rows, "python"):F1} s | **{AvgLatencySec(rows, null):F1} s** |");
        sb.AppendLine();

        // 6. Bảng chi tiết từng cặp
        sb.AppendLine("## 6. Bảng chi tiết toàn bộ các cặp");
        sb.AppendLine();
        foreach (var lang in langs)
        {
            sb.AppendLine($"### 6.{(lang == "cpp" ? "1. Bộ C++" : "2. Bộ Python")}");
            sb.AppendLine();
            sb.AppendLine("| Bài toán | Bài A | Bài B | Kỳ vọng | Mức | Lớp 1 | AI (3 lần) | Đúng | Ổn định | TB Tool | TB (s) |");
            sb.AppendLine("| :--- | :--- | :--- | :---: | :---: | ---: | :---: | :---: | :---: | ---: | ---: |");
            foreach (var r in rows.Where(x => x.Pair.Lang == lang))
            {
                var ok = r.Runs.Count(x => x.Result.RiskLevel == r.Pair.Expected);
                var verdicts = string.Join(" / ", r.Runs.Select(x => ShortRisk(x.Result.RiskLevel)));
                var avgTools = r.Runs.Average(x => x.Attempts.Sum(a => a.ToolCalls.Count));
                var avgSec = r.Runs.Average(x => x.Attempts.Sum(a => a.LatencyMs)) / 1000.0;
                sb.AppendLine($"| `{r.Pair.Problem}` | `{r.Pair.A}` | `{r.Pair.B}` | `{r.Pair.Expected}` | {r.Pair.Level ?? "tự làm"} | {r.Layer1Similarity:F1}% | {verdicts} | {ok}/{r.Runs.Count} | {StabilityBadge(r)} | {avgTools:F1} | {avgSec:F1} |");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string BuildToolCallsLog(List<EvalRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Bằng chứng 1 (Tuần 4): Log AI gọi công cụ (Tools)");
        sb.AppendLine();
        sb.AppendLine("Trích các phiên chạy thật của AI Lớp 2 (Prompt v2) có gọi công cụ tra cứu (`xem_doan_giong`, `xem_code_mau_giang_vien`, `dem_tan_suat_ca_lop`).");
        sb.AppendLine();

        var toolNames = new[] { "xem_doan_giong", "xem_code_mau_giang_vien", "dem_tan_suat_ca_lop" };
        var picked = new List<(EvalRow Row, PairCheckRun Run)>();
        foreach (var tool in toolNames)
        {
            var match = rows.SelectMany(r => r.Runs.Select(run => (r, run)))
                .FirstOrDefault(x => x.run.Attempts.Any(a => a.ToolCalls.Any(t => t.Name == tool))
                                     && !picked.Any(p => p.Row.Pair == x.r.Pair));
            if (match.r != null) picked.Add(match);
        }
        if (picked.Count == 0)
            sb.AppendLine("_Không ghi nhận lượt gọi tool nào trong đợt chạy._");

        var idx = 0;
        foreach (var (row, run) in picked)
        {
            idx++;
            sb.AppendLine($"## Ví dụ {idx}: `{row.Pair.Lang}/{row.Pair.Problem}` — `{row.Pair.A}` vs `{row.Pair.B}` (Lớp 1: {row.Layer1Similarity:F1}% → AI: `{run.Result.RiskLevel}`)");
            sb.AppendLine();
            foreach (var attempt in run.Attempts)
            {
                foreach (var call in attempt.ToolCalls)
                {
                    sb.AppendLine($"- **Tool:** `{call.Name}` (Lần thử {attempt.AttemptNo})");
                    sb.AppendLine($"  - **Tham số AI gửi:** `{call.Arguments}`");
                    sb.AppendLine("  - **Kết quả trả về cho AI:**");
                    sb.AppendLine("    ```text");
                    sb.AppendLine("    " + call.Result.Replace("\r\n", "\n").Replace("\n", "\n    "));
                    sb.AppendLine("    ```");
                }
            }
            sb.AppendLine($"- **Kết luận AI:** `{run.Result.RiskLevel}` — {run.Result.Explanation}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static async Task<string> BuildSelfCheckLogAsync(string root, List<EvalRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Bằng chứng 2 (Tuần 4): Log Self-check chặn lỗi số dòng");
        sb.AppendLine();

        var realBlocks = rows.SelectMany(r => r.Runs.SelectMany(run => run.Attempts
                .Where(IsRealSelfCheckBlock).Select(a => (r, run, a))))
            .ToList();

        sb.AppendLine($"## 1. Các lần Self-check chặn lỗi trong đợt chạy thật với DeepSeek ({realBlocks.Count} lần)");
        sb.AppendLine();
        if (realBlocks.Count == 0)
        {
            sb.AppendLine("_Trong đợt chạy thật này, Prompt v2 không tự vi phạm Self-check lần nào (0 lỗi). Xem mục 2 bên dưới cho ca dựng cố tình gây lỗi số dòng theo đúng yêu cầu Issue #46._");
        }
        else
        {
            foreach (var (r, run, a) in realBlocks.Take(5))
            {
                sb.AppendLine($"- **Cặp:** `{r.Pair.Lang}/{r.Pair.Problem}` — `{r.Pair.A}` vs `{r.Pair.B}` (Lần thử {a.AttemptNo})");
                sb.AppendLine($"  - **Lỗi Self-check chặn:** `{a.ValidationError}`");
                sb.AppendLine($"  - **Kết quả cuối sau khi thử lại:** `{run.Result.RiskLevel}` (tổng {run.Result.Attempts} lần thử)");
            }
        }
        sb.AppendLine();

        // Ca dựng cố tình gây sai số dòng trên cặp thật của problem_1
        sb.AppendLine("## 2. Ca kiểm chứng cố tình gây lỗi số dòng vượt quá số dòng bài A");
        sb.AppendLine();
        var codeA = File.ReadAllText(Path.Combine(root, "dataset", "cplusplus", "problem_1", "submissions", "chatgpt_sub.cpp"));
        var codeB = File.ReadAllText(Path.Combine(root, "dataset", "cplusplus", "problem_1", "variants", "chatgpt_L4.cpp"));
        var lineCountA = codeA.Split('\n').Length;

        var fake = new FakeDeepSeek()
            .Reply("{\"risk_level\":\"high\",\"matched_lines\":[{\"from_line\":1,\"to_line\":9999}],\"ai_explanation\":\"Hai bài có cấu trúc tương đồng ở các hàm xử lý chính.\"}")
            .Reply("{\"risk_level\":\"high\",\"matched_lines\":[{\"from_line\":1,\"to_line\":20}],\"ai_explanation\":\"Hai bài giống nhau rõ rệt về cấu trúc điều khiển và thứ tự xử lý dù đã đổi tên biến.\"}");
        var demoChecker = new AiPairChecker(fake.CreateClient());
        var demoRun = await demoChecker.RunAsync(new PairCheckRequest("chatgpt_sub", "chatgpt_L4", codeA, codeB, 62.5, [], [], null, "cpp"));

        sb.AppendLine($"- **Cặp bài:** `chatgpt_sub.cpp` ({lineCountA} dòng) vs `chatgpt_L4.cpp`");
        sb.AppendLine($"- **Tổng số lần thử:** `{demoRun.Result.Attempts}` | **Kết quả cuối:** `{(demoRun.Result.Success ? "Hợp lệ — " + demoRun.Result.RiskLevel : "Thất bại")}`");
        sb.AppendLine();
        foreach (var att in demoRun.Attempts)
        {
            sb.AppendLine($"### Lần thử {att.AttemptNo}");
            sb.AppendLine($"- **Raw JSON từ AI:** `{att.RawResponse}`");
            sb.AppendLine($"- **Kết quả Self-check:** {(att.ValidationError == null ? "Hợp lệ (cho qua)" : $"Bị chặn: `{att.ValidationError}`")}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string BuildLevel4Log(List<EvalRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Bằng chứng 3 (Tuần 4): Bắt và giải thích các cặp Mức 4 (`*_L4`)");
        sb.AppendLine();

        foreach (var lang in new[] { "cpp", "python" })
        {
            var l4 = rows.Where(r => r.Pair.Lang == lang && r.Pair.Level == "4").ToList();
            if (l4.Count == 0) continue;
            sb.AppendLine($"## {(lang == "cpp" ? "1. Bộ C++ (`dataset/cplusplus/problem_1/variants/*_L4.cpp` & `quicksort_L4.cpp`)" : "2. Bộ Python (`dataset/python/problem_1/variants/*_L4.py` & `quicksort_L4.py`)")}");
            sb.AppendLine();
            foreach (var r in l4)
            {
                var verdicts = string.Join(" / ", r.Runs.Select(x => x.Result.RiskLevel));
                var best = r.Runs.FirstOrDefault(x => x.Result.Success) ?? r.Runs[0];
                var ranges = best.Result.MatchedLinesA.Count == 0
                    ? "(trống)"
                    : string.Join(", ", best.Result.MatchedLinesA.Select(s => $"{s.FromLine}–{s.ToLine}"));
                sb.AppendLine($"### `{r.Pair.A}` vs `{r.Pair.B}` (`{r.Pair.Problem}`)");
                sb.AppendLine($"- **Điểm Lớp 1:** `{r.Layer1Similarity:F1}%` | **Kết quả AI (3 lần):** `{verdicts}` | **Ổn định:** {StabilityBadge(r)}");
                sb.AppendLine($"- **Dòng trùng bài A (`matched_lines`):** `{ranges}`");
                sb.AppendLine($"- **Giải thích của AI:** {best.Result.Explanation}");
                sb.AppendLine();
            }
        }
        return sb.ToString();
    }

    private static void AppendKpiRow(StringBuilder sb, string scope, List<EvalRow> group)
    {
        if (group.Count == 0) return;
        var totalRuns = group.Sum(r => r.Runs.Count);
        var correctRuns = group.Sum(r => r.Runs.Count(x => x.Result.RiskLevel == r.Pair.Expected));
        var stablePairs = group.Count(IsStable);
        var lowRuns = group.Where(r => r.Pair.Expected == "low").SelectMany(r => r.Runs).ToList();
        var fpRuns = lowRuns.Count(x => x.Result.RiskLevel != "low");
        var scBlocks = group.SelectMany(r => r.Runs).SelectMany(x => x.Attempts).Count(IsRealSelfCheckBlock);
        var avgSec = group.SelectMany(r => r.Runs).Average(x => x.Attempts.Sum(a => a.LatencyMs)) / 1000.0;
        var fpText = lowRuns.Count == 0 ? "-" : $"{fpRuns}/{lowRuns.Count} ({100.0 * fpRuns / lowRuns.Count:F1}%)";
        sb.AppendLine($"| {scope} | {group.Count} | {totalRuns} | {correctRuns}/{totalRuns} ({100.0 * correctRuns / totalRuns:F1}%) | {stablePairs}/{group.Count} ({100.0 * stablePairs / group.Count:F1}%) | {fpText} | {scBlocks} | {avgSec:F1} s |");
    }

    private static void AppendGroupRow(StringBuilder sb, string lang, string label, string expected, List<EvalRow> group)
    {
        var total = group.Sum(r => r.Runs.Count);
        var ok = group.Sum(r => r.Runs.Count(x => x.Result.RiskLevel == expected));
        var pct = 100.0 * ok / total;
        var stable = group.Count(IsStable);
        var h = group.Sum(r => r.Runs.Count(x => x.Result.RiskLevel == "high"));
        var m = group.Sum(r => r.Runs.Count(x => x.Result.RiskLevel == "medium"));
        var l = group.Sum(r => r.Runs.Count(x => x.Result.RiskLevel == "low"));
        sb.AppendLine($"| {lang} | {label} | `{expected}` | {group.Count} | {ok}/{total} | **{pct:F1}%** | {stable}/{group.Count} | {h} / {m} / {l} |");
    }

    private static void AppendFpRow(StringBuilder sb, string lang, string name, List<EvalRow> group)
    {
        var total = group.Sum(r => r.Runs.Count);
        var ok = group.Sum(r => r.Runs.Count(x => x.Result.RiskLevel == "low"));
        var fp = total - ok;
        var stable = group.Count(IsStable);
        sb.AppendLine($"| {lang} | {name} | {group.Count} | {ok}/{total} | {fp}/{total} | **{100.0 * fp / total:F1}%** | {stable}/{group.Count} | {RiskDist(group.SelectMany(r => r.Runs))} |");
    }

    private static string RiskDist(IEnumerable<PairCheckRun> runs)
    {
        var list = runs.ToList();
        return $"{list.Count(x => x.Result.RiskLevel == "high")} / {list.Count(x => x.Result.RiskLevel == "medium")} / {list.Count(x => x.Result.RiskLevel == "low")}";
    }

    private static bool IsStable(EvalRow r) => r.Runs.Select(x => x.Result.RiskLevel).Distinct().Count() == 1;
    private static string StabilityBadge(EvalRow r) => IsStable(r) ? $"{r.Runs.Count}/{r.Runs.Count}" : "Dao động";
    private static string ShortRisk(string risk) => risk switch { "high" => "H", "medium" => "M", "low" => "L", _ => "?" };

    private static IEnumerable<PairCheckRun> FilterRuns(List<EvalRow> rows, string? lang) =>
        (lang == null ? rows : rows.Where(r => r.Pair.Lang == lang)).SelectMany(r => r.Runs);

    private static int CountTool(List<EvalRow> rows, string lang, string tool) =>
        FilterRuns(rows, lang).SelectMany(x => x.Attempts).SelectMany(a => a.ToolCalls).Count(t => t.Name == tool);

    private static bool IsRealSelfCheckBlock(AiAttemptLog a) =>
        a.ValidationError != null && !a.ValidationError.StartsWith("Gọi AI thất bại:", StringComparison.Ordinal);

    private static int CountSelfCheckBlocks(List<EvalRow> rows, string lang) =>
        FilterRuns(rows, lang).SelectMany(x => x.Attempts).Count(IsRealSelfCheckBlock);

    private static double AvgPromptTokens(List<EvalRow> rows, string? lang)
    {
        var runs = FilterRuns(rows, lang).ToList();
        return runs.Count == 0 ? 0 : runs.Average(x => x.Attempts.Sum(a => a.PromptTokens));
    }

    private static double AvgCompletionTokens(List<EvalRow> rows, string? lang)
    {
        var runs = FilterRuns(rows, lang).ToList();
        return runs.Count == 0 ? 0 : runs.Average(x => x.Attempts.Sum(a => a.CompletionTokens));
    }

    private static long TotalTokens(List<EvalRow> rows, string? lang) =>
        FilterRuns(rows, lang).Sum(x => (long)x.Attempts.Sum(a => a.PromptTokens + a.CompletionTokens));

    private static double AvgLatencySec(List<EvalRow> rows, string? lang)
    {
        var runs = FilterRuns(rows, lang).ToList();
        return runs.Count == 0 ? 0 : runs.Average(x => x.Attempts.Sum(a => a.LatencyMs)) / 1000.0;
    }
}
