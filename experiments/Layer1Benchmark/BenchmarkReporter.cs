#if FULL_CLI
using System.Globalization;
using CodeSimilarity.Api.Services;
using CodeSimilarity.Matching;
using System.Text;
using System.Text.Json;

static class BenchmarkReporter
{
    public static void PrintBranches(List<(string Branch, string Commit, string Arch)> rows)
    {
        Console.WriteLine("Available Layer 1 branches:");
        Console.WriteLine($"{"Branch",-56} {"Commit",-10} Architecture");
        Console.WriteLine(new string('-', 105));
        foreach (var (branch, commit, arch) in rows)
            Console.WriteLine($"{branch,-56} {commit,-10} {arch}");
    }

    public static void PrintPairReport(
        string nameA, string pathA, string codeA,
        string nameB, string pathB, string codeB,
        string? pathTpl, string lang,
        TargetRun? baseRun, TargetRun headRun, int maxLines)
    {
        var linesA = codeA.Replace("\r\n", "\n").Split('\n');
        var linesB = codeB.Replace("\r\n", "\n").Split('\n');

        Console.WriteLine("=== LAYER 1 PAIR COMPARISON ===");
        Console.WriteLine($"File A   : {pathA} ({linesA.Length} lines)");
        Console.WriteLine($"File B   : {pathB} ({linesB.Length} lines)");
        Console.WriteLine($"Template : {pathTpl ?? "(none)"} | Language: {lang}");
        if (baseRun is not null)
            Console.WriteLine($"Base     : {baseRun.Ref} ({baseRun.Commit}) [{baseRun.Architecture} | {baseRun.MetricKind}]");
        Console.WriteLine($"Head     : {headRun.Ref} ({headRun.Commit}) [{headRun.Architecture} | {headRun.MetricKind}]");
        Console.WriteLine();

        var basePair = baseRun is null ? null : ExtractPair(IndexGroup("pair", baseRun.Results["pair"]), "pair", nameA, nameB);
        var headPair = ExtractPair(IndexGroup("pair", headRun.Results["pair"]), "pair", nameA, nameB);

        if (baseRun is not null)
        {
            Console.WriteLine($"{"Metric",-20} {"Base",18} {"Head",18} {"Delta",14}");
            Console.WriteLine(new string('-', 72));
            PrintRow("MetricKind", baseRun.MetricKind, headRun.MetricKind, "");
            PrintRow("Status", basePair!.Status, headPair.Status, "");
            PrintRow("Spans count A/B", basePair.Counts, headPair.Counts, "");
            PrintRow("Warnings", baseRun.Results["pair"].Warnings.Length.ToString(), headRun.Results["pair"].Warnings.Length.ToString(), "");
            PrintRow("Score (%)", FmtPct(basePair!.Score), FmtPct(headPair.Score), FmtDeltaPct(headPair.Score - basePair.Score));
            PrintRow("Containment A (%)", FmtPct(basePair.ContainmentA), FmtPct(headPair.ContainmentA), FmtDeltaPct(headPair.ContainmentA - basePair.ContainmentA));
            PrintRow("Containment B (%)", FmtPct(basePair.ContainmentB), FmtPct(headPair.ContainmentB), FmtDeltaPct(headPair.ContainmentB - basePair.ContainmentB));
            PrintRow("SharedCount", basePair.SharedCount.ToString(), headPair.SharedCount.ToString(), $"{headPair.SharedCount - basePair.SharedCount:+#;-#;0}");
            PrintRow("Matched Lines A", FormatRanges(basePair.LinesA), FormatRanges(headPair.LinesA), "");
            PrintRow("Matched Lines B", FormatRanges(basePair.LinesB), FormatRanges(headPair.LinesB), "");
            PrintRow("AI Candidate", basePair.IsAiCandidate ? "Yes" : "No", headPair.IsAiCandidate ? "Yes" : "No", "");
            PrintRow("Time (ms)", $"{MedianMs(baseRun.Runs):F2}", $"{MedianMs(headRun.Runs):F2}", $"{MedianMs(headRun.Runs) - MedianMs(baseRun.Runs):+0.00;-0.00;0.00}");
        }
        else
        {
            Console.WriteLine($"Status: {headPair.Status} | Spans count A/B: {headPair.Counts} | Warnings: {headRun.Results["pair"].Warnings.Length}");
            Console.WriteLine($"Score            : {FmtPct(headPair.Score)} ({headRun.MetricKind})");
            Console.WriteLine($"Containment A/B  : {FmtPct(headPair.ContainmentA)} / {FmtPct(headPair.ContainmentB)} | SharedCount: {headPair.SharedCount}");
            Console.WriteLine($"Matched Lines A  : {FormatRanges(headPair.LinesA)}");
            Console.WriteLine($"Matched Lines B  : {FormatRanges(headPair.LinesB)}");
            Console.WriteLine($"AI Candidate     : {(headPair.IsAiCandidate ? "Yes" : "No")} | Time: {MedianMs(headRun.Runs):F2} ms");
        }

        if (baseRun?.MetricKind == "TokenDice" || headRun.MetricKind == "TokenDice")
            Console.WriteLine("Core uses SimilarityScore for both containments and counts matched regions as SharedCount.");
        if (basePair is not null)
        {
            PrintLineCoverageDiff("File A", basePair.LinesA, headPair.LinesA);
            PrintLineCoverageDiff("File B", basePair.LinesB, headPair.LinesB);
        }

        PrintWarnings("Base", baseRun?.Results.GetValueOrDefault("pair"));
        PrintWarnings("Head", headRun.Results.GetValueOrDefault("pair"));

        if (basePair is not null)
        {
            Console.WriteLine();
            Console.WriteLine($"--- [BASE: {baseRun!.Ref} ({baseRun.Commit})] Matched Regions ---");
            PrintSourceSpans(nameA, linesA, basePair.SpansA, maxLines);
            PrintSourceSpans(nameB, linesB, basePair.SpansB, maxLines);
        }

        Console.WriteLine();
        Console.WriteLine($"--- [HEAD: {headRun.Ref} ({headRun.Commit})] Matched Regions ---");
        PrintSourceSpans(nameA, linesA, headPair.SpansA, maxLines);
        PrintSourceSpans(nameB, linesB, headPair.SpansB, maxLines);
    }

    public static void PrintDatasetReport(
        LoadedDataset data, TargetRun? baseRun, TargetRun headRun,
        double threshold, string? focusLevel, string? outDir)
    {
        var rows = BuildComparisonRows(data, baseRun, headRun, threshold);
        int totalFiles = data.Batches.Sum(b => b.Files.Length);
        int totalPairs = rows.Count;
        int labeledPairs = rows.Count(r => r.Level is not null);

        Console.WriteLine("=== LAYER 1 REAL DATASET BENCHMARK ===");
        Console.WriteLine($"Dataset Root : {data.Root} ({data.Batches.Length} groups, {totalFiles} files, {totalPairs} pairs, {labeledPairs} labeled)");
        Console.WriteLine($"Threshold    : {threshold * 100:F0}%");
        Console.WriteLine();

        Console.WriteLine("--- Overview & Timing (AI Candidates, Skipped files) ---");
        Console.WriteLine($"{"Target",-8} {"Revision",-36} {"Commit",-9} {"Arch",-18} {"Min ms",9} {"Med ms",9} {"Max ms",9} {"AI",4} Skipped Deterministic SHA-256");
        Console.WriteLine(new string('-', 116));
        if (baseRun is not null)
            PrintTimingLine("Base", baseRun, rows.Count(r => r.Base?.IsAiCandidate == true));
        PrintTimingLine("Head", headRun, rows.Count(r => r.Head.IsAiCandidate));

        if (baseRun is not null)
        {
            var baseMed = MedianMs(baseRun.Runs);
            var headMed = MedianMs(headRun.Runs);
            var saved = baseMed - headMed;
            var pct = baseMed > 0 ? 100.0 * saved / baseMed : 0;
            var speedup = headMed > 0 ? baseMed / headMed : 0;
            Console.WriteLine($"Speed Delta  : {saved:+0.00;-0.00;0.00} ms ({pct:+0.00;-0.00;0.00}%) | Speedup: {speedup:F3}x | Changed pairs: {rows.Count(r => r.Changed)}");
        }
        if (baseRun?.MetricKind == "TokenDice" || headRun.MetricKind == "TokenDice")
            Console.WriteLine("Note         : Comparing Jaccard (Pipeline) vs TokenDice (Core); Core uses SimilarityScore for containments and matched regions for SharedCount.");

        Console.WriteLine();
        Console.WriteLine("--- Per-Group Breakdown ---");
        Console.WriteLine($"{"Group",-38} {"Lang",-6} {"Tpl",-3} {"Files",5} {"Pairs",5} {"Lbl",3} {"Base>=T",7} {"Head>=T",7} {"AI(H)",5}");
        Console.WriteLine(new string('-', 90));
        foreach (var b in data.Batches)
        {
            var gRows = rows.Where(r => r.Group == b.Group).ToList();
            var baseDet = baseRun is null ? "-" : gRows.Count(r => r.BaseDetected).ToString();
            var headDet = gRows.Count(r => r.HeadDetected).ToString();
            var headAi = gRows.Count(r => r.Head.IsAiCandidate).ToString();
            Console.WriteLine($"{b.Group,-38} {b.Language,-6} {(b.Template is null ? "No" : "Yes"),-3} {b.Files.Length,5} {gRows.Count,5} {gRows.Count(r => r.Level is not null),3} {baseDet,7} {headDet,7} {headAi,5}");
        }

        Console.WriteLine();
        Console.WriteLine("--- Accuracy by Level ---");
        Console.WriteLine($"{"Level",-12} {"Total",5} {"Base Det",12} {"Head Det",12} {"Delta",8}  Base accuracy / Head accuracy");
        Console.WriteLine(new string('-', 72));
        var levelOrder = new[] { "L0", "L1", "L2", "L3", "L4", "medium", "noCopied", "unlabelled" };
        foreach (var lvl in levelOrder)
        {
            var subset = rows.Where(r => (r.Level ?? "unlabelled") == lvl).ToList();
            if (subset.Count == 0) continue;
            var hDet = subset.Count(r => r.HeadDetected);
            var bDet = baseRun is null ? -1 : subset.Count(r => r.BaseDetected);
            var bStr = bDet < 0 ? "-" : $"{bDet}/{subset.Count} ({100.0 * bDet / subset.Count:F0}%)";
            var hStr = $"{hDet}/{subset.Count} ({100.0 * hDet / subset.Count:F0}%)";
            var dStr = bDet < 0 ? "-" : $"{hDet - bDet:+#;-#;0}";
            var bAcc = baseRun is null ? "-" : LevelAccuracy(lvl, subset, isBase: true);
            var hAcc = LevelAccuracy(lvl, subset, isBase: false);
            var note = $"{bAcc} / {hAcc}";
            Console.WriteLine($"{lvl,-12} {subset.Count,5} {bStr,12} {hStr,12} {dStr,8}  {note}");
        }

        var inspectRows = rows.Where(r => r.Changed || focusLevel == "all" ||
            (r.Level ?? "unlabelled") == focusLevel).ToList();

        if (inspectRows.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine($"--- Matched Regions & Score Diff ({inspectRows.Count} pairs: changed or level={focusLevel ?? "none"}) ---");
            Console.WriteLine("Level | Group | A | B | Score | A lines | B lines");
            foreach (var r in inspectRows)
            {
                var scoreStr = baseRun is null
                    ? $"{FmtPct(r.Head.Score)}"
                    : $"{FmtPct(r.Base!.Score)} -> {FmtPct(r.Head.Score)}";
                var linesAStr = baseRun is null
                    ? FormatRanges(r.Head.LinesA)
                    : $"{FormatRanges(r.Base!.LinesA)} -> {FormatRanges(r.Head.LinesA)}";
                var linesBStr = baseRun is null
                    ? FormatRanges(r.Head.LinesB)
                    : $"{FormatRanges(r.Base!.LinesB)} -> {FormatRanges(r.Head.LinesB)}";
                Console.WriteLine($"{r.Level ?? "unlabelled"} | {r.Group} | {r.FileA} | {r.FileB} | {scoreStr} | {linesAStr} | {linesBStr}");
            }
        }

        if (!string.IsNullOrWhiteSpace(outDir))
        {
            WriteArtifacts(outDir, data, baseRun, headRun, rows, threshold, inspectRows);
            Console.WriteLine();
            Console.WriteLine($"Exported: {outDir} (summary.json, pairs.csv, report.md)");
        }
    }

    static string LevelAccuracy(string level, IReadOnlyList<ComparisonRow> subset, bool isBase)
    {
        if (subset.Count == 0 || level == "unlabelled") return "-";
        int correct = level == "noCopied"
            ? subset.Count(r => isBase ? (!r.BaseDetected && r.Base!.Status != "skipped") : (!r.HeadDetected && r.Head.Status != "skipped"))
            : subset.Count(r => isBase ? r.BaseDetected : r.HeadDetected);
        return FmtPct(correct / (double)subset.Count);
    }

    static void WriteArtifacts(
        string outDir, LoadedDataset data, TargetRun? baseRun, TargetRun headRun,
        List<ComparisonRow> rows, double threshold, List<ComparisonRow> inspectRows)
    {
        Directory.CreateDirectory(outDir);

        var summary = new
        {
            datasetRoot = data.Root,
            threshold,
            groups = data.Batches.Length,
            submissions = data.Batches.Sum(b => b.Files.Length),
            pairs = rows.Count,
            labeled = rows.Count(r => r.Level is not null),
            baseRun = baseRun is null ? null : new
            {
                baseRun.Ref, baseRun.Commit, baseRun.Architecture, baseRun.MetricKind,
                minMs = MinMs(baseRun.Runs), medianMs = MedianMs(baseRun.Runs), maxMs = MaxMs(baseRun.Runs),
                hash = baseRun.Runs.Last().Hash, baseRun.Runs,
                aiCandidates = baseRun.Results.Values.Sum(g => g.Candidates.Length),
                skipped = baseRun.Results.Values.Sum(g => g.Skipped.Length)
            },
            headRun = new
            {
                headRun.Ref, headRun.Commit, headRun.Architecture, headRun.MetricKind,
                minMs = MinMs(headRun.Runs), medianMs = MedianMs(headRun.Runs), maxMs = MaxMs(headRun.Runs),
                hash = headRun.Runs.Last().Hash, headRun.Runs,
                aiCandidates = headRun.Results.Values.Sum(g => g.Candidates.Length),
                skipped = headRun.Results.Values.Sum(g => g.Skipped.Length)
            },
            speedup = baseRun != null && MedianMs(headRun.Runs) > 0 ? MedianMs(baseRun.Runs) / MedianMs(headRun.Runs) : (double?)null,
            savedPct = baseRun != null && MedianMs(baseRun.Runs) > 0 ? 100.0 * (MedianMs(baseRun.Runs) - MedianMs(headRun.Runs)) / MedianMs(baseRun.Runs) : (double?)null,
            levels = rows.GroupBy(r => r.Level ?? "unlabelled").Select(g =>
            {
                var list = g.ToList();
                return new
                {
                    level = g.Key, pairs = list.Count, headDetected = list.Count(r => r.HeadDetected),
                    baseDetected = baseRun == null ? (int?)null : list.Count(r => r.BaseDetected),
                    baseAccuracy = baseRun == null ? "-" : LevelAccuracy(g.Key, list, isBase: true),
                    headAccuracy = LevelAccuracy(g.Key, list, isBase: false)
                };
            }).ToArray(),
            changedPairs = rows.Count(r => r.Changed)
        };
        File.WriteAllText(Path.Combine(outDir, "summary.json"),
            JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);

        var csv = new StringBuilder();
        csv.AppendLine("group,fileA,fileB,level,changed,baseScore,headScore,baseDetected,headDetected,baseLinesA,headLinesA,baseLinesB,headLinesB,baseStatus,headStatus,baseAI,headAI,baseSpansA,headSpansA,baseSpansB,headSpansB");
        foreach (var r in rows)
        {
            csv.AppendLine(string.Join(",",
                Csv(r.Group), Csv(r.FileA), Csv(r.FileB), Csv(r.Level ?? ""),
                r.Changed,
                r.Base is null ? "" : r.Base.Score?.ToString("F6", CultureInfo.InvariantCulture) ?? "",
                r.Head.Score?.ToString("F6", CultureInfo.InvariantCulture) ?? "",
                baseRun is null ? "" : r.BaseDetected.ToString(),
                r.HeadDetected,
                Csv(r.Base is null ? "" : FormatRanges(r.Base.LinesA)),
                Csv(FormatRanges(r.Head.LinesA)),
                Csv(r.Base is null ? "" : FormatRanges(r.Base.LinesB)),
                Csv(FormatRanges(r.Head.LinesB)), r.Base?.Status, r.Head.Status, r.Base?.IsAiCandidate, r.Head.IsAiCandidate,
                Csv(JsonSerializer.Serialize(r.Base?.SpansA)), Csv(JsonSerializer.Serialize(r.Head.SpansA)),
                Csv(JsonSerializer.Serialize(r.Base?.SpansB)), Csv(JsonSerializer.Serialize(r.Head.SpansB))));
        }
        File.WriteAllText(Path.Combine(outDir, "pairs.csv"), csv.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        var md = new StringBuilder();
        md.AppendLine("# Layer 1 Real Dataset Benchmark Report");
        md.AppendLine();
        md.AppendLine($"- **Dataset:** `{data.Root}` ({data.Batches.Length} groups, {data.Batches.Sum(b => b.Files.Length)} files, {rows.Count} pairs, {rows.Count(r => r.Level is not null)} labeled)");
        if (baseRun is not null)
            md.AppendLine($"- **Base:** `{baseRun.Ref}` (`{baseRun.Commit}`, {baseRun.Architecture}) — median **{MedianMs(baseRun.Runs):F2} ms**");
        md.AppendLine($"- **Head:** `{headRun.Ref}` (`{headRun.Commit}`, {headRun.Architecture}) — median **{MedianMs(headRun.Runs):F2} ms**");
        md.AppendLine($"- **Threshold:** {threshold * 100:F0}% | **Changed pairs:** {rows.Count(r => r.Changed)}");
        md.AppendLine().AppendLine("## Overview & Timing").AppendLine()
            .AppendLine("| Target | Min / Median / Max ms | AI Candidates | Skipped | SHA-256 |")
            .AppendLine("|---|---|---:|---:|---|");
        foreach (var run in new[] { baseRun, headRun }.OfType<TargetRun>())
            md.AppendLine($"| {run.Ref} | {MinMs(run.Runs):F2} / {MedianMs(run.Runs):F2} / {MaxMs(run.Runs):F2} | {run.Results.Values.Sum(g => g.Candidates.Length)} | {run.Results.Values.Sum(g => g.Skipped.Length)} | {run.Runs.Last().Hash} |");
        if (baseRun != null) md.AppendLine($"\nSpeedup {summary.speedup:F3}x, saved {summary.savedPct:F2}%");
        md.AppendLine().AppendLine("## Per-Group").AppendLine()
            .AppendLine("| Group | Files | Pairs | Labeled | Base detected | Head detected |")
            .AppendLine("|---|---:|---:|---:|---:|---:|");
        foreach (var b in data.Batches)
        {
            var group = rows.Where(r => r.Group == b.Group).ToArray();
            var before = baseRun == null ? "-" : group.Count(r => r.BaseDetected).ToString();
            md.AppendLine($"| {b.Group} | {b.Files.Length} | {group.Length} | {group.Count(r => r.Level != null)} | {before} | {group.Count(r => r.HeadDetected)} |");
        }
        md.AppendLine().AppendLine("## Accuracy by Level").AppendLine()
            .AppendLine("| Level | Pairs | Base detected | Head detected | Base accuracy | Head accuracy |")
            .AppendLine("|---|---:|---:|---:|---:|---:|");
        foreach (var l in summary.levels)
            md.AppendLine($"| {l.level} | {l.pairs} | {l.baseDetected} | {l.headDetected} | {l.baseAccuracy} | {l.headAccuracy} |");
        md.AppendLine().AppendLine("## Matched Regions & Score Diff").AppendLine()
            .AppendLine("| Group | A | B | Level | Score | A lines | B lines |").AppendLine("|---|---|---|---|---|---|---|");
        foreach (var r in inspectRows)
        {
            var prefix = r.Base == null ? "" : FmtPct(r.Base.Score) + " → ";
            var left = r.Base == null ? "" : FormatRanges(r.Base.LinesA) + " → ";
            var right = r.Base == null ? "" : FormatRanges(r.Base.LinesB) + " → ";
            md.AppendLine($"| {r.Group} | {r.FileA} | {r.FileB} | {r.Level ?? "unlabelled"} | {prefix}{FmtPct(r.Head.Score)} | {left}{FormatRanges(r.Head.LinesA)} | {right}{FormatRanges(r.Head.LinesB)} |");
        }
        File.WriteAllText(Path.Combine(outDir, "report.md"), md.ToString(), Encoding.UTF8);
    }

    static List<ComparisonRow> BuildComparisonRows(LoadedDataset data, TargetRun? baseRun, TargetRun headRun, double threshold)
    {
        var baseIdx = baseRun?.Results.ToDictionary(kv => kv.Key, kv => IndexGroup(kv.Key, kv.Value));
        var headIdx = headRun.Results.ToDictionary(kv => kv.Key, kv => IndexGroup(kv.Key, kv.Value));
        var rows = new List<ComparisonRow>();
        foreach (var batch in data.Batches)
        {
            var bGroup = baseIdx?.GetValueOrDefault(batch.Group);
            var hGroup = headIdx[batch.Group];
            for (int i = 0; i < batch.Files.Length; i++)
            {
                for (int j = i + 1; j < batch.Files.Length; j++)
                {
                    var a = batch.Files[i].Name;
                    var b = batch.Files[j].Name;
                    var key = PairKey.Create(batch.Group, a, b);
                    var label = data.Labels.GetValueOrDefault(key);
                    var bEval = bGroup is null ? null : ExtractPair(bGroup, batch.Group, a, b);
                    var hEval = ExtractPair(hGroup, batch.Group, a, b);
                    bool bDet = bEval is not null && bEval.Score >= threshold;
                    bool hDet = hEval.Score >= threshold;
                    bool changed = bEval is not null && (
                        bEval.Score != hEval.Score || bEval.Status != hEval.Status || bEval.SkippedMask != hEval.SkippedMask ||
                        bEval.IsAiCandidate != hEval.IsAiCandidate || bEval.SharedCount != hEval.SharedCount ||
                        bEval.ContainmentA != hEval.ContainmentA || bEval.ContainmentB != hEval.ContainmentB ||
                        !bEval.SpansA.SequenceEqual(hEval.SpansA) || !bEval.SpansB.SequenceEqual(hEval.SpansB));
                    rows.Add(new ComparisonRow(batch.Group, a, b, label?.Level, bEval, hEval, bDet, hDet, changed));
                }
            }
        }
        return rows;
    }

    static GroupIndex IndexGroup(string group, GroupOutputDto g)
    {
        var pairs = new Dictionary<PairKey, PairOutcome>(g.Pairs.Length);
        foreach (var p in g.Pairs)
            pairs[PairKey.Create(group, p.NameA, p.NameB)] = p;
        var candidates = new HashSet<PairKey>(g.Candidates.Select(c => PairKey.Create(group, c.NameA, c.NameB)));
        var skipped = new HashSet<string>(g.Skipped.Select(s => s.Name), StringComparer.Ordinal);
        return new GroupIndex(pairs, candidates, skipped);
    }

    static PairEval ExtractPair(GroupIndex g, string group, string a, string b)
    {
        var key = PairKey.Create(group, a, b);
        var ai = g.Candidates.Contains(key);
        int skippedMask = (g.Skipped.Contains(a) ? 1 : 0) | (g.Skipped.Contains(b) ? 2 : 0);
        if (!g.Pairs.TryGetValue(key, out var match))
            return new PairEval(null, null, null, 0, [], [], ai, [], [],
                skippedMask != 0 ? "skipped" : "notEmitted", skippedMask);

        bool swapped = match.NameA != a;
        var spansA = swapped ? match.Result.SpansB : match.Result.SpansA;
        var spansB = swapped ? match.Result.SpansA : match.Result.SpansB;
        var contA = swapped ? match.Result.ContainmentB : match.Result.ContainmentA;
        var contB = swapped ? match.Result.ContainmentA : match.Result.ContainmentB;
        return new PairEval(
            match.Result.Jaccard, contA, contB, match.Result.SharedCount,
            ToMergedLineRanges(spansA), ToMergedLineRanges(spansB), ai, spansA, spansB, "emitted", skippedMask);
    }

    public static int[] Lines(IEnumerable<CodeSpan> spans) => ToMergedLineRanges(spans)
        .SelectMany(r => Enumerable.Range(r.From, r.To - r.From + 1)).ToArray();

    static List<LineSpan> ToMergedLineRanges(IEnumerable<CodeSpan> spans)
    {
        var raw = AnalysisPipeline.ToLineRanges(spans)
            .Select(s => new LineSpan(s.FromLine, s.ToLine))
            .Where(r => r.From > 0 && r.To >= r.From)
            .OrderBy(r => r.From).ThenBy(r => r.To)
            .ToList();
        var merged = new List<LineSpan>();
        foreach (var r in raw)
        {
            if (merged.Count > 0 && r.From <= merged[^1].To + 1)
                merged[^1] = new LineSpan(merged[^1].From, Math.Max(merged[^1].To, r.To));
            else
                merged.Add(r);
        }
        return merged;
    }

    static void PrintSourceSpans(string fileName, string[] lines, List<CodeSpan> spans, int maxLines)
    {
        var ranges = ToMergedLineRanges(spans);
        Console.WriteLine("    Spans (exclusive end): " + string.Join(", ", spans.Select(s =>
            $"{s.StartLine}:{s.StartColumn}-{s.EndLine}:{s.EndColumn}")));
        Console.WriteLine($"  * {fileName} ({ranges.Count} region(s): {FormatRanges(ranges)})");
        if (ranges.Count == 0)
        {
            Console.WriteLine("      (no matched regions)");
            return;
        }
        int printed = 0;
        for (int i = 0; i < ranges.Count; i++)
        {
            var r = ranges[i];
            Console.WriteLine($"    Region #{i + 1} [L{r.From}..L{r.To}]:");
            for (int ln = r.From; ln <= r.To && ln <= lines.Length; ln++)
            {
                if (printed >= maxLines)
                {
                    Console.WriteLine($"      ... (truncated at --max-lines {maxLines})");
                    return;
                }
                Console.WriteLine($"      {ln,4} | {lines[ln - 1]}");
                printed++;
            }
        }
    }

    static void PrintLineCoverageDiff(string label, List<LineSpan> baseRanges, List<LineSpan> headRanges)
    {
        var baseSet = ExpandLines(baseRanges);
        var headSet = ExpandLines(headRanges);
        var gained = headSet.Except(baseSet).OrderBy(x => x).ToList();
        var lost = baseSet.Except(headSet).OrderBy(x => x).ToList();
        Console.WriteLine($"Coverage Diff {label,-6}: +{gained.Count} lines gained ({CompactInts(gained)}) | -{lost.Count} lines lost ({CompactInts(lost)})");
    }

    static HashSet<int> ExpandLines(List<LineSpan> ranges)
    {
        var set = new HashSet<int>();
        foreach (var r in ranges)
            for (int ln = r.From; ln <= r.To; ln++) set.Add(ln);
        return set;
    }

    static string CompactInts(List<int> nums)
    {
        if (nums.Count == 0) return "none";
        var spans = new List<LineSpan>();
        int start = nums[0], prev = nums[0];
        for (int i = 1; i < nums.Count; i++)
        {
            if (nums[i] == prev + 1) prev = nums[i];
            else { spans.Add(new LineSpan(start, prev)); start = prev = nums[i]; }
        }
        spans.Add(new LineSpan(start, prev));
        return FormatRanges(spans);
    }

    static void PrintWarnings(string label, GroupOutputDto? group)
    {
        if (group is null) return;
        if (group.Skipped.Length > 0)
            Console.WriteLine($"{label} Skipped   : {string.Join("; ", group.Skipped.Select(s => $"{s.Name} ({s.Reason})"))}");
        if (group.Warnings is { Length: > 0 })
            Console.WriteLine($"{label} Warnings  : {string.Join("; ", group.Warnings)}");
    }

    static void PrintTimingLine(string label, TargetRun run, int aiCount) =>
        Console.WriteLine($"{label,-8} {Trunc(run.Ref, 36),-36} {run.Commit,-9} {Trunc(run.Architecture, 18),-18} {MinMs(run.Runs),9:F2} {MedianMs(run.Runs),9:F2} {MaxMs(run.Runs),9:F2} {aiCount,4} {run.Results.Values.Sum(g => g.Skipped.Length),7} {run.Runs.Select(r => r.Hash).Distinct().Single()}");

    static void PrintRow(string name, string b, string h, string d) =>
        Console.WriteLine($"{name,-20} {b,18} {h,18} {d,14}");

    static double MinMs(List<RunStatDto> runs) => Measured(runs).Min();
    static double MaxMs(List<RunStatDto> runs) => Measured(runs).Max();
    static double MedianMs(List<RunStatDto> runs)
    {
        var arr = Measured(runs).OrderBy(x => x).ToArray();
        return arr.Length % 2 == 1 ? arr[arr.Length / 2] : (arr[arr.Length / 2 - 1] + arr[arr.Length / 2]) / 2.0;
    }
    static IEnumerable<double> Measured(List<RunStatDto> runs)
    {
        return runs.Where(r => !r.Warmup).Select(r => r.Ms);
    }

    static string FormatRanges(List<LineSpan> ranges) =>
        ranges.Count == 0 ? "(none)" : string.Join(", ", ranges.Select(r => r.From == r.To ? $"L{r.From}" : $"L{r.From}-L{r.To}"));
    static string FmtPct(double? v) => v == null ? "-" : $"{v * 100:F2}%";
    static string FmtDeltaPct(double? v) => v == null ? "-" : $"{v * 100:+0.00;-0.00;0.00} pp";
    static string Trunc(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
    static string Csv(string s) => s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}

record GroupIndex(Dictionary<PairKey, PairOutcome> Pairs, HashSet<PairKey> Candidates, HashSet<string> Skipped);
record PairEval(double? Score, double? ContainmentA, double? ContainmentB, int SharedCount, List<LineSpan> LinesA, List<LineSpan> LinesB, bool IsAiCandidate,
    List<CodeSpan> SpansA, List<CodeSpan> SpansB, string Status, int SkippedMask)
{
    public string Counts => $"{SpansA.Count}/{SpansB.Count}";
}
record ComparisonRow(string Group, string FileA, string FileB, string? Level, PairEval? Base, PairEval Head, bool BaseDetected, bool HeadDetected, bool Changed);
#endif
