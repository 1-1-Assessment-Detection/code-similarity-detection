using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
#if CORE_WORKER
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;
#else
using CodeSimilarity.Api.Services;
#endif

#if FULL_CLI
if (!(args.Length is 2 or 3 &&
      args[0].EndsWith(".json", StringComparison.OrdinalIgnoreCase) &&
      args[1].EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
    return await BenchmarkCli.RunAsync(args);
#endif

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: Layer1Benchmark <input.json> <output.json> [measuredRuns]");
    return 1;
}
var batches = JsonSerializer.Deserialize<Batch[]>(File.ReadAllBytes(args[0]))!;
int measuredRuns = args.Length >= 3 && int.TryParse(args[2], out var parsedRuns) && parsedRuns > 0 ? parsedRuns : 5;
File.WriteAllBytes(args[1], await Worker.ExecuteAsync(batches, measuredRuns));
return 0;

record Batch(string Group, string Language, string? Template, InputFile[] Files);
#if CORE_WORKER
record InputFile(string Name, string Code);
record CodeSpan(int StartLine, int StartColumn, int EndLine, int EndColumn);
#endif

static class Worker
{
#if CORE_WORKER
    static CodeSpan Span(SourceRange r) =>
        new(r.FromLine, Math.Max(0, r.FromColumn - 1), r.ToLine, Math.Max(0, r.ToColumn - 1));

    static object Map(IReadOnlyList<PairMatch> matches)
    {
        var pairs = matches.Select(p => new
        {
            NameA = p.SubmissionIdA, NameB = p.SubmissionIdB,
            Result = new
            {
                Jaccard = p.SimilarityScore / 100.0,
                ContainmentA = p.SimilarityScore / 100.0, ContainmentB = p.SimilarityScore / 100.0,
                SharedCount = p.MatchedRegions.Count,
                SpansA = p.MatchedRegions.Select(r => Span(r.SubmissionA)),
                SpansB = p.MatchedRegions.Select(r => Span(r.SubmissionB))
            }
        }).ToArray();
        return new
        {
            Pairs = pairs, Skipped = Array.Empty<object>(), Warnings = Array.Empty<string>(),
            Candidates = pairs.Where(p => p.Result.Jaccard is >= .50 and < .85)
                .OrderByDescending(p => p.Result.Jaccard)
                .ThenBy(p => p.NameA, StringComparer.Ordinal)
                .ThenBy(p => p.NameB, StringComparer.Ordinal)
                .Take(30)
                .Select(p => new { p.NameA, p.NameB })
        };
    }
#endif

    public static async Task<byte[]> ExecuteAsync(Batch[] batches, int measuredRuns)
    {
#if CORE_WORKER
        var inputs = batches.Select(b => new
        {
            b.Group, b.Template,
            Language = b.Language == "cpp" ? SourceLanguage.Cpp : SourceLanguage.Python,
            Files = b.Files.Select(f => new Submission(f.Name, f.Code)).ToArray()
        }).ToArray();
        var parameters = new { aiEnabled = false };
        await Task.CompletedTask;
#else
        var options = new PairSelectionOptions { MinSimilarity = 50, MaxSimilarity = 85, MaxPairs = 30 };
        var parameters = new { AnalysisPipeline.K, AnalysisPipeline.W, selection = options, aiEnabled = false };
#endif
        var runs = new List<object>();
        string? reference = null;
        for (int run = 0; run <= measuredRuns; run++)
        {
            // Chỉ đo thuật toán, không tính chuyển đổi dữ liệu, băm và I/O.
#if CORE_WORKER
            var outputs = new Dictionary<string, IReadOnlyList<PairMatch>>();
            var timer = Stopwatch.StartNew();
            foreach (var batch in inputs)
                outputs.Add(batch.Group, new WinnowingDetector().Detect(batch.Language, batch.Template ?? "", batch.Files));
            timer.Stop();
            var results = outputs.ToDictionary(x => x.Key, x => Map(x.Value));
#else
            var outputs = new Dictionary<string, PipelineOutput>();
            var timer = Stopwatch.StartNew();
            foreach (var batch in batches)
                outputs.Add(batch.Group, await AnalysisPipeline.RunAsync(
                    batch.Files, batch.Template, batch.Language, ai: null, selection: options));
            timer.Stop();
            var results = outputs.ToDictionary(x => x.Key, x => new
            {
                x.Value.Pairs, x.Value.Skipped,
                Candidates = x.Value.AiCandidates.Select(c => new { c.NameA, c.NameB }),
                x.Value.Warnings
            });
#endif
            var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(results)));
            reference ??= hash;
            if (hash != reference)
                throw new InvalidDataException($"Output changed on run {run}");
            runs.Add(new { run, warmup = run == 0, ms = timer.Elapsed.TotalMilliseconds, hash, parameters });
            if (run == measuredRuns)
                return JsonSerializer.SerializeToUtf8Bytes(new { runs, results });
        }
        throw new ArgumentOutOfRangeException(nameof(measuredRuns));
    }
}
