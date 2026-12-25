# DevOps / Runbook — Triển khai, theo dõi và phục hồi

**Mốc đối chiếu:** `main@ce87dc5`, 15/12/2026. API chạy ASP.NET Core .NET 10, EF Core/Npgsql và PostgreSQL. Frontend dùng React, TypeScript và Vite. Repo có cấu hình chạy local. Staging, production, pipeline CI/CD, cảnh báo và quy trình rollback bên dưới là phương án bàn giao đề xuất. Chưa có manifest, workflow triển khai hay bằng chứng phục hồi production trong bản đối chiếu.

## Môi trường và đường dữ liệu

```mermaid
flowchart TD
  C["Commit đã duyệt"] --> CI["CI build và kiểm thử"]
  D["Dev: React + Vite và API local"] --> DD["PostgreSQL phát triển"]
  CI --> S["Staging: web + proxy và API"]
  S --> SD["PostgreSQL staging, dữ liệu mẫu"]
  S --> U{"Smoke test và UAT đạt?"}
  U -->|Chưa| C
  U -->|Đạt| P["Prod: cùng artifact đã duyệt"]
  P --> PD["PostgreSQL production, sao lưu riêng"]
  I["Dịch vụ Nhóm 1.2"] -->|HTTPS và khóa theo môi trường| P
```

| Môi trường | Thành phần và mục đích | Điều kiện đưa vào sử dụng |
|---|---|---|
| Dev | Vite proxy `/api` đến API, mặc định HTTP localhost:5164. Swagger/OpenAPI bật khi Development. DB thử riêng | Có schema đúng, khóa proxy khớp khóa API, quét được ZIP mẫu |
| Staging đề xuất | Web tĩnh + reverse proxy phía server, API và DB tách biệt. Nhóm 1.2 dùng endpoint/key staging riêng | Chạy ZIP, lỗi 401, kiểm tra phân quyền theo phạm vi áp dụng, POST JSON và chờ kết thúc, mở report_url |
| Prod đề xuất | Cùng artifact đã kiểm thử, TLS tại cổng vào, secret riêng, DB riêng của Nhóm 1.1, bản sao lưu được bảo vệ | Có người trực, quyền truy cập phù hợp dữ liệu sinh viên, version schema, bản phát hành trước và kết quả thử phục hồi |

## Khởi chạy Dev

1. Chuẩn bị .NET 10 SDK, Node/npm và PostgreSQL. Checkout đúng commit. Cấp một database phát triển có schema đã rà soát: các bảng `scans, submissions, pair_matches, ai_attempts` cùng các enum PostgreSQL. Repo chưa có bộ migration/DDL được version hóa để dựng mới. Đợt QA đã gặp enum trùng tên khi tạo schema tự động. Xem [chi tiết môi trường thử](07-qa-uat.md).
2. Cấp cấu hình server `ConnectionStrings:DefaultConnection` và `CSD-API-KEY:Key` qua kho bí mật hoặc file local nằm ngoài Git. API đọc thêm `appsettings.json` và `appsettings.{Environment}.json` từ thư mục cha của project API. Kiểm tra giá trị hiệu lực khi có nhiều nguồn cấu hình. File dùng chung trong repo chỉ có cấu hình log/host.
3. Tại gốc repo, chạy API bằng project cụ thể. Solution hiện tham chiếu thêm hai project Console/ConsoleTest thiếu trong checkout này.

```bash
dotnet restore src/backend/CodeSimilarity.Api/CodeSimilarity.Api.csproj
dotnet build src/backend/CodeSimilarity.Api/CodeSimilarity.Api.csproj --no-restore
dotnet run --project src/backend/CodeSimilarity.Api --launch-profile http
```

4. Trong terminal khác, vào `src/frontend`, sao chép `.env.example` thành `.env` khi chưa có file local. Đặt `BACKEND_URL=http://localhost:5164` và `CSD_API_KEY` đúng với API. Hai biến này được dùng bởi dev proxy. Đưa web tĩnh lên một host cần reverse proxy/BFF phía server để thay vai trò này.

```bash
cd src/frontend
npm ci
npm run lint
npm run build
npm run dev
```

5. Mở URL Vite in ra terminal. ZIP kiểm tra nên có một template và hai bài cùng ngôn ngữ. Chọn ZIP → Bắt đầu quét → mở một cặp → đối chiếu đoạn tô. Từ server, có thể xác minh DB lẫn API bằng truy vấn chỉ đọc dưới đây. Nạp `CSD_API_KEY` vào môi trường shell riêng trước khi chạy.

```bash
curl --fail-with-body --silent --show-error \
  -H "X-API-Key: $CSD_API_KEY" \
  'http://localhost:5164/api/v1/similarity/analyze?page=1&page_size=1'
```

**Kỳ vọng:** HTTP 200 và JSON có `items`, kể cả khi DB chưa có phiên. Gửi cùng GET không có header phải nhận 401. Log khởi động có kiểm tra kết nối DB, nhưng API vẫn có thể lắng nghe sau khi kiểm tra DB thất bại.

## CI/CD đề xuất

| Bước | Hành động | Bằng chứng / điều kiện qua |
|---|---|---|
| Pull request | Frontend chạy npm ci, lint, build. Backend restore/build project API. Chạy bộ test đã có và smoke HTTP với PostgreSQL tạm có schema version hóa | Log theo commit, kết quả ca ZIP/JSON, không dùng khóa thật hay dữ liệu sinh viên |
| Đóng gói | Lưu `src/frontend/dist` và kết quả `dotnet publish src/backend/CodeSimilarity.Api/CodeSimilarity.Api.csproj -c Release -o out/api`. Gắn SHA/version, lưu checksum và danh mục cấu hình yêu cầu | Có thể lấy lại đúng artifact của cả FE/BE và version schema |
| Staging | Áp migration đã rà soát vào DB staging. Triển khai artifact, cấu hình proxy, chạy smoke và UAT trong [bảng QA](07-qa-uat.md) | Không phát hành luồng tích hợp khi phiên JSON còn kẹt hoặc deep link chưa hoạt động |
| Production | Người phụ trách duyệt bản đã chạy staging. Kiểm tra bản sao lưu, tương thích schema và dung lượng. Triển khai đúng artifact, chuyển lưu lượng có kiểm soát | Ghi giờ, người thực hiện, phiên bản cũ/mới, tỷ lệ 5xx, độ trễ và mã phiên smoke |
| Sau phát hành | Kiểm tra truy vấn đọc, ZIP nhỏ, quyền truy cập. Khi worker sẵn sàng, thêm một phiên API đi tới trạng thái kết thúc | Nếu ca trọng yếu thất bại, ngưng chuyển traffic và chuyển sang quy trình rollback |

## Logging, monitoring và dữ liệu nhạy cảm

**Đã có:** logger lúc khởi động thử kết nối PostgreSQL. `AnalysisController` ghi lỗi pipeline ZIP. DB có cấu trúc cho scan, trạng thái, thời điểm và lần thử AI. Đường ZIP hiện đặt AI là skipped. Chưa thấy endpoint readiness/liveness chuyên dụng hay dashboard metrics được đóng gói.

| Tín hiệu cần bổ sung | Cách đọc | Hành động / ngưỡng thử trên staging |
|---|---|---|
| HTTP theo route, status và thời gian | Đếm request/phút, tỷ lệ 5xx, p95 theo ZIP/JSON riêng | Đề xuất cảnh báo khi 5xx >5% trong 5 phút với ít nhất 20 request. Lưu lượng thấp dùng synthetic check |
| Scan theo trạng thái và tuổi | Theo dõi `created_at, started_at, finished_at`, cùng thời gian của phiên processing lâu nhất | Khi có worker, cảnh báo nếu tuổi vượt 2 lần p95 lô đã đo. Tra mã phiên và heartbeat trước khi xét retry |
| DB, lưu trữ, khả năng phục hồi | Kết nối DB, dung lượng, tuổi bản sao lưu đã xác minh | Readiness cần thực sự thực hiện một truy vấn nhẹ. Báo người trực khi dữ liệu sao lưu quá lịch |
| AI khi tích hợp | Đếm số cặp chuyển AI, token, chi phí, lỗi schema, self-check và timeout theo prompt version | Tăng lỗi/chi phí thì kiểm tra dữ liệu mới, ngưỡng gửi và version model/prompt |

Log nên giữ thời gian UTC, môi trường, version, correlation ID, scan_id, route, mã lỗi và thời lượng. Tách nhật ký truy cập khỏi dữ liệu thí nghiệm. Hạn chế quyền với log, backup và cột raw_response. Không ghi key, mật khẩu, connection string, payload ZIP hoặc toàn văn bài nộp vào log. Đặt thời hạn lưu cho dữ liệu và bản sao lưu theo quyết định của đơn vị phụ trách. [OWASP Logging](https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html)

**Bảo mật cơ bản:** chỉ cấp khóa cho máy chủ, tách khóa mỗi môi trường, dùng HTTPS cho đường truyền bên ngoài và giới hạn quyền DB của tài khoản chạy dịch vụ. Giữ giới hạn ZIP ở cả proxy và API, thống nhất timeout cho POST ZIP. Chỉ mở web cho đối tượng được phép khi dùng khóa chung. Trước khi chuyển sang nhiều giảng viên, triển khai kiểm tra quyền ở API theo [RBAC](05-rbac.md).

## Rollback và xử lý sự cố

1. **Khoanh vùng.** Ghi phiên bản, môi trường, thời điểm, route và scan_id. Ngừng tăng lưu lượng sang bản mới. Kiểm tra một lệnh đọc và tình trạng DB. Xác định sự cố ảnh hưởng FE, API, schema hay xử lý nền.
2. **Chọn bản phục hồi.** Nếu schema tương thích ngược, chuyển web/proxy và API về bộ artifact gần nhất đã chạy tốt. Khôi phục cấu hình tương ứng từ kho version. Giữ nguyên DB để bảo toàn phiên vừa tạo.
3. **Nếu schema bất tương thích**, giữ lưu lượng ghi ở chế độ bảo trì. Thử migration sửa tiến hoặc phục hồi backup vào **DB mới cách ly**, so số phiên, dữ liệu gần nhất và mẫu kết quả. Chỉ chuyển kết nối sau khi người phụ trách xác nhận tổn thất dữ liệu có thể có.
4. **Xác nhận dịch vụ.** Chạy lại GET có/không khóa, ZIP nhỏ và mở đúng cặp. Với bản có worker, poll tới done và mở report_url. Đối chiếu tỷ lệ lỗi/độ trễ với trước khi phát hành, rồi mở lại lưu lượng.
5. **Kết thúc.** Ghi version thực sự đang chạy, các phiên ảnh hưởng, cách xử lý phiên chưa kết thúc, người nhận bàn giao và thời gian phục hồi đo được.

| Triệu chứng | Kiểm tra đầu tiên | Xử lý và xác nhận |
|---|---|---|
| Web nhận 401 | Proxy có gắn header không, khóa đúng môi trường không | Đồng bộ secret server/proxy, reload theo quy trình, GET có khóa trả 200 |
| API chạy nhưng DB lỗi / POST trả 500 | Log kết nối, bảng/enum, migration, quyền ghi và dung lượng | Khôi phục kết nối hoặc schema đã duyệt. So số lượng scan trước/sau rồi mới thử lại |
| POST ZIP chậm / timeout | Số bài hợp lệ, giới hạn body, thời gian proxy và API. Kiểm tra danh sách phiên trước khi gửi lại | Với n bài có n(n−1)/2 cặp. Dùng lô nhỏ tái hiện, so thời lượng và ghi scan mới nếu cần |
| JSON giữ processing | Đúng nguồn phiên không, bản hiện tại có worker không, còn heartbeat không | Bản này cần hoàn thiện worker. Bản tương lai chỉ requeue sau khi xác nhận tác vụ cũ đã dừng và ghi kết quả an toàn khi lặp |
| Link báo cáo 404 / tab đồ thị trống | Đối chiếu URL, nguồn scan và phiên bản React | Dùng luồng ZIP → kết quả → So sánh cho demo hiện có. Deep link/đồ thị là hai ca bàn giao riêng |
| Nhà cung cấp AI gián đoạn | Sau khi nối AI, kiểm tra tỷ lệ timeout và số lần retry | Hạn chế lượt gọi, phục vụ kết quả Lớp 1 có nhãn trạng thái, xử lý lại phần AI khi phục hồi |

**Sao lưu đề xuất:** chụp backup PostgreSQL định kỳ và trước mỗi thay đổi schema. Phân quyền và mã hóa bản sao. Trên staging, diễn tập restore vào DB mới, kiểm tra sample scan + pair + tọa độ rồi ghi thời gian phục hồi. Chốt mục tiêu RPO (lượng dữ liệu có thể mất) và RTO (thời gian cho phép ngừng dịch vụ) với chủ hệ thống sau lần diễn tập đầu.

**Nguồn:** [Cấu hình khởi động API](https://github.com/1-1-Assessment-Detection/code-similarity-detection/blob/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/src/backend/CodeSimilarity.Api/Program.cs) · [Proxy phát triển](https://github.com/1-1-Assessment-Detection/code-similarity-detection/blob/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/src/frontend/vite.config.ts) · [Kế hoạch](06-ke-hoach.md)
