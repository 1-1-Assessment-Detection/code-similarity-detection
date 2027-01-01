using System.Text.Json;
using System.Text.RegularExpressions;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;
using CodeSimilarity.Matching;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Nối 3 công cụ tra cứu với AI cho một cặp bài: khai báo tool để gửi AI, và chạy đúng công cụ khi AI gọi.
/// Không bao giờ ném lỗi ra ngoài: gọi sai thì trả chuỗi bắt đầu bằng "LỖI" để AI tự sửa.
/// </summary>
public sealed class PairCheckTools
{
    private static readonly Regex LineBreak = new(@"\r\n|\r|\n");
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly PairCheckRequest _request;
    private readonly ScanSessionContext? _class;
    private ClassFrequencyIndex? _frequencyIndex;

    /// <param name="classContext">Code cả lớp (code gốc) để đếm tần suất; null thì không khai báo tool đếm tần suất.</param>
    public PairCheckTools(PairCheckRequest request, ScanSessionContext? classContext)
    {
        _request = request;
        _class = classContext is { Submissions.Count: > 0 } ? classContext : null;

        var definitions = new List<ToolDefinition>
        {
            ToolDefinition.Create(SimilarSnippetTool.ToolName,
                "Xem các đoạn code mà thuật toán Lớp 1 đánh dấu là nghi trùng giữa bài A và bài B, kèm số dòng.",
                """{"type":"object","properties":{}}"""),
            ToolDefinition.Create(TemplateCodeTool.ToolName,
                "Xem code mẫu (code khung) giảng viên phát cho cả lớp. Phần trùng với code mẫu không phải bằng chứng sao chép.",
                """{"type":"object","properties":{}}"""),
        };
        if (_class != null)
        {
            definitions.Add(ToolDefinition.Create(ClassFrequencyTool.ToolName,
                "Đếm xem một đoạn code xuất hiện trong bao nhiêu bài của cả lớp. Đoạn có ở nhiều bài là cách viết phổ biến, không phải bằng chứng sao chép.",
                """{"type":"object","properties":{"bai":{"type":"string","enum":["A","B"],"description":"Đoạn cần đếm nằm ở bài nào."},"from_line":{"type":"integer","description":"Dòng đầu của đoạn."},"to_line":{"type":"integer","description":"Dòng cuối của đoạn."}},"required":["bai","from_line","to_line"]}"""));
        }
        Definitions = definitions;
    }

    public IReadOnlyList<ToolDefinition> Definitions { get; }

    /// <summary>Chạy công cụ AI yêu cầu và trả kết quả dạng chữ (thường là JSON) để gửi lại cho AI.</summary>
    public string Execute(string name, string argumentsJson)
    {
        try
        {
            return name switch
            {
                SimilarSnippetTool.ToolName => SimilarSnippets(),
                TemplateCodeTool.ToolName => TemplateCode(),
                ClassFrequencyTool.ToolName => ClassFrequency(argumentsJson),
                _ => $"LỖI: không có công cụ tên \"{name}\". Chỉ dùng: {string.Join(", ", Definitions.Select(d => d.Function.Name))}."
            };
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            return $"LỖI: gọi {name} thất bại ({ex.Message}).";
        }
    }

    private string SimilarSnippets()
    {
        var a = new SessionSubmission("A", _request.CodeA);
        var b = new SessionSubmission("B", _request.CodeB);
        var spansA = ToSpans(_request.CodeA, _request.SegmentsA);
        var spansB = ToSpans(_request.CodeB, _request.SegmentsB);
        var snippets = SimilarSnippetTool.Read(a, spansA, b, spansB);
        return JsonSerializer.Serialize(new
        {
            bai_a = snippets.A.Select(Describe),
            bai_b = snippets.B.Select(Describe),
        }, Json);
    }

    // Khoảng dòng -> tọa độ lấy trọn các dòng; bỏ đoạn vượt quá file hoặc rỗng
    private static List<CodeSpan> ToSpans(string code, IEnumerable<LineRange> ranges)
    {
        var lines = LineBreak.Split(code);
        var spans = new List<CodeSpan>();
        foreach (var r in ranges)
        {
            var from = Math.Max(1, r.FromLine);
            var to = Math.Min(lines.Length, r.ToLine);
            if (from > to) continue;
            var span = new CodeSpan(from, 0, to, lines[to - 1].Length);
            if (from < to || span.EndColumn > 0) spans.Add(span);
        }
        return spans;
    }

    private static object Describe(SourceSnippet s)
    {
        var numbered = LineBreak.Split(s.Text).Select((line, i) => $"{s.Span.StartLine + i}: {line.TrimEnd()}");
        return new { from_line = s.Span.StartLine, to_line = s.Span.EndLine, code = string.Join("\n", numbered) };
    }

    // Bài thật mang sẵn template trong request; không có thì báo không có (không tra thư mục dataset ở đây)
    private string TemplateCode()
    {
        var template = string.IsNullOrWhiteSpace(_request.TemplateCode)
            ? null
            : TemplateCodeTool.Read(Session(), repositoryRoot: "");
        return template ?? "Đề này không có code mẫu của giảng viên.";
    }

    private string ClassFrequency(string argumentsJson)
    {
        if (_class == null)
            return "LỖI: phiên quét này không có dữ liệu cả lớp để đếm tần suất.";

        using var args = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
        var root = args.RootElement;
        // AI chỉ gửi số dòng, không chép lại code: chữ AI viết ra là phần tốn thời gian nhất
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("bai", out var side) || side.ValueKind != JsonValueKind.String || side.GetString() is not ("A" or "B")
            || !root.TryGetProperty("from_line", out var f) || f.ValueKind != JsonValueKind.Number || !f.TryGetInt32(out var from)
            || !root.TryGetProperty("to_line", out var t) || t.ValueKind != JsonValueKind.Number || !t.TryGetInt32(out var to))
            return "LỖI: cần đủ \"bai\" (\"A\" hoặc \"B\"), \"from_line\" và \"to_line\" (số nguyên).";

        var lines = LineBreak.Split(side.GetString() == "A" ? _request.CodeA : _request.CodeB);
        if (from < 1 || from > to || to > lines.Length)
            return $"LỖI: khoảng dòng {from}..{to} sai, phải có 1 <= from_line <= to_line <= {lines.Length}.";

        _frequencyIndex ??= new ClassFrequencyTool().Prepare(_class);
        var result = _frequencyIndex.Count(string.Join("\n", lines[(from - 1)..to]));
        var others = result.MatchedSubmissionIds.Count(id => id != _request.NameA && id != _request.NameB);

        // Đoạn chỉ có ở hai bài đang so: không đưa tỷ lệ, vì lớp ít bài thì 2 bài đã vượt mốc 30% và AI tưởng là phổ biến
        if (result.Status == FrequencyQueryStatus.Matched && others == 0)
            return JsonSerializer.Serialize(new
            {
                so_bai_khac_chua_doan_nay = 0,
                ghi_chu = "Ngoài Bài A và Bài B, không bài nào khác trong lớp có đoạn này: KHÔNG phải đoạn phổ biến. "
                    + "Hiếm chưa đủ là bằng chứng: đoạn ngắn thông dụng hoặc thuật toán kinh điển vẫn không tính.",
            }, Json);

        return JsonSerializer.Serialize(new
        {
            so_bai_khac_chua_doan_nay = others,
            so_bai_chua_doan_nay = result.MatchingSubmissionCount,
            tong_so_bai = result.TotalSubmissionCount,
            ty_le = Math.Round(result.FrequencyRatio, 3),
            ghi_chu = result.Status switch
            {
                FrequencyQueryStatus.EmptySnippet => "Đoạn code rỗng hoặc chỉ có khoảng trắng/comment.",
                FrequencyQueryStatus.NotFound => "Không bài nào chứa đoạn này (đoạn có thể vắt qua chỗ code mẫu đã bị xóa, hãy thử đoạn ngắn hơn).",
                _ => "Số bài đã tính cả bài A và bài B nếu chúng chứa đoạn này.",
            },
        }, Json);
    }

    private ScanSessionContext Session() => new("pair", "pair",
        _request.Language == "python" ? SourceLanguage.Python : SourceLanguage.Cpp, _request.TemplateCode,
        [new SessionSubmission("A", _request.CodeA), new SessionSubmission("B", _request.CodeB)]);
}
