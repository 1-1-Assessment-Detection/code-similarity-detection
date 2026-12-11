# Code Similarity Detection — Nhóm 1.1

Dự án xây dựng hệ thống phát hiện mã nguồn tương đồng cho bài tập lập trình nộp một file. Hệ thống nhận bài qua HTTP API từ Nhóm 1.2 hoặc qua giao diện upload `.zip` để kiểm thử độc lập, loại bỏ code khung mẫu, phân tích mức độ tương đồng và trả kết quả cho Nhóm 1.2. Phạm vi ban đầu tập trung vào C++ và Python.

> **Trạng thái:** Cấu trúc dưới đây là **dự kiến**, dùng để thống nhất nơi lưu tài liệu, mã nguồn, dữ liệu và kết quả thực nghiệm. Các thư mục chưa được tạo chỉ vì xuất hiện trong sơ đồ. Repository hiện có tài liệu mentor tại [`docs/requirments/nhom-1.1-code-similarity-detection.md`](docs/requirments/nhom-1.1-code-similarity-detection.md), [đề bài mẫu tuần 1](docs/research/sample-problem.md), [đặc tả API quét](docs/api/API_CONTRACT.md), [JSON ví dụ](docs/api/api-scans-sample.json), giao diện React/Vite trong `srcs/frontend/` và class library `CodeSimilarity.Core` trong `srcs/backend/`; chưa có ứng dụng backend để chạy.

## Cấu trúc thư mục dự kiến

```text
code-similarity-detection/
├── docs/                         # Tài liệu dự án
│   ├── 01-requirements/          # Yêu cầu và phạm vi
│   ├── design/                   # Thiết kế hệ thống (đã tạo)
│   ├── database/                 # Thiết kế cơ sở dữ liệu (đã tạo)
│   ├── api/                      # Hợp đồng API
│   ├── 04-research/              # Nghiên cứu phương pháp
│   ├── 05-project-management/    # Quản lý công việc
│   ├── 06-testing/               # Kế hoạch và báo cáo kiểm thử
│   ├── 07-delivery/              # Tài liệu bàn giao
│   └── research/                 # Đề bài mẫu tuần 1 (đã tạo)
├── srcs/                         # Mã nguồn sản phẩm
│   ├── backend/
│   ├── frontend/
│   ├── code-analysis/
│   └── ai-harness/
├── datasets/                     # Dữ liệu và nhãn chuẩn
│   ├── week-01/
│   └── benchmark/
└── experiments/                  # Mã và kết quả thực nghiệm
    ├── week-01/
    ├── approach-a/
    ├── approach-b/
    └── approach-c/
```

### `docs/` — Tài liệu dự án

| Thư mục | Nội dung nên lưu |
| --- | --- |
| `01-requirements/` | Yêu cầu từ mentor, phạm vi MVP, tiêu chí chấp nhận và các yêu cầu đã được nhóm thống nhất. |
| `design/` | Sơ đồ kiến trúc, luồng xử lý quét và quyết định thiết kế. |
| `database/` | Mô hình dữ liệu PostgreSQL; [`schema.dbml`](docs/database/schema.dbml) xem được dạng ERD trên dbdiagram.io. |
| `api/` | Hợp đồng HTTP API với Nhóm 1.2: endpoint, xác thực, mẫu request/response, trạng thái và mã lỗi đã thống nhất. |
| `04-research/` | Tài liệu tham khảo, khảo sát Tree-sitter/Winnowing, phương án phát hiện tương đồng và lý do chọn phương pháp. |
| `research/` | Đề bài mẫu tuần 1 tại `sample-problem.md`, theo đường dẫn đã được người phụ trách yêu cầu. |
| `05-project-management/` | Kế hoạch theo tuần, phân công, mốc bàn giao, biên bản họp và tiến độ. |
| `06-testing/` | Kế hoạch kiểm thử, danh sách test case và báo cáo kiểm thử; mã test tự động đặt cùng module hoặc trong `tests/` khi cấu trúc test được chốt. |
| `07-delivery/` | Hướng dẫn demo, triển khai, bàn giao và báo cáo cuối cùng. |

`docs/04-research/` dành cho **cơ sở nghiên cứu và lựa chọn phương pháp**; dữ liệu chạy và số liệu đo đạc đặt trong `experiments/`.

### `srcs/` — Mã nguồn sản phẩm

| Thư mục | Trách nhiệm |
| --- | --- |
| `backend/` | ASP.NET Core API, tác vụ quét bất đồng bộ, xác thực, lưu trữ và tích hợp các thành phần xử lý. |
| `frontend/` | Giao diện React: upload `.zip`, xếp hạng cặp bài, so sánh song song và đồ thị nhóm tương đồng. |
| `code-analysis/` | Tiền xử lý mã nguồn, loại code khung mẫu, phân tích cú pháp/dấu vân tay và lọc cặp nghi vấn ở Lớp 1. |
| `ai-harness/` | Prompt có phiên bản, kiểm soát JSON đầu ra, công cụ tra cứu và vòng tự kiểm tra cho ca khó ở Lớp 2. |

`srcs/` chứa phần sẽ được tích hợp vào sản phẩm. Script thử nghiệm một phương pháp hoặc kết quả đo riêng của nó thuộc `experiments/`.

### `datasets/` — Dữ liệu nghiên cứu

| Thư mục | Nội dung nên lưu |
| --- | --- |
| `week-01/` | Bộ 10 bài nộp mẫu cho một đề: 5 bài độc lập, 5 bài sao chép theo 4 mức; đề bài, test case, `README.md` và `ground-truth.csv` ghi bài gốc, bài sao chép, mức độ và thay đổi. |
| `benchmark/` | Bộ dữ liệu đánh giá lớn hơn đã gắn nhãn, dùng để so sánh các phương án trên cùng đầu vào. |

Dữ liệu tại đây là **đầu vào và nhãn chuẩn**. Ghi rõ nguồn, ngôn ngữ, đề bài, cách tạo nhãn và quyền sử dụng trước khi đưa dữ liệu bên ngoài vào repository. Không đặt kết quả dự đoán hoặc số liệu đánh giá vào `datasets/`.

### `experiments/` — Thực nghiệm và kết quả

| Thư mục | Nội dung nên lưu |
| --- | --- |
| `week-01/` | Khảo sát ban đầu trên 10 bài mẫu: cách so khớp văn bản/AI trực tiếp, bảng báo đúng, báo nhầm và nguyên nhân. |
| `approach-a/` | Phương án A: chỉ dùng thuật toán so khớp cấu trúc, không dùng AI. |
| `approach-b/` | Phương án B: gửi trực tiếp từng cặp bài qua AI API (bản thô `v1`). |
| `approach-c/` | Phương án C: loại code mẫu + lọc Lớp 1 + AI Harness có công cụ tra cứu và tự kiểm tra (`v2` → `v3`). |

Mỗi thực nghiệm nên ghi phiên bản code/phương pháp, cấu hình, tập dữ liệu tham chiếu, cách chạy và kết quả: tỷ lệ phát hiện đúng theo 4 mức, tỷ lệ báo nhầm, thời gian xử lý và chi phí token/API. Tham chiếu dữ liệu từ `datasets/`; không sao chép cùng một bộ dữ liệu vào từng `approach-*`.

## Quy tắc đặt file và cập nhật cấu trúc

1. Chọn thư mục theo **mục đích của file**: tài liệu trong `docs/`, mã sản phẩm trong `srcs/`, bài nộp và ground truth trong `datasets/`, mã chạy thử cùng kết quả trong `experiments/`.
2. Đặt tên file dễ nhận biết, giữ một nguồn dữ liệu chuẩn và liên kết đến nguồn đó khi cần sử dụng ở nhiều nơi.
3. Chỉ tạo nhánh thư mục khi có nội dung thực tế; không commit thư mục trống. Khi cấu trúc được triển khai, cập nhật bảng này nếu trách nhiệm thư mục thay đổi.
4. Thư mục hiện có `docs/requirments/` là đường dẫn cũ của tài liệu mentor. Khi nhóm quyết định chuyển sang `docs/01-requirements/`, chuyển file bằng một thay đổi riêng và cập nhật mọi liên kết, đặc biệt trong `AGENTS.md` và README này.

Quy tắc làm việc cho AI Agent và quy ước kỹ thuật của nhóm nằm trong [`AGENTS.md`](AGENTS.md).

## Chạy giao diện React

Frontend hiện ở `srcs/frontend/`, dùng React 19 và Vite. Giao diện hỗ trợ light/dark theme và gọi [API nội bộ `/api/v1/web`](docs/api/WEB_API.md) của `CodeSimilarity.Api`. Menu chỉ có trang **Phiên quét** (`#/scans`): danh sách phiên, nút **Tạo phiên mới** mở form upload ZIP ngay trong trang (`#/scans/new`). Từ một phiên đã hoàn tất, **Xem kết quả** mở bảng xếp hạng cặp (`#/ranking/<scan_id>`) và **So sánh** mở trang so sánh song song (`#/compare/<scan_id>/<pair_id>`); hai trang này không nằm trên menu. Đồ thị nhóm tương đồng chưa được triển khai.

Giao diện gọi backend qua proxy của Vite dev server, proxy tự gắn header `X-API-Key` nên key không nằm trong mã chạy trên trình duyệt. Tạo `srcs/frontend/.env.local` (đã nằm trong `.gitignore`) từ [`.env.example`](srcs/frontend/.env.example):

```dotenv
CODE_SIMILARITY_API_URL=http://localhost:5193
CODE_SIMILARITY_API_KEY=<giá trị Api:Key của backend>
```

Chạy backend (mục [Chạy `CodeSimilarity.Api`](#chạy-codesimilarityapi)), rồi từ thư mục `srcs/frontend/`:

```powershell
npm install
npm run dev
```

Kiểm tra trước khi bàn giao:

```powershell
npm run build
npm test
```

## Build `CodeSimilarity.Core`

Project class library hiện ở `srcs/backend/CodeSimilarity.Core/` và dùng .NET 10. Chạy từ thư mục gốc repository:

```powershell
dotnet restore srcs/backend/CodeSimilarity.Core/CodeSimilarity.Core.csproj
dotnet build srcs/backend/CodeSimilarity.Core/CodeSimilarity.Core.csproj --no-restore
```

## Chạy `CodeSimilarity.Api`

Project ASP.NET Core Web API ở `srcs/backend/CodeSimilarity.Api/`, dùng .NET 10 và tham chiếu `CodeSimilarity.Core`. Chạy từ thư mục gốc repository:

```powershell
dotnet build srcs/backend/CodeSimilarity.Api/CodeSimilarity.Api.csproj
dotnet run --project srcs/backend/CodeSimilarity.Api --launch-profile http
```

Swagger UI chỉ bật ở môi trường Development, tại `http://localhost:5193/swagger`.

### Cấu hình kết nối PostgreSQL

API dùng Entity Framework Core với PostgreSQL và **không khởi động** nếu thiếu connection string `ConnectionStrings:DefaultConnection`. Mỗi thành viên lưu chuỗi kết nối của máy mình bằng user secrets (nằm ngoài repository, chỉ được nạp ở môi trường Development):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=code_similarity;Username=postgres;Password=<mật-khẩu>" --project srcs/backend/CodeSimilarity.Api
```

Ở môi trường khác, dùng biến môi trường `ConnectionStrings__DefaultConnection`. Không ghi mật khẩu vào `appsettings.json` hay `appsettings.Development.json`.

### Cấu hình riêng trên máy và database Neon

Ở môi trường Development, API nạp thêm `srcs/backend/CodeSimilarity.Api/appsettings.Local.json` nếu có. File này nằm trong `.gitignore`, không được đưa vào bản publish và **ghi đè user secrets**; biến môi trường và tham số dòng lệnh vẫn được ưu tiên hơn.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=<endpoint>-pooler.<region>.aws.neon.tech;Port=5432;Database=neondb;Username=<user>;Password=<mật-khẩu>;SSL Mode=VerifyFull",
    "MigrationConnection": "Host=<endpoint>.<region>.aws.neon.tech;Port=5432;Database=neondb;Username=<user>;Password=<mật-khẩu>;SSL Mode=VerifyFull"
  }
}
```

API dùng `DefaultConnection` (endpoint pooled). `MigrationConnection` (kết nối trực tiếp) chỉ để chạy migration, API không tự đọc khóa này:

```powershell
$settings = Get-Content srcs/backend/CodeSimilarity.Api/appsettings.Local.json -Raw | ConvertFrom-Json
$env:ConnectionStrings__DefaultConnection = $settings.ConnectionStrings.MigrationConnection
dotnet ef database update --project srcs/backend/CodeSimilarity.Api
Remove-Item Env:ConnectionStrings__DefaultConnection
```

Project Neon được khai báo trong [`neon.ts`](neon.ts). Sau khi `npm install`, `npm i -g neon@latest` và `neon login`, liên kết project bằng `neon link`, rồi `neon env pull` để lấy chuỗi kết nối dạng URL vào `.env.local`; chuyển các giá trị đó sang định dạng Npgsql như mẫu trên. `npm run build` ở thư mục gốc là lệnh tắt để build Web API.

### Migration và dữ liệu mẫu

`AppDbContext` ánh xạ 4 bảng `scans`, `submissions`, `pair_matches`, `ai_attempts` theo [`schema.dbml`](docs/database/schema.dbml); migration nằm ở `srcs/backend/CodeSimilarity.Api/Data/Migrations/`. Cần công cụ `dotnet-ef` bản 10 (`dotnet tool install --global dotnet-ef --version 10.*`, hoặc `dotnet tool update --global dotnet-ef --version 10.*` nếu đã cài bản cũ). Chạy từ thư mục gốc repository:

```powershell
# Tạo database (nếu chưa có) và áp dụng migration
dotnet ef database update --project srcs/backend/CodeSimilarity.Api

# Thêm dữ liệu mẫu rồi thoát (chỉ chạy ở môi trường Development, chạy lại không tạo trùng)
dotnet run --project srcs/backend/CodeSimilarity.Api --launch-profile http -- --seed
```

Dữ liệu mẫu là dữ liệu tự tạo; điểm tương đồng và giải thích AI trong đó không phải kết quả phát hiện thật. Khi đổi entity, tạo migration mới bằng `dotnet ef migrations add <Tên> --project srcs/backend/CodeSimilarity.Api --output-dir Data/Migrations` và cập nhật `schema.dbml`.

### API quét và hàng đợi

API đã triển khai `POST /api/v1/similarity/scans` và `GET /api/v1/similarity/scans/{scan_id}` theo [đặc tả đề xuất](docs/api/API_CONTRACT.md). Cả hai yêu cầu header `X-API-Key` khớp cấu hình `Api:Key`; API **không khởi động** nếu thiếu khóa này. Đặt khóa trong `appsettings.Local.json` (`"Api": { "Key": "<khóa>" }`), user secrets hoặc biến môi trường `Api__Key`. Trong Swagger UI, nhập khóa ở nút **Authorize**.

`POST` lưu phiên quét với trạng thái `queued`, đưa vào hàng đợi trong bộ nhớ (`Scanning/ScanQueue.cs`) và trả `202`. Một worker nền (`Scanning/ScanWorker.cs`) xử lý lần lượt từng phiên theo thứ tự vào trước, ra trước. Khi khởi động lại, các phiên còn `queued`/`processing` được nạp lại theo `created_at`. Chỉ chạy **một** instance API trên mỗi database.

Hành vi hiện tại ở các điểm hợp đồng chưa chốt:

- Mới chạy bộ lọc Lớp 1; `ai_explanation`, `risk_level` và `report_url` trả `null`.
- `results` chỉ gồm bài có ít nhất một cặp điểm lớn hơn 0; hòa điểm cao nhất thì chọn `submission_id` đối chiếu nhỏ hơn theo thứ tự ký tự.
- Phiên lỗi trả `200` với `status: "failed"`; lý do lỗi chỉ lưu trong database.
- `template_code` được phép bỏ trống; `language` nhận `python` hoặc `cpp`; chưa giới hạn số bài ngoài giới hạn dung lượng request mặc định của ASP.NET Core.

### Quan sát hàng đợi

Chạy API với độ trễ giả lập (chỉ có tác dụng ở môi trường Development):

```powershell
dotnet run --project srcs/backend/CodeSimilarity.Api --launch-profile http -- --Scanning:DemoDelaySeconds=8
```

Ở terminal thứ hai, gửi vài phiên quét liên tiếp rồi theo dõi trạng thái:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/demo-queue.ps1
```

Log của API có tiền tố `[QUEUE]` cho các bước enqueued, started và done. `GET` trả `processing` cho cả phiên đang chờ lẫn đang chạy. Script ghi dữ liệu thật (`assignment_id = DEMO_QUEUE`) vào database mà API đang dùng.

### Kiểm thử tự động của API

```powershell
dotnet test tests/CodeSimilarity.Api.Tests
```

Các test này không cần PostgreSQL.

### Kiểm thử và thực nghiệm bộ lọc Lớp 1

Chạy từ thư mục gốc repository với .NET 10 SDK.

```powershell
$project = 'experiments/week-02/layer-1/Layer1Experiment/Layer1Experiment.csproj'
dotnet restore $project
dotnet build $project --no-restore
dotnet run --project $project --no-build -- --check
dotnet run --project $project --no-build -- --run datasets experiments/week-02/layer-1/results
```

`--check` chạy các ca kiểm tra hành vi. `--run` đọc bộ dữ liệu mẫu và ghi `sample-output.json` cùng `benchmark-results.json` vào thư mục kết quả. Xem [báo cáo Issue #22](docs/preprocessing/issue-22-layer-1-report.md) để đọc cách tích hợp và diễn giải kết quả.

## Khung AI Harness tuần 3

Xem [phân công và đề xuất quy ước dùng chung](srcs/ai-harness/README.md). Chạy từ thư mục gốc repository:

```powershell
dotnet build srcs/ai-harness/CodeSimilarity.AiHarness.csproj
dotnet test tests/CodeSimilarity.AiHarness.Tests/CodeSimilarity.AiHarness.Tests.csproj
```

## GitHub Actions

Workflow [`issue-closed.yml`](.github/workflows/issue-closed.yml) chạy khi GitHub phát sự kiện `issues.closed`, gồm đóng thủ công, đóng với lý do "not planned" và Issue được PR merge đóng tự động. Mỗi lần chạy ghi số Issue và lý do đóng vào phần tóm tắt của workflow; hiện chưa có tác vụ nghiệp vụ khác được quy định. Workflow cần có trên nhánh mặc định để nhận sự kiện này.

Thay đổi nhãn, bình luận hoặc chỉ thay đổi trường Status trong GitHub Projects không phải là trigger của workflow. Nếu thao tác chọn Status thực sự đóng Issue, GitHub cũng phát `issues.closed`, nên workflow vẫn chạy cho thao tác đó.
