using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Dtos;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CodeSimilarity.Api.Services;

// Tài liệu OpenAPI công khai cho Nhóm 1.2: chỉ có các endpoint /scans. Trang Tài liệu API trên web đọc từ đây.
public static class ScansOpenApi
{
    public const string DocumentName = "scans";

    // Chỉ khớp đúng tài liệu "scans", không để lộ tài liệu đầy đủ "v1"
    public const string Route = "/api/v1/docs/{documentName:regex(^scans$)}.json";

    public static void Configure(OpenApiOptions o)
    {
        o.ShouldInclude = d => d.RelativePath?.StartsWith("api/v1/similarity/scans", StringComparison.OrdinalIgnoreCase) == true;
        o.AddOperationTransformer((op, context, _) =>
        {
            // Ví dụ tạo từ chính các DTO nên đổi tên trường thì ví dụ đổi theo
            if (context.Description.HttpMethod == "POST")
            {
                SetExample(op.RequestBody?.Content, Request);
                SetExample(op.Responses?["202"].Content, new ScanResponse("scan_2026_001", Dtos.ScanStatus.Processing));
            }
            else
            {
                SetExample(op.Responses?["200"].Content, Done);
            }
            return Task.CompletedTask;
        });
    }

    private static void SetExample<T>(IDictionary<string, OpenApiMediaType>? content, T example)
    {
        foreach (var media in content?.Values ?? [])
            media.Example = JsonSerializer.SerializeToNode(example);
    }

    private static readonly CreateScanRequest Request = new("BT01", "python", "import sys\n",
    [
        new("sub_001", "SV01", "import sys\n\ndef square(n):\n    return n * n\n"),
        new("sub_014", "SV14", "import sys\n\ndef square(value):\n    return value * value\n"),
    ]);

    private static readonly ScanResponse Done = new("scan_2026_001", Dtos.ScanStatus.Done,
    [
        new("sub_001", "SV01", 86.5, "sub_014", [new(3, 4)], "Hai hàm cùng tính bình phương, khác tên tham số.",
            Dtos.RiskLevel.High, "https://example.com/reports/scan_2026_001/sub_001"),
    ], new AiUsageSummary(3, 4200, 350, 5800));
}
