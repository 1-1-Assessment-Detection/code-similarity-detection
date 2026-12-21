# API Contract v1 — Nhóm 1.1 ↔ Nhóm 1.2 và Web ZIP

**Bản đối chiếu:** `main@ce87dc5` · **Tiền tố:** `/api/v1/similarity` · **Xác thực:** header `X-API-Key` trên cả hai controller. Các ví dụ dưới đây dùng mã minh họa. Client lưu nguyên `scan_id` do server trả về.

| Kênh | Endpoint sau tiền tố | Thành công | Công dụng |
|---|---|---|---|
| Nhóm 1.2 | POST `/scans` | 202, JSON | Lưu một phiên và các bài, trả mã để poll |
| Nhóm 1.2 | GET `/scans/{scan_id}` | 200, JSON | Đọc trạng thái hoặc kết quả của phiên nguồn API |
| Web | POST `/analyze` | 200, JSON | Nhận ZIP, chạy Lớp 1 ngay, lưu và trả kết quả |
| Web | GET `/analyze?page=1&page_size=20` | 200, JSON | Danh sách phiên ZIP mới nhất trước |
| Web | GET `/analyze/{scan_id}?min_similarity=50` | 200, JSON | Lọc các cặp của một phiên ZIP |
| Web | GET `/analyze/{scan_id}/compare?a=…&b=…` | 200, JSON | Lấy mã đã che và đoạn tô của hai bài theo đúng thứ tự truy vấn |

## POST /scans — application/json

| Trường | Kiểu và quy tắc |
|---|---|
| assignment_id | Chuỗi bắt buộc, có nội dung. ID bài tập thuộc Nhóm 1.2 |
| language | Chuỗi bắt buộc, giá trị chuẩn `python` hoặc `cpp`. Bản hiện tại đọc không phân biệt hoa thường |
| template_code | Chuỗi hoặc null, có thể bỏ qua. Chỉ truyền phần khung dùng chung |
| submissions | Mảng bắt buộc, ít nhất một phần tử. Để có cặp so sánh cần ít nhất hai bài hợp lệ |
| submissions[].submission_id | Chuỗi có nội dung, duy nhất trong cùng request |
| submissions[].student_id, submissions[].source_code | Chuỗi có nội dung. Mã sinh viên và toàn bộ mã nguồn của bài |

```json
{
  "assignment_id": "BT01",
  "language": "python",
  "template_code": "import sys\n",
  "submissions": [
    {"submission_id":"sub_001","student_id":"SV01","source_code":"import sys\n\ndef square(n):\n    return n*n\n"},
    {"submission_id":"sub_014","student_id":"SV14","source_code":"import sys\n\ndef square(x):\n    return x*x\n"}
  ]
}
```

**Phản hồi 202** và **GET đang xử lý** cùng có hình dạng sau. GET dùng HTTP 200. Khi xử lý lỗi, controller đọc trạng thái đã lưu và trả `{"scan_id":"…","status":"failed"}` với HTTP 200.

```json
{"scan_id":"scan_2026_001","status":"processing"}
```

## GET /scans/{scan_id} — kết quả theo bài

Ví dụ **trích một phần tử** từ phản hồi `done` của bộ fixture. Phần trăm và giải thích chỉ minh họa hợp đồng.

```json
{
  "scan_id": "scan_2026_001",
  "status": "done",
  "results": [{
    "submission_id": "sub_001",
    "student_id": "SV01",
    "max_similarity": 86.5,
    "matched_with_submission_id": "sub_014",
    "matched_lines": [{"from_line": 3, "to_line": 4}],
    "ai_explanation": "Hai hàm cùng tính bình phương, khác tên tham số.",
    "risk_level": "high",
    "report_url": "https://example.com/reports/scan_2026_001/sub_001"
  }]
}
```

- Mỗi phần tử mô tả đối tác có điểm cao nhất của **bài đang xét**. `max_similarity` là điểm Lớp 1 trên thang 0–100. `matched_lines` dùng dòng gốc 1-based, gồm cả hai đầu, thuộc bài `submission_id`. Không dùng những dòng này để tô bài bên kia.
- `risk_level` nhận `low | medium | high`. Khi DB chưa có kết quả AI, controller dùng `low` và lời giải thích rỗng. Consumer cần xem trường này trong bối cảnh có/thiếu bằng chứng AI.
- HLD yêu cầu một hàng cho mỗi bài. Controller hiện bỏ qua bài không có cặp. Hai nhóm cần chốt cách trả bài không khớp và ca đồng điểm trước nghiệm thu. Consumer ghép bằng ID, không suy số hàng từ số bài gửi.
- Worker chuyển trạng thái chưa đăng ký trong API. Controller dựng `report_url` từ scheme/host của request. React chưa có route `/reports/{scan_id}/{submission_id}`. Cần nghiệm thu cả việc mở URL từ phía Nhóm 1.2.
- Bộ đọc `segments` của `/scans` chờ mảng đoạn với hai phía `a/b` chứa `from_line/to_line`. Định dạng lưu của `/analyze` là object có danh sách span cho từng bên. Worker tương lai cần chuẩn hóa dữ liệu cho đúng bộ đọc.

## POST /analyze và truy vấn báo cáo ZIP

`multipart/form-data` gồm **file** (ZIP bắt buộc) và **min_similarity** (số tùy chọn 0–100, mặc định 30). Giới hạn **toàn request 20 MiB**, tối đa **300 file code đủ điều kiện kể cả template**, mỗi file tối đa **1 MiB** sau giải nén. Hỗ trợ Python `.py` và C++ `.cpp, .cc, .cxx, .h, .hpp`. Một ZIP dùng một ngôn ngữ. Bỏ file rỗng, file ẩn và loại file khác. Nếu có nhiều file tên `template`, chọn file gần gốc ZIP nhất.

| Phản hồi | Trường và ý nghĩa |
|---|---|
| Tạo / đọc phiên ZIP | `scan_id, name, status, language, created_at, submission_count, min_similarity, pairs[], identical_groups[], skipped[], warnings[]`. Tên phiên lấy từ tên ZIP. Thời điểm dạng ISO 8601 |
| pairs[] | `submission_a, submission_b` là đường dẫn file trong ZIP. `similarity` là % Jaccard giữa hai tập dấu vân tay. `a_in_b, b_in_a` là hai tỷ lệ bao phủ theo từng chiều. `segments_a, segments_b` là danh sách tọa độ |
| Span | `{start_line,start_column,end_line,end_column}`. Dòng từ 1, cột từ 0, đầu cuối loại trừ ở cấp ký tự. Ví dụ dòng 3, cột 4 đến cột 8 tô bốn ký tự |
| Nhóm và ngoại lệ | `identical_groups[]` chứa `kind` (exact/renamedonly) và `submissions`. `skipped[]` chứa `submission,reason`. `warnings[]` chứa cảnh báo chuỗi |
| Danh sách | `{page,page_size,total,items:[…]}`. Mỗi item có `scan_id,name,status,language,created_at,submission_count`. Server đưa page về ít nhất 1, giới hạn page_size từ 1 đến 100 |
| So sánh | `{similarity,a_in_b,b_in_a,a:{name,code,segments},b:{name,code,segments}}`. Query a/b là tên file đầy đủ đã URL-encode. Code trả về đã che template/comment, vẫn giữ tọa độ gốc |

GET chi tiết mặc định ngưỡng 30, frontend yêu cầu 50. POST kiểm tra miền 0–100. GET hiện truyền thẳng giá trị truy vấn nên client cũng cần kiểm tra miền đó. Hai nguồn `api` và `upload` được lọc riêng. Tra nhầm họ endpoint trả 404.

## Lỗi và cách gọi lại

| HTTP | Hành vi / xử lý |
|---|---|
| 400 | Dữ liệu sai, trùng mã bài, ZIP lỗi hoặc trộn ngôn ngữ. Sửa input theo message |
| 401 | Thiếu/sai khóa hoặc máy chủ chưa cấu hình khóa. Kiểm tra cấu hình server-to-server |
| 404 | Phiên, bài, cặp hoặc nguồn phiên không phù hợp. Kiểm tra ID, tên file và họ endpoint |
| 413 / 415 | Giới hạn request hoặc sai media type có thể do lớp HTTP/proxy trả. Client cần xử lý cả body ngoài JSON |
| 500 | Lỗi lưu trữ hoặc pipeline. Ghi thời điểm, mã phiên nếu đã nhận, đối chiếu log trước khi gửi lại |
| 403 / 409 / 429 / 503 | Có trong danh mục mã dự kiến của repo. Chưa có đủ cơ chế trong hai controller để cam kết mọi mã này trong bản hiện tại |

Lỗi do controller/filter tạo có cấu trúc `{"error":"bad_request","message":"…"}`. POST chưa hỗ trợ idempotency key. Poll GET có thể lặp theo khoảng chờ tăng dần và deadline do hai nhóm thống nhất. Khi hết hạn, lưu `scan_id` để hỗ trợ tra soát.

**Nguồn:** Báo cáo mục 2 · [Ví dụ request/response trong repo](https://github.com/1-1-Assessment-Detection/code-similarity-detection/tree/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/docs/api/examples) · [DTO](https://github.com/1-1-Assessment-Detection/code-similarity-detection/tree/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/src/backend/CodeSimilarity.Api/Dtos) · [QA/UAT](07-qa-uat.md)
