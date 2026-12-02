// Chạy và lưu kết quả: điều phối cặp bài, resume và xuất JSON/CSV có che khóa API.
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AiV1Experiment;
/// <summary>Điều phối từng cặp bài qua client AI, kiểm tra phản hồi và lưu tiến độ để tiếp tục lượt chạy sau.</summary>
public sealed class ExperimentRunner(IChatClient client)
{
    /// <summary>Chạy các cặp cần xử lý, lưu kết quả và summary sau từng cặp; trả mã thoát phản ánh tình trạng cả lượt.</summary>
    /// <param name="pairs">Các cặp được chọn trong lượt này.</param>
    /// <param name="config">Cấu hình AI và metadata dùng kiểm tra kết quả cũ.</param>
    /// <param name="output">Thư mục lưu JSON từng cặp và summary.csv.</param>
    /// <param name="systemPrompt">System prompt v1 gửi nguyên nội dung cho client.</param>
    /// <param name="force">Chạy lại cả cặp đã có kết quả ok/invalid khi true.</param>
    /// <returns>0 nếu mọi cặp có kết quả ok/invalid; 2 nếu bị dừng bởi lỗi HTTP nghiêm trọng; 3 nếu còn lỗi/thiếu.</returns>
    /// <exception cref="ArgumentException">Kết quả cũ không đọc được hoặc không tương thích cấu hình/cặp hiện tại.</exception>
    public async Task<int> RunAsync(IReadOnlyList<Pair> pairs, EnvConfig config, string output, string systemPrompt, bool force = false)
    {
        var store = new ResultStore(output, config.ApiKey);
        var records = store.Load(pairs, config);
        bool stopped = false;
        foreach (var pair in pairs)
        {
            // invalid là kết quả thực nghiệm đã ghi nhận; chỉ error/thiếu mới được hỏi lại khi resume.
            if (!force && records.TryGetValue(pair.PairId, out var previous) && ResponseValidator.String(previous["status"]) is "ok" or "invalid") continue;
            var record = new JsonObject {
                ["pair_id"] = pair.PairId, ["path_a"] = pair.PathA, ["path_b"] = pair.PathB,
                ["model"] = config.Model, ["thinking"] = config.Thinking, ["prompt_version"] = "v1",
                ["timestamp"] = DateTimeOffset.UtcNow.ToString("O"), ["latency"] = 0,
                ["usage"] = new JsonObject(), ["http_status"] = null, ["finish_reason"] = null,
                ["status"] = "error", ["errors"] = new JsonArray(), ["raw_response"] = ""
            };
            var watch = Stopwatch.StartNew();
            void Error(string code, int? status = null)
            {
                record["status"] = "error";
                record["errors"] = new JsonArray(JsonValue.Create(code));
                record["http_status"] = status;
                // Quyền, thanh toán hoặc hạn mức cần xử lý bên ngoài; gọi tiếp các cặp khác chỉ tạo thêm lỗi.
                stopped = status is 401 or 402 or 403 or 429;
            }
            try
            {
                var result = await client.SendAsync(config, systemPrompt, PromptBuilder.Build(pair.SourceA, pair.SourceB));
                record["raw_response"] = result.Text;
                record["usage"] = result.Usage.DeepClone();
                record["http_status"] = result.HttpStatus;
                record["finish_reason"] = result.FinishReason;
                var errors = ResponseValidator.Validate(result.Text, PromptBuilder.SourceLines(pair.SourceA).Length);
                record["errors"] = new JsonArray(errors.Select(x => (JsonNode?)JsonValue.Create(x)).ToArray());
                record["status"] = errors.Contains("empty_response") ? "error" : errors.Count > 0 ? "invalid" : "ok";
                var (parsed, parseErrors) = ResponseValidator.Parse(result.Text);
                if (!parseErrors.Contains("empty_response") && !parseErrors.Contains("invalid_json")) record["parsed"] = parsed;
            }
            catch (ApiException error) { Error(error.Code, error.HttpStatus); }
            catch (HttpRequestException error) when (error.StatusCode.HasValue) { Error($"http_{(int)error.StatusCode.Value}", (int)error.StatusCode.Value); }
            catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException or TimeoutException)
            { Error("network_error"); }
            catch (Exception error) when (error is JsonException or ArgumentException or DecoderFallbackException)
            { Error("invalid_api_response"); }
            catch (Exception) { Error("unexpected_error"); }
            record["latency"] = Math.Round(watch.Elapsed.TotalSeconds, 6);
            records[pair.PairId] = store.Write(pair, record);
            store.WriteSummary(pairs, records);
            if (stopped) break;
        }
        store.WriteSummary(pairs, records);
        // Mã 2 báo lượt bị dừng; mã 3 báo còn cặp lỗi/thiếu, còn invalid vẫn là kết quả đã hoàn tất.
        if (stopped) return 2;
        return pairs.All(pair => records.TryGetValue(pair.PairId, out var record) && ResponseValidator.String(record["status"]) is "ok" or "invalid") ? 0 : 3;
    }

    /// <summary>Nạp và lọc cặp theo tùy chọn CLI, xem prompt hoặc chạy khô; chỉ nạp cấu hình và gọi AI khi có cờ Run.</summary>
    /// <param name="options">Tùy chọn xem prompt, chạy khô hoặc gọi AI thực tế.</param>
    /// <param name="root">Root repo chứa dữ liệu và prompt thực nghiệm.</param>
    /// <param name="output">Nơi in prompt và thông tin chạy khô, không phải thư mục kết quả.</param>
    /// <returns>0 khi chạy khô thành công, hoặc mã thoát từ RunAsync khi gọi AI.</returns>
    /// <exception cref="ArgumentException">Không tìm thấy cặp được chọn hoặc đầu vào/cấu hình/kết quả cũ không hợp lệ.</exception>
    public static async Task<int> ExecuteAsync(Options options, string root, TextWriter output)
    {
        string here = Path.Combine(root, "experiments/week-02/ai-v1");
        var pairs = PairListReader.Read(options.Pairs ?? Path.Combine(here, "pairs", "pairs-dev.csv"), root);
        if (options.Only != null)
        {
            pairs = pairs.Where(pair => pair.PairId == options.Only).ToList();
            if (pairs.Count == 0) throw new ArgumentException("Không tìm thấy pair_id trong --only.");
        }
        string LoadPrompt() => File.ReadAllText(Path.Combine(here, "prompt", "system-prompt-v1.txt")).Replace("\r\n", "\n").Replace('\r', '\n');
        if (options.ShowPrompt != null)
        {
            var selected = pairs.FirstOrDefault(pair => pair.PairId == options.ShowPrompt)
                ?? throw new ArgumentException("Không tìm thấy pair_id trong --show-prompt.");
            output.WriteLine("=== SYSTEM PROMPT ===");
            output.Write(LoadPrompt());
            output.WriteLine("\n=== USER PROMPT ===");
            output.WriteLine(PromptBuilder.Build(selected.SourceA, selected.SourceB));
            return 0; // Theo README: in prompt rồi thoát, kể cả khi truyền kèm --run.
        }
        if (!options.Run)
        {
            foreach (var pair in pairs)
                output.WriteLine($"{pair.PairId}: {pair.PathA} ({PromptBuilder.SourceLines(pair.SourceA).Length} dòng) / {pair.PathB} ({PromptBuilder.SourceLines(pair.SourceB).Length} dòng)");
            output.WriteLine($"Chế độ khô: {pairs.Count} cặp hợp lệ; không gọi API.");
            return 0;
        }
        // Nạp cấu hình sau nhánh chạy khô để xem dữ liệu/prompt không cần đọc file chứa bí mật.
        var config = EnvConfig.Load(root);
        string slug = Regex.Replace(config.Model, "[^A-Za-z0-9._-]+", "-").Trim('.', '-');
        if (slug.Length == 0) slug = "model";
        using var http = new HttpClient(DeepSeekChatClient.CreateHandler()) { Timeout = Timeout.InfiniteTimeSpan };
        return await new ExperimentRunner(new DeepSeekChatClient(http)).RunAsync(pairs, config,
            options.Out ?? Path.Combine(here, "results", slug), LoadPrompt(), options.Force);
    }
}



/// <summary>Nạp kết quả tương thích và ghi JSON/CSV có che khóa API để lưu tiến độ thực nghiệm.</summary>
public sealed class ResultStore(string output, string apiKey)
{
    public static readonly string[] SummaryFields = ["pair_id", "status", "errors", "risk_level", "matched_line_count",
        "expected_risk", "level", "risk_match", "latency_seconds", "prompt_tokens", "completion_tokens", "reasoning_tokens", "finish_reason"];
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Nạp kết quả cũ theo tên file và kiểm tra tương thích trước khi cho phép tiếp tục lượt chạy.</summary>
    /// <exception cref="ArgumentException">JSON cũ không đọc được, khác model/thinking/prompt hoặc cặp đã đổi đường dẫn.</exception>
    public Dictionary<string, JsonObject> Load(IReadOnlyList<Pair> pairs, EnvConfig config)
    {
        var records = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        if (Directory.Exists(output)) foreach (var path in Directory.EnumerateFiles(output, "*.json"))
        {
            JsonObject record;
            try { record = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException(); }
            catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
            { throw new ArgumentException("Không đọc được kết quả cũ; dùng thư mục --out mới."); }
            if (ResponseValidator.String(record["model"]) != config.Model)
                throw new ArgumentException("Thư mục --out có kết quả của model khác hoặc thiếu model.");
            records[Path.GetFileNameWithoutExtension(path)] = record;
        }
        foreach (var record in records.Values)
            if (ResponseValidator.String(record["thinking"]) != config.Thinking || ResponseValidator.String(record["prompt_version"]) != "v1")
                throw new ArgumentException("Kết quả cũ khác thinking hoặc prompt_version; dùng --out mới.");
        foreach (var pair in pairs)
            if (records.TryGetValue(pair.PairId, out var previous) &&
                (ResponseValidator.String(previous["path_a"]) != pair.PathA || ResponseValidator.String(previous["path_b"]) != pair.PathB))
                throw new ArgumentException("pair_id cũ trỏ tới bài khác; dùng --out mới.");
        return records;
    }

    /// <summary>Ghi kết quả một cặp qua file tạm, che khóa API và trả lại bản JSON đã che để dùng cho summary.</summary>
    public JsonObject Write(Pair pair, JsonObject record)
    {
        Directory.CreateDirectory(output);
        string serialized = record.ToJsonString(JsonOptions);
        if (apiKey.Length > 0)
        {
            // Che dạng khóa đã escape trong JSON để cả khóa chứa ký tự đặc biệt cũng không bị lưu.
            string escapedKey = JsonSerializer.Serialize(apiKey, JsonOptions)[1..^1];
            serialized = serialized.Replace(escapedKey, "[REDACTED]", StringComparison.Ordinal);
        }
        AtomicWrite(Path.Combine(output, pair.PairId + ".json"), serialized + "\n");
        return JsonNode.Parse(serialized)!.AsObject();
    }

    static void AtomicWrite(string path, string content)
    {
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, content, new System.Text.UTF8Encoding(false));
        // Thay file sau khi ghi xong để không để lại kết quả đích bị ghi dở khi tiến trình gián đoạn.
        File.Move(temporary, path, true);
    }

    /// <summary>Ghi summary.csv cho tập cặp được chọn, giữ trạng thái thiếu kết quả và che khóa trong từng ô.</summary>
    public void WriteSummary(IReadOnlyList<Pair> pairs, IReadOnlyDictionary<string, JsonObject> records)
    {
        Directory.CreateDirectory(output);
        string Escape(string value)
        {
            if (apiKey.Length > 0) value = value.Replace(apiKey, "[REDACTED]", StringComparison.Ordinal);
            return value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
        var lines = new List<string> { string.Join(",", SummaryFields) };
        foreach (var pair in pairs)
        {
            records.TryGetValue(pair.PairId, out var record);
            lines.Add(string.Join(",", SummaryRow(pair, record).Select(Escape)));
        }
        AtomicWrite(Path.Combine(output, "summary.csv"), string.Join("\r\n", lines) + "\r\n");
    }

    /// <summary>Chuyển một cặp và kết quả tùy chọn thành các ô theo SummaryFields, đếm hợp các khoảng dòng hợp lệ.</summary>
    /// <param name="pair">Cặp bài cung cấp nhãn đối chiếu và giới hạn dòng bài A.</param>
    /// <param name="record">Kết quả đã lưu; null tạo hàng error/missing_result.</param>
    public static string[] SummaryRow(Pair pair, JsonObject? record)
    {
        var row = SummaryFields.ToDictionary(key => key, _ => "");
        row["pair_id"] = pair.PairId; row["expected_risk"] = pair.ExpectedRisk; row["level"] = pair.Level;
        if (record == null) { row["status"] = "error"; row["errors"] = "missing_result"; }
        else
        {
            row["status"] = ResponseValidator.String(record["status"]) ?? "error";
            var errors = (record["errors"] as JsonArray)?.Select(x => x?.ToString() ?? "").ToArray() ?? [];
            row["errors"] = string.Join(";", errors);
            row["latency_seconds"] = record["latency"]?.ToString() ?? "";
            row["finish_reason"] = record["finish_reason"]?.ToString() ?? "";
            if (record["parsed"] is JsonObject parsed)
            {
                string? risk = ResponseValidator.String(parsed["risk_level"]);
                if (risk is "low" or "medium" or "high")
                {
                    row["risk_level"] = risk;
                    if (pair.ExpectedRisk.Length > 0) row["risk_match"] = (risk == pair.ExpectedRisk).ToString().ToLowerInvariant();
                }
                if (parsed["matched_lines"] is JsonArray ranges && !errors.Any(x => x is "invalid_matched_lines" or "line_range_invalid" or "line_out_of_range"))
                {
                    // Gộp khoảng để đếm dòng duy nhất mà không cấp phát từng dòng.
                    var intervals = new List<(int Start, int End)>();
                    bool valid = true;
                    int lineCount = PromptBuilder.SourceLines(pair.SourceA).Length;
                    foreach (var item in ranges)
                    {
                        if (item is not JsonObject range || !ResponseValidator.TryInteger(range["from_line"], out var start) ||
                            !ResponseValidator.TryInteger(range["to_line"], out var end) || start < 1 || start > end || end > lineCount)
                        { valid = false; break; }
                        intervals.Add(((int)start, (int)end));
                    }
                    if (valid)
                    {
                        long count = 0; int last = 0;
                        foreach (var (start, end) in intervals.OrderBy(x => x.Start))
                        {
                            if (end > last) count += end - Math.Max(start - 1, last);
                            last = Math.Max(last, end);
                        }
                        row["matched_line_count"] = count.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }
            if (record["usage"] is JsonObject usage)
                foreach (var key in new[] { "prompt_tokens", "completion_tokens", "reasoning_tokens" }) row[key] = usage[key]?.ToString() ?? "";
        }
        return SummaryFields.Select(key => row[key]).ToArray();
    }
}
