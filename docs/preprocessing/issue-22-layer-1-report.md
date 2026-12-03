# Báo cáo kỹ thuật bộ lọc Lớp 1 — Issue #21 và #22

## 1. Bối cảnh và phạm vi

Issue #21 che phần mã khung do đề bài cung cấp và giữ tọa độ nguồn. Issue #22 dùng kết quả đó để so sánh các bài cùng một đề, trả điểm 0–100 và vùng mã tương đồng trên cả hai bài. Mã triển khai nằm trong `CodeSimilarity.Core` và có thể được backend gọi trực tiếp. Hai bước nằm trong pipeline quét theo thiết kế của nhóm. [Issue #21](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/21) · [Kết quả chạy của #21](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/21#issuecomment-7339222620) · [Issue #22](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/22) · [HLD](../design/high-level-design/so-do-hld.png) · [LLD](../design/low-level-design/so-do-lld.png)

| Yêu cầu #22 | Bằng chứng trong bản bàn giao |
| --- | --- |
| Phân tích và chuẩn hóa Python và C++ bằng Tree-sitter | Hai grammar được gọi từ [`TreeSitterParser`](../../srcs/backend/CodeSimilarity.Core/Parsing/TreeSitterParser.cs). Ca đổi tên và định dạng Python/C++ chạy qua bộ kiểm tra. |
| Loại mã khung trước khi tính điểm | [`WinnowingDetector`](../../srcs/backend/CodeSimilarity.Core/Similarity/WinnowingDetector.cs) dùng vùng từ `TemplateFilter.Filter` và từ cây cú pháp. Ca kiểm tra bao gồm khung lặp, f-string Python, constructor C++, macro và các nhánh tiền xử lý C++. |
| Giữ mã nguồn và tọa độ gốc | SHA-256 của 41 tệp `.py` và `.cpp` trong `datasets/` khớp trước và sau thực nghiệm. Ca kiểm tra tọa độ bao gồm CRLF, Unicode UTF-16, hàm đổi tên và bài có thêm comment đầu tệp. |
| Tạo fingerprint bằng Winnowing | [`Winnowing.Create`](../../srcs/backend/CodeSimilarity.Core/Fingerprinting/Winnowing.cs) tạo k-gram, băm cuộn và chọn vị trí hash nhỏ nhất trong cửa sổ. |
| Nhận diện chép nguyên bản, đổi định dạng, đổi tên | Bộ kiểm tra có cặp nguyên bản, đổi comment và xuống dòng, đổi tên biến trong ví dụ #22 và đổi tên hàm trong Python và C++. |
| Một kết quả cho mỗi cặp, kèm điểm và vùng ở hai phía | [`PairMatcher`](../../srcs/backend/CodeSimilarity.Core/Similarity/PairMatcher.cs), bộ kiểm tra thứ tự cặp và [JSON mẫu thực tế](../../experiments/week-02/layer-1/results/sample-output.json). |
| Gọi trực tiếp từ backend | [`ISimilarityDetector.Detect`](../../srcs/backend/CodeSimilarity.Core/Similarity/SimilarityModels.cs) nằm trong class library `CodeSimilarity.Core`. Project thực nghiệm đã build và chạy bằng cách tham chiếu thư viện này. |
| Chạy dữ liệu có sẵn và phân tích kết quả | [JSON thực nghiệm](../../experiments/week-02/layer-1/results/benchmark-results.json), [ảnh từ đầu ra lần chạy](../../experiments/week-02/layer-1/results/run-evidence.png) và mục 7. Ảnh được lưu local để người phụ trách review trước khi đăng. |

## 2. Luồng xử lý

```mermaid
flowchart TD
    A["Ngôn ngữ, templateCode và danh sách bài nộp"] --> B["Kiểm tra và sắp xếp theo submissionId"]
    B --> C["#21 TemplateFilter xác định IgnoredRegions"]
    B --> D["Tree-sitter phân tích khung và mã nguồn gốc"]
    C --> K["Gộp vùng của #21 và vùng khung khớp theo cây"]
    D --> K
    K --> E["Chuẩn hóa token và bỏ mọi token giao vùng che"]
    E --> F["Winnowing tạo fingerprint theo từng đoạn"]
    F --> G["Duyệt mỗi cặp riêng biệt đúng một lần"]
    G --> H["Kiểm tra token và mở rộng vùng trùng"]
    H --> I["Tính điểm và đổi offset về dòng/cột hai bài"]
    I --> J["Danh sách PairMatch"]
```

1. `ISimilarityDetector.Detect` nhận `SourceLanguage.Python` hoặc `SourceLanguage.Cpp`, một `templateCode` dùng chung và danh sách `Submission(SubmissionId, SourceCode)` cùng đề. Chuỗi khung rỗng hợp lệ khi đề không có khung. Ngôn ngữ ngoài phạm vi, đối số `null`, ID trắng và ID trùng bị từ chối bằng exception. Mã nguồn rỗng hợp lệ. Danh sách có ít hơn hai bài trả ngay danh sách kết quả rỗng.
2. `ReadTemplateSyntax` phân tích template một lần cho mỗi lượt quét. Với từng bài, `Prepare` lấy `IgnoredRegions` từ #21, phân tích mã gốc và bổ sung vùng khớp theo cây khi cả hai cây hợp lệ. Sau đó nó bỏ token giao vùng che, chuẩn hóa và lập chỉ mục fingerprint. Mỗi bài chỉ được chuẩn bị một lần.
3. Hai vòng lặp lấy `i < j` trên danh sách sắp theo ID bằng `StringComparer.Ordinal`. Với `N` bài hợp lệ có `N(N − 1)/2` kết quả, kể cả các cặp có điểm 0. Thứ tự A/B dùng để đọc kết quả và đối chiếu tọa độ.
4. Mỗi `PairMatch` có `SubmissionIdA`, `SubmissionIdB`, `SimilarityScore` và `MatchedRegions`. Mỗi vùng có `SubmissionA` và `SubmissionB` với `FromLine`, `FromColumn`, `ToLine`, `ToColumn`. Dòng và cột đếm từ 1, cột tính theo đơn vị UTF-16 và điểm kết thúc nằm ngay sau phần mã được đánh dấu.

## 3. Issue #21 chuẩn bị dữ liệu như thế nào

`TemplateFilter.Filter(sourceCode, templateCode, language)` đọc token và tổ chức các khai báo hoặc câu lệnh theo phạm vi. Trong hai phạm vi tương ứng, một đơn vị phải xuất hiện đúng một lần ở cả khung và bài nộp để được che. Nếu đơn vị mở một thân khối, bộ lọc tiếp tục đối chiếu bên trong và kiểm tra dấu đóng khối C++ tương ứng. Trong `FilteredCode`, ký tự thuộc vùng được thay bằng khoảng trắng. Ký tự xuống dòng được giữ, kể cả CRLF. Chuỗi bên gọi truyền vào không bị sửa. Xem mô tả và ví dụ đầy đủ cho 5 đề trong [tài liệu Issue #21](template-filter.md).

| Trường từ #21 | Cách dùng tại điểm nối |
| --- | --- |
| `FilteredCode` | Dùng để xem văn bản sau che. Lớp 1 lấy cây cú pháp từ mã gốc để giữ các dòng `class`, `def` hoặc ngoặc khối mà grammar cần. |
| `IgnoredRegions` | Cung cấp các vùng che nhận được từ #21. `SourceText` đổi vùng sang offset UTF-16 trước khi gộp với vùng nhận diện từ cây. Token giao vùng che bị bỏ và đóng đoạn fingerprint tại biên che. |
| `OriginalLineCount`, `FilteredLineCount` | Bộ thực nghiệm đối chiếu trước và sau khi lọc. Tọa độ Lớp 1 được tính từ bảng vị trí dòng của bài gốc. |

`TemplateSyntax.Read` biểu diễn các khai báo và câu lệnh từ cây thành các đơn vị cú pháp của Lớp 1. Với khai báo có thân, nó giữ riêng chữ ký, thân và phần đóng để một chữ ký chung vẫn bị che khi bài nộp thêm lời giải vào thân. `TemplateSyntax.FindMatchingSpans` ghép các nhánh tiền xử lý C++ theo chỉ thị và điều kiện của từng nhánh. Các đơn vị không có thân được bỏ hết nếu trùng khóa và có cùng số lần xuất hiện trong phạm vi tương ứng. Bài giống toàn bộ template được chuyển thành dãy token rỗng trước khi đối chiếu phạm vi. Lớp 1 lấy kết quả #21 qua hàm công khai `TemplateFilter.Filter` rồi gộp với các offset khớp từ cây trước khi tạo token. [TemplateSyntax.cs](../../srcs/backend/CodeSimilarity.Core/Parsing/TemplateSyntax.cs)

Ví dụ ở [Two Sum Python](../../datasets/code_templates/source_code/1-two-sum.py), [khung](../../datasets/code_templates/templates/1-two-sum.py) che khai báo lớp và chữ ký phương thức ở dòng 1–2. Dòng `pass` của khung không hiện diện trong bài thật. Token so sánh bắt đầu tại `index_by_value` ở dòng 3 cột 9. Khi đối chiếu bài thật với bản chèn một comment đầu file, vùng trong JSON chạy từ `(3, 9)` đến `(11, 18)` ở bài gốc và từ `(4, 9)` đến `(12, 18)` ở bản có comment, với điểm `100`. Khi đối chiếu từng bài đó với bài chỉ chứa khung, không có vùng tương đồng và điểm là `0`.

## 4. Phân tích, fingerprint và so khớp

### 4.1 Tree-sitter và chuẩn hóa

- `TreeSitter.DotNet` **1.3.0** cung cấp binding .NET Standard 2.0 và các thư viện native của Tree-sitter, Python, C++. Gói dùng giấy phép MIT và không có dependency NuGet bắc cầu. Chọn một gói vì Issue #22 yêu cầu Tree-sitter cho cả hai grammar và `CodeSimilarity.Core` cần chạy trực tiếp từ .NET. Lần chạy được xác minh trên Windows x64. [Gói NuGet](https://www.nuget.org/packages/TreeSitter.DotNet/1.3.0) · [Mã nguồn và danh sách nền tảng](https://github.com/mariusgreuel/tree-sitter-dotnet-bindings)
- `CodeNormalizer` đi qua cây cú pháp theo thứ tự nguồn bằng cursor. Token mang loại node, nội dung chuẩn hóa và khoảng offset gốc. Bình luận, ký tự nối dòng và node thiếu từ phục hồi cú pháp bị bỏ. Khi parser phục hồi được cây, các token con có ký tự thật vẫn được xem xét. Chuỗi và ký tự được giữ nguyên như đơn vị literal để nội dung bên trong không bị chuẩn hóa như identifier.
- Tên biến, tên hàm và các loại identifier tương ứng trong grammar được thay bằng loại node. Từ khóa, toán tử và literal giữ nội dung. Với Python, token tại điểm đổi độ sâu `block` giữ thêm độ chênh độ sâu. Với C++, các dấu ngoặc khối vẫn xuất hiện trong token nếu ở ngoài vùng khung. Hai đoạn `total += i` và `result += x` vì thế có cùng hình dạng `identifier` + `+=` + `identifier` khi ngữ cảnh khối tương ứng.
- `SourceText` lập bảng offset đầu dòng, nhận LF, CRLF và CR. Tree-sitter dùng đầu vào UTF-16LE qua binding. Với CR đứng riêng, chuỗi dùng riêng cho parser được thay bằng LF có cùng độ dài. Offset từ binding vẫn trỏ vào cùng vị trí trong mã gốc, bao gồm khi dòng chứa ký tự Unicode chiếm hai đơn vị UTF-16.

### 4.2 Winnowing

Mỗi đoạn token giữa hai vùng che có một dãy độc lập. Một k-gram gồm `k = 5` token kế tiếp. Mỗi token băm bằng FNV-1a 64 bit trên các byte UTF-16, sau đó hash k-gram được tính bằng băm đa thức với cơ số `1_000_003` và số học modulo `2^64`. Băm cuộn trừ phần đóng góp của token rời cửa sổ rồi thêm token mới, nên mỗi lần dịch k-gram chỉ cần một lượng thao tác cố định.

Trên dãy hash k-gram, cửa sổ `w = 4` chọn hash nhỏ nhất. Khi bằng nhau, lấy vị trí phải nhất. Hai cửa sổ liên tiếp chọn cùng vị trí chỉ lưu một fingerprint. Hàng đợi đơn điệu giữ các ứng viên cực tiểu. Đoạn dưới 5 token dùng một gram có độ dài bằng đoạn. Dãy ngắn hơn 4 hash dùng cửa sổ bằng số hash đang có. Với cấu hình đầy đủ, đoạn trùng liên tục từ `k + w − 1 = 8` token tạo được cửa sổ chung trong cùng một đoạn không bị che. Một đoạn ngắn hơn có thể được tìm thấy, tùy vị trí và các cửa sổ xung quanh. [Schleimer, Wilkerson và Aiken, Winnowing (2003)](https://sschleimer.warwick.ac.uk/Maths/winnowing.pdf)

### 4.3 Từ dấu vân tay đến điểm và vùng mã

1. `PairMatcher` tra hash và độ dài gram trong chỉ mục của bài B. Với mỗi ứng viên, so lại từng token chuẩn hóa. Bước này ngăn va chạm hash tạo kết quả trùng.
2. Từ gram đã khớp, mở rộng trái và phải khi token còn giống nhau và vẫn nằm trong đoạn của mỗi bài. Những fingerprint đã nằm trong khoảng mở rộng trên cùng đường chéo căn chỉnh được bỏ qua. Các vùng có thể xuất hiện theo thứ tự khác nhau giữa bài A và bài B.
3. Ưu tiên khoảng dài hơn rồi đến vị trí A và B. Mỗi token chỉ tham gia một vùng được chọn. Với phần khoảng còn trống sau khi chọn vùng dài hơn, chỉ giữ phần liên tục còn ít nhất `k` token, hoặc đủ toàn bộ khoảng nếu khoảng gốc ngắn hơn `k`.
4. Lấy offset đầu của token thứ nhất và offset kết thúc của token cuối, rồi đổi thành dòng/cột gốc. Bình luận hoặc khoảng trắng giữa các token có thể nằm trong vùng hiển thị. Vùng che khiến dãy bị tách, vì vậy một vùng kết quả không đi xuyên qua phần khung đã nhận diện.

Với `M` token được ghép ở **mỗi** bên và `A`, `B` là tổng số token sau lọc ở hai bài, điểm bằng `200 × M / (A + B)`. Hai bài trống hoặc chỉ còn khung có điểm `0`. Khi mọi token hai phía đều khớp, điểm là `100`. `k`, `w`, cách chọn vùng ưu tiên dài và công thức độ phủ đối xứng là các quyết định triển khai của #22. Module trả mọi điểm và không áp dụng ngưỡng nghiệp vụ.

Chuẩn hóa và tạo fingerprint duyệt dữ liệu tuyến tính theo số node và token, chưa tính chi phí phân tích cú pháp của grammar và độ dài văn bản cần băm. Số cặp tăng theo bình phương số bài. Với mỗi cặp, thời gian phụ thuộc vào số fingerprint trùng, số token mở rộng và số vùng cần sắp xếp. Mã lặp nhiều có thể tạo nhiều ứng viên cùng hash. Khung đổi nội dung hoặc có số lần xuất hiện khác nhau trong cùng phạm vi có thể còn trong token. Khi cây cú pháp báo lỗi, phạm vi che dựa trên các vùng `TemplateFilter.Filter` nhận diện được. Cặp bài độc lập có thể đạt điểm cao khi dùng cùng cấu trúc. Điểm hỗ trợ tìm cặp cần xem xét và không kết luận chiều sao chép.

## 5. Bản đồ mã nguồn

| Tệp hoặc thành phần | Trách nhiệm và điểm review |
| --- | --- |
| [`Preprocessing/TemplateFilter.cs`](../../srcs/backend/CodeSimilarity.Core/Preprocessing/TemplateFilter.cs) | `Filter`, `FindMatches`, `Mask` của #21. Đọc quy ước `IgnoredRegion` trước khi review tọa độ. |
| [`Parsing/TreeSitterParser.cs`](../../srcs/backend/CodeSimilarity.Core/Parsing/TreeSitterParser.cs) và [`Parsing/SourceText.cs`](../../srcs/backend/CodeSimilarity.Core/Parsing/SourceText.cs) | Chọn grammar, quản lý vòng đời parser, lập bản đồ offset và dòng/cột. |
| [`Parsing/TemplateSyntax.cs`](../../srcs/backend/CodeSimilarity.Core/Parsing/TemplateSyntax.cs) | Dựng đơn vị cú pháp và đối chiếu chúng theo phạm vi để bổ sung vùng khung cho Lớp 1. |
| [`Normalization/CodeNormalizer.cs`](../../srcs/backend/CodeSimilarity.Core/Normalization/CodeNormalizer.cs) | `Normalize` bỏ token khung, giữ đoạn độc lập và gắn thông tin cấu trúc vào giá trị dùng so sánh. |
| [`Fingerprinting/Winnowing.cs`](../../srcs/backend/CodeSimilarity.Core/Fingerprinting/Winnowing.cs) | `Create`, `HashGrams`, `HashToken` và quy tắc chọn cực tiểu. |
| [`Similarity/SimilarityModels.cs`](../../srcs/backend/CodeSimilarity.Core/Similarity/SimilarityModels.cs) và [`Similarity/WinnowingDetector.cs`](../../srcs/backend/CodeSimilarity.Core/Similarity/WinnowingDetector.cs) | Kiểu dữ liệu của Core, điểm gọi backend, kiểm tra đầu vào và duyệt cặp. |
| [`Similarity/PairMatcher.cs`](../../srcs/backend/CodeSimilarity.Core/Similarity/PairMatcher.cs) | Xác minh hash, mở rộng khoảng, chọn vùng không đếm trùng và tính điểm. |
| [`Checks.cs`](../../experiments/week-02/layer-1/Layer1Experiment/Checks.cs) và [`Experiment.cs`](../../experiments/week-02/layer-1/Layer1Experiment/Experiment.cs) | Các ca kiểm tra xác định và chương trình đọc mẫu, xuất JSON, đối chiếu ground truth. |

## 6. Cách gọi và đọc kết quả

Thêm tham chiếu project `CodeSimilarity.Core` và gọi detector với các bài của một đề. Ví dụ dưới đây dùng đúng cặp Python minh họa trong Issue #22 và khung `def solve()`.

```csharp
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

const string template = "def solve():\n    pass\n";
var submissions = new Submission[]
{
    new("submission_001", "def solve():\n    total = 0\n    for i in range(10):\n        total += i\n    print(total)\n"),
    new("submission_002", "def solve():\n    result = 0\n    for x in range(10):\n        result += x\n    print(result)\n")
};

ISimilarityDetector detector = new WinnowingDetector();
IReadOnlyList<PairMatch> pairs = detector.Detect(SourceLanguage.Python, template, submissions);
```

Bài mẫu trả một cặp điểm `100`. Vùng A bắt đầu ở `total = 0` tại dòng 2 cột 5 và kết thúc ngay sau `print(total)` tại dòng 5 cột 17. Vùng B bắt đầu tại dòng 2 cột 5 và kết thúc tại dòng 5 cột 18 vì `result` dài hơn `total`. [sample-output.json](../../experiments/week-02/layer-1/results/sample-output.json) là output của lệnh chạy bên dưới. Khi tô sáng, dùng từng vùng trên đúng `SubmissionId` và tôn trọng cột kết thúc loại trừ. Điểm gọi này phục vụ tầng Core. Định dạng trao đổi HTTP do [API Contract](../api/API_CONTRACT.md) quy định.

## 7. Kiểm thử và kết quả thực nghiệm

Chạy từ thư mục gốc repo trên nền tảng có native assets của gói. Chuẩn bị SDK hỗ trợ `net8.0` và .NET 8 Runtime.

```powershell
$core = 'srcs/backend/CodeSimilarity.Core/CodeSimilarity.Core.csproj'
$project = 'experiments/week-02/layer-1/Layer1Experiment/Layer1Experiment.csproj'
dotnet restore $project
dotnet build $project --no-restore
dotnet run --project $project --no-build -- --check
dotnet run --project $project --no-build -- --run datasets experiments/week-02/layer-1/results
dotnet list $core package --vulnerable --include-transitive --no-restore
```

Build đạt 0 lỗi và 0 cảnh báo. `--check` đạt **21/21**, gồm ví dụ chính thức, đổi tên hàm và biến, comment, CR/LF/CRLF, UTF-16, bài chỉ có khung, khung lặp, f-string Python, chỉ thị tiền xử lý và constructor C++, code rỗng hoặc lỗi cú pháp, lặp đoạn, đảo hàm, cặp duy nhất và đối số không hợp lệ. Kiểm tra định dạng C# và `git diff --check` đạt trên phần thay đổi. Kiểm tra độc lập JSON xác nhận đủ 120 cặp thực nghiệm, vùng nằm trong biên của mã gốc và các vùng không chồng nhau trên cùng một bài. Hai JSON giữ cùng SHA-256 khi chạy lại. NuGet không báo gói có lỗ hổng từ các nguồn đã truy vấn trong lần kiểm tra. Bản chạy được xác minh với SDK 10.0.403 và .NET Runtime 8.0.34 trên Windows x64.

| Dữ liệu | Đầu vào và cách đối chiếu | Kết quả |
| --- | --- | --- |
| [Count Primes tuần 1, Python](../../datasets/week-01/README.md) | 10 bài, 45 cặp, dùng [`ground-truth.csv`](../../datasets/week-01/ground-truth.csv) từ Issue #2. Ngưỡng `60%` chỉ dùng trong thực nghiệm này. 40 cặp ngoài 5 cặp có nhãn sao chép được tính âm theo quy ước khảo sát #3. | 5 phát hiện đúng, 40 loại đúng, 0 báo nhầm, 0 bỏ sót. |
| [Count Primes tuần 1, C++](../../datasets/week-01/cpp) | 10 bài, 45 cặp. Bộ C++ chưa có ground truth trong repo. | Có đủ điểm và tọa độ. Ví dụ `DoiTenBien` / `DoiVongLap` đạt `88,04%` và `DoiTenBien` / `Nguyen ban` đạt `75,51%`. Chưa tính tỷ lệ phát hiện hay báo nhầm cho bộ này. |
| [Code khung của 5 đề #21](../../datasets/code_templates) | 5 đề × 2 ngôn ngữ. Mỗi ca chạy cặp bài gốc, bản thêm comment và bản chỉ có khung trên đúng template của đề. | **10/10** ca đạt. Mỗi bản có thêm comment giữ điểm `100`, vùng dịch đúng 1 dòng, và cặp có bản chỉ chứa khung có điểm `0`. |

Trường `disposition` trong JSON và kết quả trên console dùng cùng tên với [thực nghiệm so khớp văn bản](../../experiments/week-01/text-based/README.md). **Phát hiện đúng** là cặp có nhãn sao chép và đạt ngưỡng. **Báo nhầm** là cặp không có nhãn sao chép nhưng đạt ngưỡng. **Bỏ sót** là cặp có nhãn sao chép nhưng dưới ngưỡng. **Loại đúng** là cặp không có nhãn sao chép và dưới ngưỡng.

| Mức | Cặp Python có nhãn | Điểm | Phát hiện tại 60% |
| --- | --- | ---: | --- |
| 1 | `COPY-01` / `ORIG-01` | 100,00% | 1/1 |
| 2 | `COPY-02` / `ORIG-02` | 100,00% | 1/1 |
| 3 | `COPY-03` / `ORIG-03` | 81,07% | 2/2 cho mức 3 |
| 3 | `COPY-04` / `ORIG-04` | 83,98% | 2/2 cho mức 3 |
| 4 | `COPY-05` / `ORIG-05` | 67,72% | 1/1 |

Nếu hạ ngưỡng minh họa xuống `40%`, vẫn phát hiện 5 cặp có nhãn nhưng xuất hiện 6 cặp báo nhầm. Ví dụ `ORIG-01` và `ORIG-05` là hai bài độc lập cùng họ sàng Eratosthenes, có điểm `45,45%`. Nếu nâng đến `80%`, phát hiện 4 cặp và bỏ sót `COPY-05` / `ORIG-05` ở mức 4. Các số này được đối chiếu từ điểm đã lưu, chưa đủ để chọn ngưỡng dùng cho hệ thống. Thời gian đo một lần từ lúc gọi `Detect` đến lúc có kết quả, cùng dòng thời gian cho 10 ca khung, được giữ trong [ảnh lần chạy](../../experiments/week-02/layer-1/results/run-evidence.png). Lớp 1 không gọi AI API.

### Đối chiếu với bộ Python tuần 2 trên `origin/main`

Bản hợp nhất tạm với `origin/main` tại `4fd7cce` build thành công và đạt 17/17 kiểm tra. Để chạy bộ mở rộng, ghép 10 bài tuần 2 và 5 dòng nhãn tương ứng vào bản sao dữ liệu tuần 1, rồi truyền thư mục dữ liệu đó cho cùng runner. Bộ 20 bài có 190 cặp và 10 cặp gắn nhãn sao chép. [Dữ liệu tuần 2 tại `4fd7cce`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/tree/4fd7cce61ce6ec47d97a44fd3f8b420753e5b87c/datasets/week-02)

| Ngưỡng minh họa | Phát hiện đúng | Loại đúng | Báo nhầm | Bỏ sót |
| --- | ---: | ---: | ---: | ---: |
| 40% | 10 | 139 | 41 | 0 |
| 60% | 10 | 180 | 0 | 0 |
| 80% | 6 | 180 | 0 | 4 |

Ở 40%, cặp độc lập `ORIG-06` / `ORIG-09` đạt 57,14% và bị báo nhầm. Ở 80%, bốn cặp bị bỏ sót là `COPY-05` / `ORIG-05`, `COPY-08` / `ORIG-08`, `COPY-09` / `ORIG-09` và `COPY-10` / `ORIG-10`. File `benchmark-results.json` của nhánh lưu bộ tuần 1 và các ca khung để có thể chạy lại trực tiếp từ checkout này.

## 8. Review và bàn giao

- Bắt đầu tại `WinnowingDetector.Detect`. Kiểm tra `Prepare` dùng đúng template/ngôn ngữ và chỉ chuẩn bị mỗi bài một lần.
- Dùng ví dụ Two Sum để đối chiếu vùng của `TemplateFilter` với hai phía trong `benchmark-results.json`. Kiểm tra cột cuối loại trừ và đường biên giữa các vùng che.
- So `PairMatcher.Compare` với công thức điểm và kiểm tra cặp lặp token. Dùng bảng mức 1–4 để phân biệt kiểm tra hồi quy xác định với kết quả thực nghiệm trên bộ dữ liệu nhỏ.
- Khi chạy lại, `--run` ghi lại hai tệp JSON. Có thể truyền một thư mục đầu ra khác để so sánh với kết quả bàn giao. Giữ `run-evidence.png` cùng tệp JSON mẫu nếu cần đính kèm kết quả đã review vào Issue #22.
