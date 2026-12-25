# HLD — Code Similarity Detection (Nhóm 1.1)

> Tài liệu cho Claude agent. Đặt tại `docs/architecture/HLD`. Đây là thiết kế mức cao: ranh giới, khối, luồng, ràng buộc. Tên bảng, tên hàm, schema DB chi tiết thuộc LLD, không suy ra từ file này.
> Mục nào ghi **[GIẢ ĐỊNH]** là chưa được chủ dự án xác nhận: hỏi lại trước khi code phần đó.

## 1. Mục tiêu
Phát hiện sao chép mã nguồn trong bài tập lập trình 1 file (Python, C++). Hai lớp: Lớp 1 thuật toán (Winnowing + Tree-sitter), Lớp 2 AI harness (DeepSeek). Cung cấp HTTP API bất đồng bộ cho Nhóm 1.2 và Web UI cho giảng viên.

## 2. Ranh giới hệ thống
Trong phạm vi:
- Nhận bài qua API (JSON từ Nhóm 1.2) và qua Web UI (upload `.zip`).
- Loại bỏ template code, Lớp 1, Lớp 2, lưu kết quả, báo cáo trên web.
- Đăng ký/đăng nhập Web UI (email có mã xác thực, đặt lại mật khẩu, Google). Không bắt buộc đăng nhập; đăng nhập để lưu và xem lại lịch sử quét của riêng mình.

Ngoài phạm vi (KHÔNG làm):
- Quản lý lớp, điểm danh, quản lý bài tập (thuộc Nhóm 1.2). Email chỉ dùng để gửi mã xác thực.
- `.rar` (để sau), ngôn ngữ khác Python/C++, bài nhiều file.
- Redis, RabbitMQ, Kafka hay bất kỳ message broker ngoài.
- Dùng chung DB với Nhóm 1.2.

## 3. Tác nhân
| Tác nhân | Kênh | Xác thực |
|---|---|---|
| Giảng viên | Web UI (React) | Tùy chọn đăng nhập (cookie phiên) |
| Nhóm 1.2 | HTTP API `/api/v1/similarity/*` | Header `X-API-Key` |
| DeepSeek API | Gọi ra ngoài từ Lớp 2 | API key của hệ thống |
| Cloudflare R2 | Lưu file `.zip` gốc | Access Key ID + Secret Access Key, chỉ có quyền trên 1 bucket |

## 4. Stack (đã chốt, không đổi)
- Backend: C# .NET 10 (ASP.NET Core Web API), 1 process.
- Hàng đợi quét: `BackgroundService` trong cùng process + hàng đợi trong bộ nhớ, trạng thái lưu DB.
- DB: PostgreSQL.
- Frontend: React (Node toolchain).
- Parser: Tree-sitter (grammar Python, C++).
- AI: DeepSeek, harness tự viết (không dùng framework agent).
- File storage: Cloudflare R2 (giao thức tương thích S3).
- Triển khai: local trước.

## 5. Các khối
1. **API Gateway (Controllers)**: endpoint cho Nhóm 1.2 và cho Web UI. Kiểm `X-API-Key` chỉ trên nhóm route `/api/v1/similarity/*`.
2. **Ingestion**: chuẩn hóa đầu vào về một dạng chung (scan + danh sách submission). Với zip: giải nén, lọc chỉ `.py`/`.cpp`, bỏ file rỗng/rác, lưu file `.zip` gốc lên R2.
3. **Scan Queue + Worker**: nhận `scan_id`, chạy pipeline nền, cập nhật trạng thái và tiến độ.
4. **Template Remover**: che phần trùng `template_code`, GIỮ NGUYÊN số dòng gốc (1-based).
5. **Lớp 1 — Structural Filter**: Tree-sitter chuẩn hóa token (đổi tên biến/hàm về token chung, bỏ comment/khoảng trắng) → Winnowing fingerprint → so cặp → điểm % + cặp khoảng dòng (bài A, bài B). Bài lỗi cú pháp: fallback Winnowing trên văn bản thô, không dừng cả scan.
6. **Lớp 2 — AI Harness**: chỉ nhận cặp nghi vấn từ Lớp 1. Gồm system prompt có version (v1/v2/v3), JSON Schema đầu ra, 3 tool, vòng self-check.
7. **Result Store**: lưu scan, submission (source code lưu trong Postgres), cặp so khớp, kết quả AI, log gọi AI. Lưu lâu dài, không tự xóa.
8. **Report UI**: upload, danh sách scan, tiến độ, bảng xếp hạng cặp, Side-by-Side, Cluster Graph.

## 6. Luồng chính

### F1. Nhóm 1.2 gửi bài
1. Nhóm 1.2 `POST /api/v1/similarity/scans` kèm `X-API-Key`.
2. Sai/thiếu key → `401`. Body sai → `400`.
3. Lưu scan (`processing`) + submissions vào DB, đẩy `scan_id` vào queue.
4. Trả ngay `202 {scan_id, status:"processing"}`.
5. Worker chạy F3.
6. Nhóm 1.2 poll `GET /api/v1/similarity/scans/{scan_id}` tới khi `status:"done"`.

### F2. Giảng viên upload zip
1. Giảng viên chọn file `.zip`, ngôn ngữ, (tùy chọn) template code trên Web UI.
2. Backend giải nén, lọc `.py`/`.cpp`; quét xong và lưu DB thì lưu zip gốc lên R2 (`scans/{scan_id}.zip`).
3. Mỗi file = 1 submission. **[GIẢ ĐỊNH]** `student_id` và `submission_id` lấy từ tên file (bỏ đuôi).
4. Tạo scan, đẩy queue, chuyển giảng viên sang trang tiến độ.
5. Web UI poll tiến độ cho tới khi xong, rồi mở bảng xếp hạng.

### F3. Pipeline quét (worker)
1. Template Remover trên từng bài (nếu có template).
2. Lớp 1: fingerprint từng bài → so tất cả các cặp → điểm + khoảng dòng.
3. Chọn cặp nghi vấn gửi Lớp 2. **[GIẢ ĐỊNH]** ngưỡng cấu hình được (ví dụ cặp có điểm trong vùng xám, hoặc điểm cao cần giải thích); giá trị chốt ở LLD sau khi đo.
4. Lớp 2: harness gọi DeepSeek, AI có thể gọi tool, self-check, tối đa 3 lần thử.
5. Gộp kết quả: mỗi submission lấy cặp có `max_similarity` cao nhất.
6. Lưu DB, cập nhật trạng thái `done` (lỗi không phục hồi được → `failed`, **[GIẢ ĐỊNH]**).

### F4. Xem báo cáo
1. Bảng xếp hạng cặp theo % giảm dần.
2. Bấm cặp → Side-by-Side, tô màu khoảng dòng trùng hai bên, hiện `risk_level` + `ai_explanation`.
3. Cluster Graph: node = bài nộp, cạnh = cặp vượt ngưỡng. Tương tác: kéo, zoom, bấm cạnh mở Side-by-Side.
4. `report_url` trong API trỏ tới trang báo cáo của 1 submission trong scan.

## 7. Hợp đồng API với Nhóm 1.2 (BẮT BUỘC khớp 100%)

Header mọi request: `X-API-Key: <key>`. Sai key → `401`.

### `POST /api/v1/similarity/scans`
Request:
```json
{
  "assignment_id": "BT01",
  "language": "python",
  "template_code": "import sys\n",
  "submissions": [
    { "submission_id": "sub_001", "student_id": "SV01", "source_code": "import sys\n\ndef square(n):\n    return n * n\n" }
  ]
}
```
- `language`: `python` | `cpp` **[GIẢ ĐỊNH giá trị `cpp`]**.
- `template_code`: có thể rỗng/thiếu → bỏ qua bước loại template.

Response `202`:
```json
{ "scan_id": "scan_2026_001", "status": "processing" }
```

### `GET /api/v1/similarity/scans/{scan_id}`
Đang chạy `200`:
```json
{ "scan_id": "scan_2026_001", "status": "processing" }
```
Xong `200`:
```json
{
  "scan_id": "scan_2026_001",
  "status": "done",
  "results": [
    {
      "submission_id": "sub_001",
      "student_id": "SV01",
      "max_similarity": 86.5,
      "matched_with_submission_id": "sub_014",
      "matched_lines": [ { "from_line": 3, "to_line": 4 } ],
      "ai_explanation": "Hai bài cùng định nghĩa hàm tính bình phương ở dòng 3-4; bài được đối chiếu đổi tên tham số.",
      "risk_level": "high",
      "report_url": "https://example.com/reports/scan_2026_001/sub_001"
    }
  ]
}
```
Quy tắc:
- `results` có 1 phần tử cho MỖI submission, kể cả khi hai bài khớp nhau (mỗi bài một dòng, như mẫu sub_001/sub_014).
- `max_similarity`: số thực 0–100.
- `matched_lines`: dòng của CHÍNH submission đó, 1-based, theo code gốc (trước khi bỏ template).
- `risk_level`: `low` | `medium` | `high`.
- `ai_explanation`: tiếng Việt. Cặp không qua Lớp 2 → **[GIẢ ĐỊNH]** chuỗi rỗng hoặc `null`, `risk_level` suy từ điểm Lớp 1. Chốt với Nhóm 1.2.
- `scan_id` không tồn tại → `404` **[GIẢ ĐỊNH]**.
- Trạng thái lỗi `failed` **[GIẢ ĐỊNH]**, cần chốt với Nhóm 1.2 vì mẫu chưa có.
- Tuần 2–4: endpoint được phép trả dữ liệu mẫu đúng cấu trúc này.

## 8. AI Harness (Lớp 2)
- Prompt lưu theo version `v1`, `v2`, `v3` (file trong repo, không hard-code trong code). Mỗi kết quả AI ghi lại version đã dùng.
- Prompt phải phân biệt: trùng hợp lệ do thuật toán kinh điển (QuickSort, DFS...) với sao chép có chỉnh sửa/viết lại.
- Đầu ra ép theo JSON Schema: `risk_level`, `matched_lines[{from_line,to_line}]`, `ai_explanation`.
- 3 tool AI được gọi:
  - `xem_doan_giong(bai_a, bai_b)`: đoạn nghi vấn của 2 bài.
  - `xem_code_mau_giang_vien()`: template code.
  - `dem_tan_suat_ca_lop(doan_code)`: tần suất đoạn code trong cả scan.
- Self-check: JSON hợp lệ + mọi `from_line..to_line` nằm trong số dòng thật của bài A và B. Sai → gửi lỗi lại cho AI, tối đa 3 lần; vẫn sai → dùng kết quả Lớp 1, đánh dấu AI thất bại.
- Log mọi lần gọi: prompt version, tool calls, số lần retry, token, thời gian (phục vụ thực nghiệm A/B/C).
- Chế độ chạy cho thực nghiệm: A (chỉ Lớp 1), B (AI thô v1, không Lớp 1), C (đầy đủ). **[GIẢ ĐỊNH]** chọn bằng cấu hình, không phải endpoint công khai.

## 9. Ràng buộc bắt buộc
- Không bao giờ thay đổi số dòng gốc của bài nộp; mọi tọa độ dòng là 1-based trên code gốc.
- Bài lỗi cú pháp không được làm hỏng cả scan.
- Không giới hạn số bài trong một scan; pipeline phải chạy nền và báo tiến độ.
- So cặp là O(n²): Lớp 1 phải đủ nhanh để chạy hết các cặp; chỉ cặp nghi vấn mới lên Lớp 2.
- Secret (API key Nhóm 1.2, DeepSeek key, khóa R2) đọc từ cấu hình/biến môi trường, không commit.
- Queue trong bộ nhớ: khi app khởi động lại, scan đang `processing` phải được đưa lại vào queue từ DB.

## 10. Rủi ro
| Rủi ro | Ảnh hưởng | Giảm thiểu |
|---|---|---|
| Lớp 1 báo nhầm do code mẫu/thuật toán kinh điển | Báo sai bài tự làm | Bỏ template; tool `dem_tan_suat_ca_lop`; prompt v2/v3 |
| AI trả dòng sai, JSON hỏng | Tô màu sai, API sai | JSON Schema + self-check + fallback Lớp 1 |
| Scan lớn chạy lâu, chi phí token | Chậm, tốn tiền | Chỉ gửi cặp nghi vấn; log token; ngưỡng cấu hình |
| App restart mất queue | Scan treo | Trạng thái trong DB, nạp lại khi khởi động |
| R2 lỗi hoặc khóa bị thu hồi | Mất bản lưu file gốc | Lưu bài vào DB trước, R2 chỉ là bản lưu thêm; ghi log, không làm hỏng lượt quét |
| Vượt 10GB miễn phí của R2 | Phát sinh phí | Chạm 9GB (`R2:MaxBytes`) thì ngừng lưu file, vẫn quét bình thường |
| Lệch hợp đồng với Nhóm 1.2 | Ghép nối hỏng ở Tuần 6 | Test hợp đồng bằng file JSON mẫu |
| Zip chứa file rác/rỗng/sai đuôi | Lỗi ingest | Lọc đuôi, bỏ file rỗng, báo số file bị bỏ |
