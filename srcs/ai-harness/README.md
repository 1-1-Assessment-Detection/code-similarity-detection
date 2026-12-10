# Khung AI Harness tuần 3

Nhánh `feature/week-03-ai-tools-dataset` dùng chung cho [#40](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/40) và [#41](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/41). Project .NET 8 tham chiếu `CodeSimilarity.Core` để dùng dữ liệu từ Lớp 1. Các công cụ và bộ dữ liệu sẽ được bổ sung theo từng issue.

## Phân công

| Người phụ trách | Dữ liệu | Công cụ và kiểm thử |
| --- | --- | --- |
| Huy Vũ (#40) | `datasets/week-03/python/` | `Tools/SimilarSnippetTool.cs`, `Tools/TemplateCodeTool.cs` và test tương ứng |
| Trung Nguyên (#41) | `datasets/week-03/cpp/` | `Tools/ClassFrequencyTool.cs` và test tương ứng |

Các đường dẫn `Tools/` nằm trong `srcs/ai-harness/`. Đặt test trong `tests/CodeSimilarity.AiHarness.Tests/`. Trao đổi trước khi sửa project hoặc model chung, rồi kiểm tra chéo công cụ của nhau.

## Đề xuất để hai người chốt trước khi triển khai

- Hai công cụ #40 dùng kiểu dữ liệu hiện tại của Core. Khi Mảng 1 bàn giao, kiểm tra lại cách truyền cặp và nguồn gốc của cùng phiên quét theo ví dụ bên dưới.
- Kế thừa header tuần 2 cho cả hai ngôn ngữ. `submissions.csv` dùng `submission_id,path,language,problem,type,source,original_id,level`. `ground-truth.csv` dùng `copy_id,original_id,copy_path,original_path,level,change_description`. Dùng đường dẫn tương đối từ gốc repo trong cả hai CSV để tham chiếu bài của các tuần trước. `level` ghi mức biến đổi 1–4 của ca sao chép có căn cứ. Hai người cần chốt cách ghi cặp độc lập và cặp chung template khi lập danh sách nghiệm thu.

## Build và test

Chạy từ thư mục gốc repository với SDK hỗ trợ .NET 8 và .NET 8 Runtime:

```powershell
dotnet build srcs/ai-harness/CodeSimilarity.AiHarness.csproj
dotnet test tests/CodeSimilarity.AiHarness.Tests/CodeSimilarity.AiHarness.Tests.csproj
```

## Xem đoạn giống và template (#40)

Ví dụ C# chạy từ thư mục gốc repo với các namespace như ví dụ #41 bên dưới. Phiên này có hai bài Python và dùng template Two Sum của giảng viên:

```csharp
var a = new Submission("PY-W3-04", File.ReadAllText("datasets/week-03/python/original/two-sum-04.py"));
var b = new Submission("PY-W3-06", File.ReadAllText("datasets/week-03/python/copied/two-sum-06.py"));
var session = new ScanSessionContext("demo", "1-two-sum", SourceLanguage.Python, null, [a, b]);
session = session with { TemplateCode = TemplateCodeTool.Read(session, Directory.GetCurrentDirectory()) };
var match = new WinnowingDetector().Detect(session.Language, session.TemplateCode ?? "", session.Submissions).Single();
foreach (var pair in SimilarSnippetTool.Read(b, a, match))
{
    Console.WriteLine($"{pair.A.SubmissionId} dòng {pair.A.Range.FromLine}: {pair.A.Text}");
    Console.WriteLine($"{pair.B.SubmissionId} dòng {pair.B.Range.FromLine}: {pair.B.Text}");
}
```

- `xem_code_mau_giang_vien` trả `TemplateCode` của phiên quét nếu có, tức `template_code` mà Nhóm 1.2 gửi kèm yêu cầu quét. Cách này dùng được với mọi đề khi chạy thật. Nếu phiên không mang template (chạy thực nghiệm), công cụ đọc từ `datasets/code_templates/templates/` theo ID hoặc slug và ngôn ngữ của phiên. Ví dụ `1` hoặc `1-two-sum` chọn Two Sum, còn `204-count-primes` trả `null` vì thiếu template. Sai định dạng ID hoặc ngôn ngữ gây lỗi đối số. Thiếu thư mục, nhiều file cùng khớp ID hoặc file trống gây lỗi để người gọi kiểm tra dữ liệu.
- `xem_doan_giong` nhận hai bản nguồn gốc của cùng phiên và kết quả Lớp 1 tương ứng. Công cụ trả từng cặp theo thứ tự **hai bài được yêu cầu**. Mỗi phía có ID, văn bản nguyên gốc và khoảng dòng/cột từ 1, cột theo UTF-16, điểm cuối loại trừ. Danh sách rỗng nghĩa là cặp không có vùng khớp. ID sai cặp hoặc khoảng tọa độ không hợp lệ gây lỗi đối số.
- Chạy riêng hai công cụ bằng `dotnet test tests/CodeSimilarity.AiHarness.Tests --filter "FullyQualifiedName~SimilarSnippetToolTests|FullyQualifiedName~TemplateCodeToolTests"`.


## Đếm tần suất cả lớp (#41)

Ví dụ gọi trực tiếp `ClassFrequencyTool` cho một phiên quét C++:

```csharp
using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Tools;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

var session = new ScanSessionContext(
    "scan_2026_001", "1-two-sum", SourceLanguage.Cpp, null,
    [new Submission("CPP-TS-01", "int need = target - nums[i];")]);

var tool = new ClassFrequencyTool();
var index = tool.Prepare(session);
var result = index.Count("int need = target - nums[i];");
Console.WriteLine($"{result.Status}: {result.MatchingSubmissionCount}/{result.TotalSubmissionCount} ({result.FrequencyRatio:P0})");
```

- `ClassFrequencyTool` (tên tool `dem_tan_suat_ca_lop`) nằm trong `Tools/ClassFrequencyTool.cs`, dùng chung `ScanSessionContext` và `ClassFrequencyResult` trong `Models/` cùng bộ tách token `Normalization/SnippetNormalizer.cs`.
- Quy tắc chuẩn hóa: đưa xuống dòng (`\r\n`/`\r`) về `\n`, bỏ khoảng trắng, nối dòng `\` và comment theo ngôn ngữ (`#` cho Python; `//` và `/* ... */` cho C++) nhưng giữ nguyên nội dung trong chuỗi literal. Tự tách token bằng `SnippetNormalizer` thay vì parse AST để đọc được cả các đoạn code cắt dở mà không cắt nhầm comment nằm trong chuỗi.
- Có hai chế độ `FrequencyMatchMode`: mặc định `NormalizedToken` giữ nguyên tên biến; tùy chọn `NormalizedIdentifier` đổi các định danh không phải từ khóa thành `$ID`.
- Tìm khớp bằng KMP trên dãy token của từng bài nộp và dừng ngay lần khớp đầu tiên, nên mỗi bài chỉ tính tối đa 1 lần dù đoạn code lặp nhiều lần trong file. Có thể gọi `Prepare(session, matchMode)` tạo `ClassFrequencyIndex` một lần nếu cần tra nhiều đoạn trong cùng phiên.
- `CountForSession` lọc theo đúng bộ ba `(ScanId, AssignmentId, Language)` để không lẫn bài giữa các phiên quét hoặc đề bài khác nhau. Trường `Status` (`FrequencyQueryStatus`) phân biệt `Matched`, `NotFound`, `EmptySnippet` (đoạn rỗng, toàn khoảng trắng hoặc chỉ comment) và `EmptySubmissions` (chưa có bài nộp).
- Chạy riêng test của công cụ bằng `dotnet test tests/CodeSimilarity.AiHarness.Tests --filter "FullyQualifiedName~ClassFrequencyToolTests"`.

## Kiểm tra chéo ba công cụ (#41 và #40)

- Cả ba công cụ đều dùng chung `Submission`, `SourceLanguage` của Core và `ScanSessionContext` (`TemplateCode = null` khi đề chưa có template như `204-count-primes`).
- `tests/CodeSimilarity.AiHarness.Tests/AiHarnessCrossCheckTests.cs` kiểm tra nối chuỗi cả 3 công cụ trên bộ dữ liệu tuần 3 (C++ Two Sum, Python Two Sum và C++ Count Primes không có template), kèm một số ca đối chiếu `TemplateCodeTool` và `SimilarSnippetTool`. Chạy riêng bằng `dotnet test tests/CodeSimilarity.AiHarness.Tests --filter "FullyQualifiedName~AiHarnessCrossCheckTests"`.
- Chạy `dotnet test tests/CodeSimilarity.AiHarness.Tests/CodeSimilarity.AiHarness.Tests.csproj` trên .NET 8 (WSL Ubuntu) pass toàn bộ.
