# API nội bộ cho giao diện web Nhóm 1.1

> **Trạng thái:** Đề xuất, đã triển khai trong `WebScansController`, **chưa được nhóm phê duyệt**. API này chỉ phục vụ giao diện web của Nhóm 1.1 và **không** thuộc [hợp đồng với Nhóm 1.2](API_CONTRACT.md). Thay đổi API này không ảnh hưởng tới Nhóm 1.2.

## Quy ước chung

- Prefix: `/api/v1/web/scans`. Tên trường JSON dạng `snake_case`, giống API hợp đồng.
- Mọi endpoint yêu cầu header `X-API-Key` như API hợp đồng. Khi chạy dev, trình duyệt **không** giữ key: Vite dev server proxy `/api` tới backend và tự gắn header từ `srcs/frontend/.env.local` (xem [README](../../README.md#chạy-giao-diện-react)). Cách xác thực khi triển khai thật chưa được chốt.
- Lỗi kiểm tra dữ liệu trả `400` dạng `ValidationProblemDetails` (`errors` là object tên trường → danh sách thông báo).
- Trạng thái phiên: `queued`, `processing`, `done`, `failed`. Điểm tương đồng là số thập phân 0–100, làm tròn 2 chữ số.

## 1. Tạo phiên quét từ file ZIP

`POST /api/v1/web/scans`, `Content-Type: multipart/form-data`.

| Trường | Bắt buộc | Mô tả |
| --- | --- | --- |
| `assignment_id` | Có | Tối đa 64 ký tự, được cắt khoảng trắng hai đầu. |
| `language` | Có | `python` hoặc `cpp`. |
| `template_code` | Không | Code khung giảng viên. |
| `file` | Có | Tệp `.zip`, tối đa 10 MB. |

Quy ước nội dung ZIP (giả định của nhóm phát triển, tài liệu mentor chưa quy định):

- Mỗi tệp `.py` (Python) hoặc `.cpp` (C++) là **một bài nộp**. `submission_id` là đường dẫn trong ZIP (tối đa 64 ký tự), `student_id` là tên tệp không có phần mở rộng.
- Bỏ qua thư mục, tệp/thư mục ẩn (bắt đầu bằng `.`) và `__MACOSX/`. Tệp có phần mở rộng khác làm cả yêu cầu bị từ chối.
- Mỗi tệp tối đa 256 KB, tổng dung lượng sau giải nén tối đa 50 MB, tối đa 500 bài nộp; nội dung phải là UTF-8 và không chứa ký tự NUL.
- ZIP chỉ được đọc trong bộ nhớ, không giải nén ra đĩa; đường dẫn trong ZIP chỉ dùng làm mã định danh.

Thành công: `202 Accepted`, body giống API hợp đồng: `{ "scan_id": "...", "status": "processing" }`.

## 2. Danh sách phiên quét

`GET /api/v1/web/scans?limit=50` (`limit` 1–200, mặc định 50), mới nhất trước. Mỗi phần tử:

```json
{
  "scan_id": "scan_2026_…",
  "assignment_id": "BT01",
  "language": "python",
  "source": "upload",
  "status": "done",
  "error_message": null,
  "submission_count": 24,
  "pair_count": 31,
  "max_similarity": 94.8,
  "created_at": "2026-12-01T09:40:00+00:00",
  "started_at": "2026-12-01T09:40:01+00:00",
  "finished_at": "2026-12-01T09:42:18+00:00"
}
```

`source` là `api` (Nhóm 1.2 gửi) hoặc `upload`. `pair_count` là số cặp có điểm lớn hơn 0; cặp điểm 0 không được lưu.

## 3. Chi tiết phiên và xếp hạng cặp

`GET /api/v1/web/scans/{scan_id}?pair_limit=500` (`pair_limit` 1–5000, mặc định 500). Trả `404` nếu không có phiên.

```json
{
  "scan": { "...": "như mục 2" },
  "submissions": [{ "submission_id": "sv01.py", "student_id": "sv01", "line_count": 12 }],
  "pairs": [{
    "pair_id": "uuid",
    "submission_a_id": "sv01.py",
    "submission_b_id": "sv02.py",
    "similarity": 87.5,
    "ai_status": "skipped",
    "risk_level": null
  }]
}
```

`pairs` gồm `pair_limit` cặp điểm cao nhất, giảm dần theo điểm; tổng số cặp nằm ở `scan.pair_count`. Khi phiên chưa `done`, `pairs` rỗng. Hiện AI chưa tích hợp nên `ai_status` là `skipped` và `risk_level` là `null`.

## 4. So sánh một cặp

`GET /api/v1/web/scans/{scan_id}/pairs/{pair_id}`. Trả `404` nếu cặp không thuộc phiên.

```json
{
  "pair_id": "uuid",
  "scan_id": "scan_2026_…",
  "language": "python",
  "similarity": 87.5,
  "ai_status": "skipped",
  "risk_level": null,
  "ai_explanation": null,
  "submission_a": { "submission_id": "sv01.py", "student_id": "sv01", "line_count": 12, "source_code": "..." },
  "submission_b": { "submission_id": "sv02.py", "student_id": "sv02", "line_count": 14, "source_code": "..." },
  "segments": [{ "a_from": 3, "a_to": 10, "b_from": 5, "b_to": 12 }]
}
```

`segments` là các cặp khoảng dòng trùng nhau (1-based, bao gồm hai đầu), sắp theo `a_from`. Endpoint này trả mã nguồn bài nộp nên chỉ dùng cho giao diện nội bộ.
