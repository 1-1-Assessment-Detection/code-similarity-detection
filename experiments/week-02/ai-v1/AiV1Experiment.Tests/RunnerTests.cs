using System.Text.Json.Nodes;
using AiV1Experiment;
using Xunit;

namespace AiV1Experiment.Tests;

/// <summary>Kiểm tra vòng chạy, resume, lưu kết quả và summary bằng client AI giả.</summary>
public class RunnerTests
{
    public static readonly EnvConfig Config = new("https://example.invalid/chat/completions", "TEST_SECRET_123", "fake/model");
    static string SystemPrompt => File.ReadAllText(Path.Combine(RepoPaths.FindRoot(), "experiments/week-02/ai-v1/prompt/system-prompt-v1.txt"));
    static ChatResult Reply(string text = ValidatorTests.Valid) => new(text, new JsonObject { ["prompt_tokens"] = 12, ["completion_tokens"] = 5, ["reasoning_tokens"] = 0 }, 200, "stop");
    static Task<int> Run(TempRepo repo, List<Pair> pairs, IChatClient client, bool force = false, EnvConfig? config = null) =>
        new ExperimentRunner(client).RunAsync(pairs, config ?? Config, repo.Out, SystemPrompt, force);
    static JsonNode Record(TempRepo repo, int index = 0) => JsonNode.Parse(File.ReadAllText(Path.Combine(repo.Out, $"P{index}.json")))!;

    /// <summary>Tạo kết quả hoặc lỗi theo số lần gọi để kiểm tra điều phối mà không dùng API thật.</summary>
    public sealed class FakeClient(Func<int, ChatResult> reply) : IChatClient
    {
        public int Calls { get; private set; }
        /// <summary>Tăng số lần gọi và trả kết quả từ hàm giả để kiểm tra thứ tự xử lý cặp bài.</summary>
        public Task<ChatResult> SendAsync(EnvConfig config, string systemPrompt, string userPrompt) => Task.FromResult(reply(++Calls));
    }

    /// <summary>Kiểm tra lượt lỗi một phần, resume, force và các cột summary.</summary>
    // Kịch bản: Kiểm tra lượt lỗi một phần, resume, force và các cột summary.
    [Fact]
    public async Task RunResumeForceAndSummary()
    {
        using var repo = new TempRepo();
        var pairs = repo.Pairs();
        var fake = new FakeClient(i => i switch { 1 => Reply(), 2 => Reply("{\"risk_level\":\"oops\"}"), _ => throw new HttpRequestException(Config.ApiKey) });
        Assert.Equal(3, await Run(repo, pairs, fake));
        Assert.Equal(new[] { "ok", "invalid", "error" }, Enumerable.Range(0, 3).Select(i => Record(repo, i)["status"]!.GetValue<string>()));
        Assert.Equal(ValidatorTests.Valid, Record(repo)["raw_response"]!.GetValue<string>());
        var success = new FakeClient(_ => Reply());
        Assert.Equal(0, await Run(repo, pairs, success));
        Assert.Equal(1, success.Calls);
        var csv = PairListReader.ParseCsv(File.ReadAllText(Path.Combine(repo.Out, "summary.csv")));
        Assert.Equal(ResultStore.SummaryFields, csv[0]);
        Assert.Equal("2", csv[1][4]);
        Assert.Equal("true", csv[1][7]);
        Assert.Equal("stop", csv[1][12]);
        Assert.Equal(0, await Run(repo, pairs, success, true));
        Assert.Equal(4, success.Calls);
        await Assert.ThrowsAsync<ArgumentException>(() => Run(repo, pairs, success, config: Config with { Model = "other" }));
    }

    /// <summary>Kiểm tra lỗi từng cặp không ngăn cặp khác hoàn tất và không làm lộ khóa.</summary>
    // Kịch bản: Kiểm tra lỗi từng cặp không ngăn cặp khác hoàn tất và không làm lộ khóa.
    [Theory]
    [InlineData("network_error")]
    [InlineData("invalid_api_response")]
    [InlineData("unexpected_error")]
    public async Task PairErrorsNeverLoseOtherPairs(string code)
    {
        using var repo = new TempRepo();
        var fake = new FakeClient(i => i != 1 ? Reply() : throw (code switch {
            "network_error" => (Exception)new EndOfStreamException(Config.ApiKey),
            "invalid_api_response" => new System.Text.Json.JsonException(Config.ApiKey),
            _ => new InvalidOperationException(Config.ApiKey) }));
        Assert.Equal(3, await Run(repo, repo.Pairs(2), fake));
        Assert.Equal(2, fake.Calls);
        Assert.Equal("error", Record(repo)["status"]!.GetValue<string>());
        Assert.Equal(code, Record(repo)["errors"]![0]!.GetValue<string>());
        Assert.Equal("ok", Record(repo, 1)["status"]!.GetValue<string>());
        foreach (var path in Directory.GetFiles(repo.Out)) Assert.DoesNotContain(Config.ApiKey, File.ReadAllText(path));
    }

    /// <summary>Kiểm tra lỗi quyền, thanh toán hoặc hạn mức dừng lượt và giữ kết quả trước đó.</summary>
    // Kịch bản: Kiểm tra lỗi quyền, thanh toán hoặc hạn mức dừng lượt và giữ kết quả trước đó.
    [Theory]
    [InlineData(401)] [InlineData(402)] [InlineData(403)] [InlineData(429)]
    public async Task TerminalHttpErrorsStopAndPreservePriorResults(int status)
    {
        using var repo = new TempRepo();
        var fake = new FakeClient(i => i == 1 ? Reply() : throw new ApiException($"http_{status}", status));
        Assert.Equal(2, await Run(repo, repo.Pairs(), fake));
        Assert.Equal(2, fake.Calls);
        Assert.Equal("ok", Record(repo)["status"]!.GetValue<string>());
        Assert.Equal(status, Record(repo, 1)["http_status"]!.GetValue<int>());
        Assert.False(File.Exists(Path.Combine(repo.Out, "P2.json")));
        Assert.Contains("missing_result", File.ReadAllText(Path.Combine(repo.Out, "summary.csv")));
    }

    /// <summary>Kiểm tra metadata sai chặn resume trước khi gọi client, kể cả force.</summary>
    // Kịch bản: Kiểm tra metadata sai chặn resume trước khi gọi client, kể cả force.
    [Theory]
    [InlineData("path_a", "b.py")]
    [InlineData("thinking", "enabled")]
    [InlineData("prompt_version", "v2")]
    [InlineData("model", "other")]
    public async Task ResumePreflightRejectsIncompatibleResultsBeforeCalling(string key, string value)
    {
        using var repo = new TempRepo();
        var pairs = repo.Pairs(2);
        foreach (var status in new[] { "ok", "invalid", "error" })
        foreach (var force in new[] { false, true })
        {
            Directory.CreateDirectory(repo.Out);
            var previous = new JsonObject { ["model"] = Config.Model, ["thinking"] = "disabled", ["prompt_version"] = "v1", ["path_a"] = "a.py", ["path_b"] = "b.py", ["status"] = status };
            previous[key] = value;
            File.WriteAllText(Path.Combine(repo.Out, "P1.json"), previous.ToJsonString());
            var fake = new FakeClient(_ => Reply());
            await Assert.ThrowsAsync<ArgumentException>(() => Run(repo, pairs, fake, force));
            Assert.Equal(0, fake.Calls);
        }
    }

    /// <summary>Kiểm tra kết quả cũ hỏng hoặc thiếu model chặn gọi AI.</summary>
    // Kịch bản: Kiểm tra kết quả cũ hỏng hoặc thiếu model chặn gọi AI.
    [Fact]
    public async Task CorruptOrMissingModelRejected()
    {
        using var repo = new TempRepo();
        Directory.CreateDirectory(repo.Out);
        var pairs = repo.Pairs(1);
        foreach (var old in new[] { "{broken", "[]", "{}" })
        {
            File.WriteAllText(Path.Combine(repo.Out, "old.json"), old);
            var fake = new FakeClient(_ => Reply());
            await Assert.ThrowsAsync<ArgumentException>(() => Run(repo, pairs, fake));
            Assert.Equal(0, fake.Calls);
        }
    }

    /// <summary>Kiểm tra phản hồi rỗng được hỏi lại ở lượt sau và khóa AI phản chiếu được che khi lưu.</summary>
    // Kịch bản: Kiểm tra phản hồi rỗng được hỏi lại ở lượt sau và khóa AI phản chiếu được che khi lưu.
    [Fact]
    public async Task EmptyResponseRetriesAndEchoedKeyIsRedacted()
    {
        using var repo = new TempRepo();
        var pairs = repo.Pairs(1);
        Assert.Equal(3, await Run(repo, pairs, new FakeClient(_ => Reply(""))));
        Assert.Equal(0, await Run(repo, pairs, new FakeClient(_ => Reply(ValidatorTests.Valid.Replace("Hai đoạn có cấu trúc tương đồng.", Config.ApiKey)))));
        foreach (var path in Directory.GetFiles(repo.Out)) Assert.DoesNotContain(Config.ApiKey, File.ReadAllText(path));
    }

    /// <summary>Kiểm tra JSON bọc Markdown, lý do kết thúc và giới hạn dòng được ghi nhất quán.</summary>
    // Kịch bản: Kiểm tra JSON bọc Markdown, lý do kết thúc và giới hạn dòng được ghi nhất quán.
    [Fact]
    public async Task WrappedResponseFinishReasonAndLineCountAgree()
    {
        using var repo = new TempRepo();
        File.WriteAllText(Path.Combine(repo.Root, "a.py"), "a\fb\u2028c\r\nd\re\n");
        var pairs = repo.Pairs(1);
        var text = "```json\n" + ValidatorTests.Valid + "\n```";
        Assert.Equal(0, await Run(repo, pairs, new FakeClient(_ => Reply(text) with { FinishReason = "length" })));
        Assert.Equal("invalid", Record(repo)["status"]!.GetValue<string>());
        Assert.Equal("markdown_wrapped", Record(repo)["errors"]![0]!.GetValue<string>());
        Assert.Equal("length", Record(repo)["finish_reason"]!.GetValue<string>());
        Assert.Contains("length", File.ReadAllText(Path.Combine(repo.Out, "summary.csv")));
        Assert.Equal(0, await Run(repo, pairs, new FakeClient(_ => Reply(ValidatorTests.Valid.Replace("\"to_line\":2", "\"to_line\":4"))), true));
        Assert.Equal("line_out_of_range", Record(repo)["errors"]![0]!.GetValue<string>());
    }

    /// <summary>Kiểm tra summary không đếm lặp dòng và giữ ô CSV có ký tự đặc biệt.</summary>
    // Kịch bản: Kiểm tra summary không đếm lặp dòng và giữ ô CSV có ký tự đặc biệt.
    [Fact]
    public async Task SummaryCountsUnionAndEscapesCsv()
    {
        using var repo = new TempRepo();
        var pairs = repo.Pairs(1);
        pairs[0] = pairs[0] with { Level = "a,\"b\"\nnext" };
        var node = JsonNode.Parse(ValidatorTests.Valid)!;
        node["matched_lines"]!.AsArray().Add(new JsonObject { ["from_line"] = 2, ["to_line"] = 2 });
        Assert.Equal(0, await Run(repo, pairs, new FakeClient(_ => Reply(node.ToJsonString()))));
        var rows = PairListReader.ParseCsv(File.ReadAllText(Path.Combine(repo.Out, "summary.csv")));
        Assert.Equal("2", rows[1][4]);
        Assert.Equal(pairs[0].Level, rows[1][6]);
    }
}
