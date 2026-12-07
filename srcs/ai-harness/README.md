# Khung AI Harness tuần 3

Nhánh `feature/week-03-ai-tools-dataset` dùng chung cho [#40](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/40) và [#41](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/41). Project .NET 8 tham chiếu `CodeSimilarity.Core` để dùng dữ liệu từ Lớp 1. Các công cụ và bộ dữ liệu sẽ được bổ sung theo từng issue.

## Phân công

| Người phụ trách | Dữ liệu | Công cụ và kiểm thử |
| --- | --- | --- |
| Huy Vũ (#40) | `datasets/week-03/python/` | `Tools/SimilarSnippetTool.cs`, `Tools/TemplateCodeTool.cs` và test tương ứng |
| Trung Nguyên (#41) | `datasets/week-03/cpp/` | `Tools/ClassFrequencyTool.cs` và test tương ứng |

Các đường dẫn `Tools/` nằm trong `srcs/ai-harness/`. Đặt test trong `tests/CodeSimilarity.AiHarness.Tests/`. Trao đổi trước khi sửa project hoặc model chung, rồi kiểm tra chéo công cụ của nhau.

## Đề xuất để hai người chốt trước khi triển khai

- Dùng lại `Submission` và `SourceLanguage` của Core. Công cụ xem đoạn giống có thể nhận `PairMatch` và dùng `MatchedRegion` của Lớp 1. Giữ thứ tự hai bài theo ID của cặp và tọa độ theo `SourceRange` của Core, với dòng và cột bắt đầu từ 1, cột tính theo UTF-16 và điểm cuối loại trừ.
- Phạm vi đầu vào của một lượt tra cứu là một phiên quét, một đề bài và một ngôn ngữ. Tra template theo đề và ngôn ngữ trong `datasets/code_templates/templates/`. Cần chốt cách biểu diễn trường hợp thiếu template vì thư mục này hiện chưa có template cho đề Đếm số nguyên tố (204).
- Kế thừa header tuần 2 cho cả hai ngôn ngữ. `submissions.csv` dùng `submission_id,path,language,problem,type,source,original_id,level`. `ground-truth.csv` dùng `copy_id,original_id,copy_path,original_path,level,change_description`. Dùng đường dẫn tương đối từ gốc repo trong cả hai CSV để tham chiếu bài của các tuần trước. `level` ghi mức biến đổi 1–4 của ca sao chép có căn cứ. Hai người cần chốt cách ghi cặp độc lập và cặp chung template khi lập danh sách nghiệm thu.

## Build và test

Chạy từ thư mục gốc repository với SDK hỗ trợ .NET 8 và .NET 8 Runtime:

```powershell
dotnet build srcs/ai-harness/CodeSimilarity.AiHarness.csproj
dotnet test tests/CodeSimilarity.AiHarness.Tests/CodeSimilarity.AiHarness.Tests.csproj
```

Project xUnit đã sẵn sàng để thêm test theo từng công cụ.


## Công cụ `dem_tan_suat_ca_lop` (`ClassFrequencyTool` — #41)

- **File triển khai:** `Tools/ClassFrequencyTool.cs`, `Normalization/SnippetNormalizer.cs`, `Models/ScanSessionContext.cs`, `Models/ClassFrequencyResult.cs`.
- **Kiểm thử:** `tests/CodeSimilarity.AiHarness.Tests/ClassFrequencyToolTests.cs` (19 test method / 23 test case cho cả Python và C++, bao gồm kiểm tra trên dữ liệu thật `datasets/week-03/cpp/` và `datasets/week-03/python/`).
- **Quy tắc chuẩn hóa và so khớp:**
  1. Chuẩn hóa xuống dòng (`\r\n`/`\r` → `\n`), bỏ BOM (`\uFEFF`), bỏ khoảng trắng và nối dòng `\` + xuống dòng.
  2. Bỏ chú thích theo đúng ngôn ngữ (`#` cho Python; `//` kể cả nối dòng `\` và `/* ... */` cho C++) nhưng giữ nguyên ký tự nằm trong chuỗi literal (bao gồm raw string C++ `R"(...)"` và chuỗi ba dấu nháy Python `"""..."""`).
  3. Tách chuỗi token liên tiếp (hoạt động được cả trên đoạn mã cắt dở), hỗ trợ 2 chế độ `FrequencyMatchMode`:
     - `NormalizedToken` (**mặc định**): bỏ chú thích và định dạng, giữ nguyên định danh.
     - `NormalizedIdentifier` (**tùy chọn**): chuẩn hóa định danh không phải từ khóa thành `$ID`.
  4. Dùng KMP kiểm tra dãy token con liên tiếp trên từng bài nộp và dừng ngay lần khớp đầu tiên → **mỗi bài chỉ tính tối đa 1 lần** dù đoạn mã lặp nhiều lần trong cùng file. Hỗ trợ `Prepare(session, matchMode)` tạo `ClassFrequencyIndex` tiền xử lý 1 lần khi cần gọi tra cứu nhiều đoạn mã trong cùng phiên quét.
  5. **Phạm vi và trạng thái kết quả (`FrequencyQueryStatus`):** `CountForSession(sessions, scanId, assignmentId, language, snippet)` lọc chặt theo bộ ba `(ScanId, AssignmentId, Language)` để không lẫn dữ liệu giữa các phiên quét, bài tập hoặc ngôn ngữ. Trạng thái trả về phân loại rõ bằng enum: `Matched`, `NotFound`, `EmptySnippet` (đoạn rỗng / toàn khoảng trắng / chỉ comment) và `EmptySubmissions` (tập bài rỗng).
- **Ví dụ gọi trực tiếp:**

```csharp
using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Tools;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

var session = new ScanSessionContext(
    ScanId: "scan_2026_001",
    AssignmentId: "1-two-sum",
    Language: SourceLanguage.Cpp,
    TemplateCode: null,
    Submissions: [new Submission("CPP-TS-01", "int need = target - nums[i];")]);

var tool = new ClassFrequencyTool();
var index = tool.Prepare(session);
var result = index.Count("int need = target - nums[i];");
```
