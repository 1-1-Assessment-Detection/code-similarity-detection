using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using CodeSimilarity.Api.Services;

var batches = JsonSerializer.Deserialize<Batch[]>(File.ReadAllBytes(args[0]))!;
var options = new PairSelectionOptions { MinSimilarity = 50, MaxSimilarity = 85, MaxPairs = 30 };
var parameters = new { AnalysisPipeline.K, AnalysisPipeline.W, selection = options, aiEnabled = false };
var runs = new List<object>();
string? reference = null;

// Chỉ đo Pipeline. Đọc dữ liệu, kiểm tra tính ổn định và ghi báo cáo nằm ngoài đồng hồ.
for (int run = 0; run <= 5; run++)
{
    var outputs = new Dictionary<string, PipelineOutput>();
    var timer = Stopwatch.StartNew();
    foreach (var batch in batches)
        outputs.Add(batch.Group, await AnalysisPipeline.RunAsync(
            batch.Files, batch.Template, batch.Language, ai: null, selection: options));
    timer.Stop();

    // Không xuất mã nguồn trong PairCheckRequest.
    var results = outputs.ToDictionary(x => x.Key, x => new
    {
        x.Value.Pairs,
        x.Value.Skipped,
        Candidates = x.Value.AiCandidates.Select(c => new { c.NameA, c.NameB })
    });
    var bytes = JsonSerializer.SerializeToUtf8Bytes(results);
    var hash = Convert.ToHexString(SHA256.HashData(bytes));
    reference ??= hash;
    if (hash != reference)
        throw new InvalidDataException($"Pipeline output changed on run {run}");
    runs.Add(new { run, warmup = run == 0, ms = timer.Elapsed.TotalMilliseconds, hash, parameters });
    if (run == 5)
        File.WriteAllBytes(args[1], JsonSerializer.SerializeToUtf8Bytes(new { runs, results }));
}

record Batch(string Group, string Language, string? Template, InputFile[] Files);
