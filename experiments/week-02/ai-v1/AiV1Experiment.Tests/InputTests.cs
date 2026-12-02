using AiV1Experiment;
using Xunit;

namespace AiV1Experiment.Tests;

/// <summary>Tạo repo tạm và dữ liệu bài nộp cho test, tự dọn khi kết thúc.</summary>
public sealed class TempRepo : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "ai-v1-tests-" + Guid.NewGuid());
    public string Out => Path.Combine(Root, "results");
    /// <summary>Khởi tạo repo giả với hai bài Python để test không phụ thuộc dữ liệu thật.</summary>
    public TempRepo()
    {
        Directory.CreateDirectory(Path.Combine(Root, ".git"));
        File.WriteAllText(Path.Combine(Root, "a.py"), "x = 1\nprint(x)\n");
        File.WriteAllText(Path.Combine(Root, "b.py"), "print(1)\n");
    }
    /// <summary>Tạo CSV theo số cặp yêu cầu và nạp qua bộ đọc thật để chuẩn bị dữ liệu test.</summary>
    public List<Pair> Pairs(int count = 3)
    {
        var csv = Path.Combine(Root, "pairs.csv");
        File.WriteAllText(csv, "pair_id,path_a,path_b,expected_risk,level,reason\n" +
            string.Concat(Enumerable.Range(0, count).Select(i => $"P{i},a.py,b.py,high,4,DEV_ONLY\n")));
        return PairListReader.Read(csv, Root);
    }
    /// <summary>Xóa toàn bộ repo tạm khi test dùng xong.</summary>
    public void Dispose() => Directory.Delete(Root, true);
}

/// <summary>Kiểm tra đường dẫn, CSV, prompt, cấu hình và CLI chạy khô bằng dữ liệu cục bộ.</summary>
public class InputTests
{
    /// <summary>Kiểm tra loại file, biên kích thước và phạm vi repo của đường dẫn bài nộp.</summary>
    // Kịch bản: Kiểm tra loại file, biên kích thước và phạm vi repo của đường dẫn bài nộp.
    [Fact]
    public void SourceRestrictionsAndSizeBoundary()
    {
        using var repo = new TempRepo();
        foreach (var name in new[] { ".env.py", ".env-secret/a.py", ".git/a.py", "code.txt", "code.exe" })
        {
            var path = Path.Combine(repo.Root, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "x");
            Assert.Throws<ArgumentException>(() => RepoPaths.ResolveSource(repo.Root, name));
        }
        foreach (var suffix in new[] { ".py", ".cpp", ".c", ".h", ".java" })
        {
            var name = "code" + suffix;
            var path = Path.Combine(repo.Root, name);
            File.WriteAllBytes(path, new byte[204800]);
            Assert.Equal(path, RepoPaths.ResolveSource(repo.Root, name));
            File.WriteAllBytes(path, new byte[204801]);
            Assert.Throws<ArgumentException>(() => RepoPaths.ResolveSource(repo.Root, name));
        }
        Assert.Equal(repo.Root, RepoPaths.FindRoot(Path.Combine(repo.Root, "nested/runner")));
        foreach (var bad in new[] { "missing.py", "../outside.py", "a\\b.py", Path.Combine(repo.Root, "a.py") })
            Assert.Throws<ArgumentException>(() => RepoPaths.ResolveSource(repo.Root, bad));
    }

    /// <summary>Kiểm tra CSV có cột tùy chọn, ký tự đặc biệt và dữ liệu sai.</summary>
    // Kịch bản: Kiểm tra CSV có cột tùy chọn, ký tự đặc biệt và dữ liệu sai.
    [Fact]
    public void CsvOptionalColumnsQuotesAndErrors()
    {
        using var repo = new TempRepo();
        var csv = Path.Combine(repo.Root, "pairs.csv");
        File.WriteAllText(csv, "\uFEFFpair_id,path_a,path_b\nP,a.py,b.py\n");
        Assert.Equal("", PairListReader.Read(csv, repo.Root)[0].ExpectedRisk);
        File.WriteAllText(csv, "pair_id,path_a,path_b,reason\r\nP,a.py,b.py,\"a, \"\"quote\"\"\nnext\"\r\n");
        Assert.Equal("a, \"quote\"\nnext", PairListReader.Read(csv, repo.Root)[0].Reason);
        foreach (var content in new[] { "pair_id,path_a\nP,a.py\n", "pair_id,path_a,path_b\n../P,a.py,b.py\n", "pair_id,path_a,path_b\nP,a.py,b.py\nP,a.py,b.py\n", "pair_id,path_a,path_b\n", "pair_id,path_a,path_b\nP,\"a.py,b.py\n" })
        {
            File.WriteAllText(csv, content);
            Assert.Throws<ArgumentException>(() => PairListReader.Read(csv, repo.Root));
        }
    }

    /// <summary>Kiểm tra cách đếm dòng và việc loại tên file, nhãn đối chiếu khỏi prompt.</summary>
    // Kịch bản: Kiểm tra cách đếm dòng và việc loại tên file, nhãn đối chiếu khỏi prompt.
    [Fact]
    public void NumberingAndNoLabels()
    {
        Assert.Equal(new[] { "a\fb\u2028c", "d", "e" }, PromptBuilder.SourceLines("a\fb\u2028c\r\nd\re\n"));
        Assert.Empty(PromptBuilder.SourceLines(""));
        Assert.Equal(new[] { "x", "" }, PromptBuilder.SourceLines("x\n\n"));
        var prompt = PromptBuilder.Build("x = 1\nprint(x)\n", "print(1)\n");
        Assert.Equal("BÀI A có 2 dòng (to_line <= 2).\n=== BÀI A ===\n   1: x = 1\n   2: print(x)\n\n=== BÀI B ===\n   1: print(1)", prompt);
        foreach (var label in new[] { "expected_risk", "level", "reason", "DEV_ONLY", "high", "a.py", "b.py" }) Assert.DoesNotContain(label, prompt);
    }

    /// <summary>Kiểm tra giao thức, host cục bộ và việc tắt redirect.</summary>
    // Kịch bản: Kiểm tra giao thức, host cục bộ và việc tắt redirect.
    [Theory]
    [InlineData("https://example.invalid/v1", true)]
    [InlineData("http://localhost:11434/v1", true)]
    [InlineData("http://127.0.0.1:11434/v1", true)]
    [InlineData("http://example.invalid", false)]
    [InlineData("ftp://localhost/v1", false)]
    [InlineData("file:///a", false)]
    [InlineData("example.invalid", false)]
    [InlineData("https:///v1", false)]
    [InlineData("http://localhost.example.invalid", false)]
    public void EndpointSecurity(string endpoint, bool valid)
    {
        if (valid) EnvConfig.ValidateEndpoint(endpoint);
        else Assert.Throws<ArgumentException>(() => EnvConfig.ValidateEndpoint(endpoint));
        using var handler = DeepSeekChatClient.CreateHandler();
        Assert.False(handler.AllowAutoRedirect);
    }

    /// <summary>Kiểm tra ưu tiên biến môi trường và xác thực cấu hình bằng chuỗi giả.</summary>
    // Kịch bản: Kiểm tra ưu tiên biến môi trường và xác thực cấu hình bằng chuỗi giả.
    [Fact]
    public void ConfigUsesEnvironmentWithoutCreatingEnvFile()
    {
        const string file = "#comment\nAI_ENDPOINT=https://example.invalid\nAI_MODEL=\"file-model\"\nAI_API_KEY='fake'\n";
        var env = new Dictionary<string, string>();
        Assert.Equal("file-model", EnvConfig.Parse(file, env).Model);
        env["AI_MODEL"] = "environment-model";
        env["AI_API_KEY"] = "  test-key \n";
        var config = EnvConfig.Parse(file, env);
        Assert.Equal("environment-model", config.Model);
        Assert.Equal("test-key", config.ApiKey);
        Assert.Equal("disabled", config.Thinking);
        Assert.Equal(120, config.TimeoutSeconds);
        Assert.Equal(4096, config.MaxTokens);
        foreach (var (key, value) in new[] { ("AI_THINKING", "wrong"), ("AI_TIMEOUT_SECONDS", "0"), ("AI_MAX_TOKENS", "1.0"), ("AI_API_KEY", "") })
        {
            var bad = new Dictionary<string, string>(env) { [key] = value };
            Assert.Throws<ArgumentException>(() => EnvConfig.Parse(file, bad));
        }
        Assert.Contains("Thiếu AI_ENDPOINT", Assert.Throws<ArgumentException>(() => EnvConfig.Parse("", new Dictionary<string, string>())).Message);
    }

    /// <summary>Kiểm tra tùy chọn CLI, giá trị mặc định và cú pháp sai.</summary>
    // Kịch bản: Kiểm tra tùy chọn CLI, giá trị mặc định và cú pháp sai.
    [Fact]
    public void ArgumentParserSupportsAllOptions()
    {
        var defaults = ArgumentParser.Parse([]);
        Assert.False(defaults.Run);
        var options = ArgumentParser.Parse(["--run", "--force", "--only", "P0", "--show-prompt", "P0", "--pairs", "pairs.csv", "--out", "out"]);
        Assert.True(options.Run && options.Force);
        Assert.Equal("P0", options.Only);
        Assert.Equal("P0", options.ShowPrompt);
        Assert.Equal("pairs.csv", options.Pairs);
        Assert.Equal("out", options.Out);
        Assert.Throws<ArgumentException>(() => ArgumentParser.Parse(["--pairs"]));
        Assert.Throws<ArgumentException>(() => ArgumentParser.Parse(["--unknown"]));
    }

    /// <summary>Kiểm tra chạy khô có lọc cặp, in prompt mà không cần cấu hình AI hay tạo kết quả.</summary>
    // Kịch bản: Kiểm tra chạy khô có lọc cặp, in prompt mà không cần cấu hình AI hay tạo kết quả.
    [Fact]
    public async Task DryCliShowsPromptFiltersAndNeverRequiresConfig()
    {
        using var repo = new TempRepo();
        repo.Pairs(2);
        var here = Path.Combine(repo.Root, "experiments/week-02/ai-v1");
        Directory.CreateDirectory(Path.Combine(here, "prompt"));
        File.Copy(Path.Combine(RepoPaths.FindRoot(), "experiments/week-02/ai-v1/prompt/system-prompt-v1.txt"), Path.Combine(here, "prompt", "system-prompt-v1.txt"));
        using var output = new StringWriter();
        var options = new Options(Pairs: Path.Combine(repo.Root, "pairs.csv"), Only: "P0", ShowPrompt: "P0");
        Assert.Equal(0, await ExperimentRunner.ExecuteAsync(options, repo.Root, output));
        Assert.Contains("=== SYSTEM PROMPT ===", output.ToString());
        Assert.Contains("=== USER PROMPT ===", output.ToString());
        Assert.DoesNotContain("Chế độ khô", output.ToString());
        Assert.False(Directory.Exists(repo.Out));
        // BUG-01: --show-prompt kèm --run phải dừng sau khi in prompt, không nạp cấu hình hay gọi API.
        Assert.Equal(0, await ExperimentRunner.ExecuteAsync(options with { Run = true }, repo.Root, new StringWriter()));
        Assert.False(Directory.Exists(repo.Out));
        Assert.False(Directory.Exists(Path.Combine(here, "results")));
        await Assert.ThrowsAsync<ArgumentException>(() => ExperimentRunner.ExecuteAsync(options with { Only = "missing" }, repo.Root, output));
        await Assert.ThrowsAsync<ArgumentException>(() => ExperimentRunner.ExecuteAsync(options with { ShowPrompt = "missing" }, repo.Root, output));
    }
}
