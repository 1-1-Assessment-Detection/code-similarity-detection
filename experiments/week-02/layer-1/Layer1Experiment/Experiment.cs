using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

namespace Layer1Experiment;

internal static class Experiment
{
    private const double EvaluationThreshold = 60;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public static void Run(ISimilarityDetector detector, string datasets, string output)
    {
        Directory.CreateDirectory(output);
        var pythonDir = Path.Combine(datasets, "week-01");
        var truth = LoadTruth(Path.Combine(pythonDir, "ground-truth.csv"));
        var labelsByPath = truth.SelectMany(item => new[] { (item.CopyPath, item.CopyId), (item.OriginalPath, item.OriginalId) })
            .Distinct().ToDictionary(item => item.Item1, item => item.Item2, StringComparer.Ordinal);
        var python = Directory.GetFiles(Path.Combine(pythonDir, "original"), "*.py")
            .Concat(Directory.GetFiles(Path.Combine(pythonDir, "copied"), "*.py"))
            .Select(path => new Submission(
                labelsByPath.GetValueOrDefault(Path.GetRelativePath(pythonDir, path).Replace('\\', '/'), Path.GetFileNameWithoutExtension(path)),
                File.ReadAllText(path)))
            .ToArray();
        var cpp = Directory.GetFiles(Path.Combine(pythonDir, "cpp"), "*.cpp")
            .Select(path => new Submission(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path)))
            .ToArray();

        var watch = Stopwatch.StartNew();
        var pythonPairs = detector.Detect(SourceLanguage.Python, string.Empty, python);
        var pythonMilliseconds = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        var cppPairs = detector.Detect(SourceLanguage.Cpp, string.Empty, cpp);
        var cppMilliseconds = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        var templateCases = RunTemplateCases(detector, Path.Combine(datasets, "code_templates"));
        var templateMilliseconds = watch.Elapsed.TotalMilliseconds;
        var labeledPairs = truth.ToDictionary(item => (item.CopyId, item.OriginalId));
        var assessment = pythonPairs.Select(pair =>
        {
            var known = labeledPairs.GetValueOrDefault((pair.SubmissionIdA, pair.SubmissionIdB));
            var flagged = pair.SimilarityScore >= EvaluationThreshold;
            var disposition = Outcome(known is not null, flagged);
            return new Evaluation(pair.SubmissionIdA, pair.SubmissionIdB, known?.Level, pair.SimilarityScore, disposition);
        }).ToArray();

        var sample = detector.Detect(SourceLanguage.Python, Checks.PythonTemplate,
            [new("submission_001", Checks.PythonA), new("submission_002", Checks.PythonB)]);
        WriteJson(Path.Combine(output, "sample-output.json"), sample);
        WriteJson(Path.Combine(output, "benchmark-results.json"), new
        {
            EvaluationThreshold,
            Week01Python = new { Submissions = python.Length, Pairs = pythonPairs, Assessment = assessment },
            Week01Cpp = new { Submissions = cpp.Length, Pairs = cppPairs },
            CodeTemplates = templateCases
        });

        Console.WriteLine(FormattableString.Invariant($"Week 01 Python: {python.Length} submissions, {pythonPairs.Count} pairs ({pythonMilliseconds:F1} ms)"));
        Console.WriteLine(FormattableString.Invariant($"Week 01 C++:    {cpp.Length} submissions, {cppPairs.Count} pairs ({cppMilliseconds:F1} ms; no ground truth)"));
        var passed = templateCases.Count(item => item.Passed);
        Console.WriteLine(FormattableString.Invariant($"Issue #21:      {passed}/{templateCases.Length} template checks passed ({templateMilliseconds:F1} ms)"));
        Console.WriteLine(FormattableString.Invariant($"Kết quả nhận diện tương đồng Python ở ngưỡng {EvaluationThreshold:F0}% (thực nghiệm)"));
        foreach (var group in assessment.GroupBy(item => item.Disposition).OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }

        foreach (var item in assessment.Where(item => item.Level.HasValue))
        {
            Console.WriteLine(FormattableString.Invariant($"  Level {item.Level}  {item.SubmissionIdA} / {item.SubmissionIdB}: {item.SimilarityScore:F2}%  {item.Disposition}"));
        }

        Console.WriteLine("Wrote sample-output.json and benchmark-results.json.");
        if (passed != templateCases.Length)
        {
            var failed = templateCases.Where(item => !item.Passed).Select(item => $"{item.Exercise} ({item.Language})");
            throw new InvalidOperationException($"Template integration failed for {string.Join(", ", failed)}.");
        }
    }

    private static string Outcome(bool expected, bool predicted) => (expected, predicted) switch
    {
        (true, true) => "Phát hiện đúng",
        (false, true) => "Báo nhầm",
        (true, false) => "Bỏ sót",
        (false, false) => "Loại đúng"
    };

    private static TemplateCase[] RunTemplateCases(ISimilarityDetector detector, string templatesDir)
    {
        return Directory.GetFiles(Path.Combine(templatesDir, "templates"))
            .Where(path => Path.GetExtension(path) is ".py" or ".cpp")
            .Order(StringComparer.Ordinal)
            .Select(path =>
            {
                var fileName = Path.GetFileName(path);
                var language = Path.GetExtension(fileName) == ".py" ? SourceLanguage.Python : SourceLanguage.Cpp;
                var template = File.ReadAllText(path);
                var source = File.ReadAllText(Path.Combine(templatesDir, "source_code", fileName));
                var comment = language == SourceLanguage.Python ? "# Formatting variant\n" : "// Formatting variant\n";
                var filtered = TemplateFilter.Filter(source, template, language);
                var pairs = detector.Detect(language, template,
                    [new("original", source), new("reformatted", comment + source), new("template-only", template)]);
                var originalPair = pairs.Single(pair => pair.SubmissionIdB == "reformatted");
                var passed = filtered.IgnoredRegions.Count > 0 && filtered.FilteredLineCount == filtered.OriginalLineCount &&
                    originalPair.SimilarityScore == 100 && originalPair.MatchedRegions.Count > 0 &&
                    originalPair.MatchedRegions.All(region => region.SubmissionB.FromLine == region.SubmissionA.FromLine + 1 &&
                        region.SubmissionB.ToLine == region.SubmissionA.ToLine + 1 &&
                        region.SubmissionA.FromColumn == region.SubmissionB.FromColumn &&
                        region.SubmissionA.ToColumn == region.SubmissionB.ToColumn &&
                        filtered.IgnoredRegions.All(ignored => !Overlaps(region.SubmissionA, ignored))) &&
                    pairs.Where(pair => pair.SubmissionIdB == "template-only")
                        .All(pair => pair.SimilarityScore == 0 && pair.MatchedRegions.Count == 0);
                return new TemplateCase(Path.GetFileNameWithoutExtension(fileName), language.ToString(), filtered.IgnoredRegions.Count, pairs, passed);
            })
            .ToArray();
    }

    private static bool Overlaps(SourceRange match, IgnoredRegion ignored) =>
        (match.FromLine, match.FromColumn).CompareTo((ignored.EndLine, ignored.EndColumn)) < 0 &&
        (ignored.StartLine, ignored.StartColumn).CompareTo((match.ToLine, match.ToColumn)) < 0;

    private static GroundTruth[] LoadTruth(string path) => File.ReadLines(path).Skip(1).Select(row =>
    {
        // Only the trailing description can be quoted or contain commas in this dataset.
        var fields = row.Split(',', 6);
        return new GroundTruth(fields[0], fields[1], fields[2], fields[3], int.Parse(fields[4], CultureInfo.InvariantCulture));
    }).ToArray();

    private static void WriteJson<T>(string path, T value) => File.WriteAllText(path, JsonSerializer.Serialize(value, JsonOptions) + "\n");

    private sealed record GroundTruth(string CopyId, string OriginalId, string CopyPath, string OriginalPath, int Level);
    private sealed record Evaluation(string SubmissionIdA, string SubmissionIdB, int? Level, double SimilarityScore, string Disposition);
    private sealed record TemplateCase(string Exercise, string Language, int MaskedRegions, IReadOnlyList<PairMatch> Pairs, bool Passed);
}
