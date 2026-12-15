using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;
using CodeSimilarity.Api.Services;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Chạy luồng quét Lớp 1 thật (không AI) trên dataset C++ đề 1, rồi đưa kết quả qua cả 3 công cụ.</summary>
public class Layer1PipelineToolsTests
{
    private const string Language = "cpp";

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (Directory.Exists(Path.Combine(dir.FullName, "dataset", "cplusplus")))
                return dir.FullName;
        throw new DirectoryNotFoundException("dataset/ not found in checkout.");
    }

    private static (ScanSessionContext Session, List<InputFile> Files) LoadProblem1()
    {
        var root = RepoRoot();
        var folder = Path.Combine(root, "dataset", "cplusplus", "problem_1");
        var files = Directory.GetFiles(Path.Combine(folder, "submissions"), "*.cpp")
            .Concat(Directory.GetFiles(Path.Combine(folder, "variants"), "*.cpp"))
            .OrderBy(p => p, StringComparer.Ordinal)
            .Select(p => new InputFile(Path.GetFileNameWithoutExtension(p), File.ReadAllText(p)))
            .ToList();
        var session = new ScanSessionContext("scan-w4", "problem_1", SourceLanguage.Cpp, null,
            files.Select(f => new SessionSubmission(f.Name, f.Code)).ToList());
        var template = TemplateCodeTool.Read(session, root);
        Assert.NotNull(template);
        return (session with { TemplateCode = template }, files);
    }

    [Fact]
    public async Task Tools_WorkOnLayer1PipelineOutput()
    {
        var (session, files) = LoadProblem1();
        var output = await AnalysisPipeline.RunAsync(files, session.TemplateCode, Language);
        var code = files.ToDictionary(f => f.Name, f => AnalysisPipeline.CleanForDisplay(f.Code, session.TemplateCode, Language));

        // Bản chép mức 2 phải được Lớp 1 ghép với bài gốc và có đoạn nghi trùng
        var pair = Assert.Single(output.Pairs, p =>
            new[] { p.NameA, p.NameB }.Order().SequenceEqual(new[] { "chatgpt_L2", "chatgpt_sub" }));
        Assert.NotEmpty(pair.Result.SpansA);

        // xem_doan_giong: mọi tọa độ của mọi cặp đều cắt được trên code đã bỏ template/comment
        foreach (var p in output.Pairs)
        {
            var s = SimilarSnippetTool.Read(new(p.NameA, code[p.NameA]), p.Result.SpansA, new(p.NameB, code[p.NameB]), p.Result.SpansB);
            Assert.Equal(p.Result.SpansA.Count, s.A.Count);
            Assert.All(s.A.Concat(s.B), x => Assert.False(string.IsNullOrWhiteSpace(x.Text)));
        }

        var snippets = SimilarSnippetTool.Read(new(pair.NameA, code[pair.NameA]), pair.Result.SpansA,
            new(pair.NameB, code[pair.NameB]), pair.Result.SpansB);
        var longest = snippets.A.MaxBy(x => x.Text.Length)!;

        // dem_tan_suat_ca_lop: đoạn trùng dài nhất phải tìm thấy lại trong bài của chính nó, đếm theo bài
        var result = new ClassFrequencyTool().Count(session, longest.Text, FrequencyMatchMode.NormalizedIdentifier);
        Assert.Equal(FrequencyQueryStatus.Matched, result.Status);
        Assert.Contains(pair.NameA, result.MatchedSubmissionIds);
        Assert.Contains(pair.NameB, result.MatchedSubmissionIds);
        Assert.Equal(files.Count, result.TotalSubmissionCount);
    }

    [Fact]
    public void TemplateTool_ReturnsTemplateThatLayer1Masks()
    {
        var (session, files) = LoadProblem1();
        var sub = files.Single(f => f.Name == "chatgpt_sub");
        var display = AnalysisPipeline.CleanForDisplay(sub.Code, session.TemplateCode, Language);

        // Có template thì Lớp 1 che bớt nội dung, nhưng giữ nguyên số dòng
        Assert.NotEqual(sub.Code.Count(c => !char.IsWhiteSpace(c)), display.Count(c => !char.IsWhiteSpace(c)));
        Assert.Equal(sub.Code.Split('\n').Length, display.Split('\n').Length);
    }
}
