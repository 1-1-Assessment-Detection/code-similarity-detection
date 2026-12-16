using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;
using CodeSimilarity.Api.Services;
using Xunit.Abstractions;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Chỉ chạy khi đặt RUN_AI_TESTS=1, vì gọi DeepSeek thật (tốn phí). Khóa lấy từ biến AI_API_KEY hoặc file .env.local.</summary>
public sealed class AiTheoryAttribute : TheoryAttribute
{
    public AiTheoryAttribute()
    {
        if (Environment.GetEnvironmentVariable("RUN_AI_TESTS") != "1")
            Skip = "Đặt RUN_AI_TESTS=1 để chạy test gọi DeepSeek thật.";
    }
}

[Trait("Category", "AI")]
public class Layer1AiPipelineToolsTests(ITestOutputHelper output)
{
    [AiTheory]
    [InlineData("cplusplus/test_template_code/happy_number", "cpp", "*.cpp")]
    [InlineData("python/test_template_code/Move_Zeros", "python", "*.py")]
    public async Task Tools_WorkWhenAiFindsTemplate(string dir, string language, string pattern)
    {
        var root = RepoRoot();
        var folder = Path.Combine(root, "dataset", dir);
        var templatePath = Directory.GetFiles(folder, "template.*").Single();
        var template = File.ReadAllText(templatePath);
        var files = Directory.GetFiles(folder, pattern).Where(p => p != templatePath).Order(StringComparer.Ordinal)
            .Select(p => new InputFile(Path.GetFileNameWithoutExtension(p), File.ReadAllText(p))).ToList();
        var session = new ScanSessionContext("scan-ai", Path.GetFileName(dir),
            language == "python" ? SourceLanguage.Python : SourceLanguage.Cpp, template,
            files.Select(f => new SessionSubmission(f.Name, f.Code)).ToList());

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        var options = new DeepSeekOptions { ApiKey = Setting(root, "AI_API_KEY") ?? throw new InvalidOperationException("Thiếu AI_API_KEY.") };
        if (Setting(root, "AI_MODEL") is { } model) options.Model = model;
        var ai = new AiTemplateDetector(new DeepSeekClient(http, options));

        var result = await AnalysisPipeline.RunAsync(files, template, language, ai);
        output.WriteLine($"model={options.Model} files={files.Count} pairs={result.Pairs.Count} ai_files={result.AiTemplateRegions.Count}");
        foreach (var w in result.Warnings) output.WriteLine(w);

        // xem_code_mau_giang_vien: phiên quét có template thì trả đúng template đó
        Assert.Equal(template, TemplateCodeTool.Read(session, root));

        // AI phải tìm được template cho ít nhất một bài mà thuật toán bỏ sót
        Assert.NotEmpty(result.AiTemplateRegions);

        // Hiển thị như AnalysisController.Compare: dùng vùng template AI đã tìm nếu có
        var code = files.ToDictionary(f => f.Name, f => AnalysisPipeline.CleanForDisplay(f.Code, template, language,
            result.AiTemplateRegions.GetValueOrDefault(f.Name)));

        // xem_doan_giong + dem_tan_suat_ca_lop trên mọi cặp
        var tool = new ClassFrequencyTool();
        var index = tool.Prepare(session, FrequencyMatchMode.NormalizedIdentifier);
        foreach (var p in result.Pairs)
        {
            var s = SimilarSnippetTool.Read(new(p.NameA, code[p.NameA]), p.Result.SpansA, new(p.NameB, code[p.NameB]), p.Result.SpansB);
            Assert.All(s.A.Concat(s.B), x => Assert.False(string.IsNullOrWhiteSpace(x.Text)));
            if (s.A.Count == 0) continue;

            var count = index.Count(s.A.MaxBy(x => x.Text.Length)!.Text);
            Assert.Contains(p.NameA, count.MatchedSubmissionIds);
        }
    }

    internal static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (Directory.Exists(Path.Combine(dir.FullName, "dataset", "cplusplus")))
                return dir.FullName;
        throw new DirectoryNotFoundException("dataset/ not found in checkout.");
    }

    // Biến môi trường của terminal ưu tiên hơn .env.local
    internal static string? Setting(string root, string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (!string.IsNullOrWhiteSpace(value)) return value;
        var env = Path.Combine(root, ".env.local");
        if (!File.Exists(env)) return null;
        var line = File.ReadLines(env).FirstOrDefault(l => l.StartsWith(name + "=", StringComparison.Ordinal));
        value = line?[(name.Length + 1)..].Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
