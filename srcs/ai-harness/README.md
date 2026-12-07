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
