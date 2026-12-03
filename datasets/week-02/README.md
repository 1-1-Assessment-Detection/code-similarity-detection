# Bộ dữ liệu mẫu Tuần 2 - Đếm số nguyên tố (20 bài Python)

Thư mục này thuộc issue #28 (Issue tổng #25): gom đủ **20 bài Python** cho đề [204. Đếm Số Nguyên Tố (Count Primes)](../../docs/research/sample-problem.md) và tạo 5 cặp nghiệm thu để chạy thử AI v1 (#29).

## Danh sách 20 bài nộp

10 bài mẫu Tuần 1 vẫn giữ nguyên ở `datasets/week-01/` (không copy trùng file) và thêm 10 bài mới trong `datasets/week-02/` đánh số từ `06` đến `10`. Thông tin đủ 20 bài, nguồn gốc và mức sao chép nằm trong [`submissions.csv`](submissions.csv).

- **10 bài cũ từ Tuần 1 (`ORIG-01`..`ORIG-05`, `COPY-01`..`COPY-05`):** nằm ở [`datasets/week-01/`](../week-01/README.md), đã chạy kiểm tra lại bằng `datasets/week-01/verify/verify_dataset.py` (pass 10/10 bài x 201 test case).
- **5 bài tự làm thêm (`original/solution-06.py` .. `solution-10.py`):** 5 cách viết khác với 5 bài Tuần 1:
  - `ORIG-06`: sàng số lẻ trên `list` 0/1 bằng vòng `for` bước nhảy 2.
  - `ORIG-07`: sàng `bytearray`, tách hàm phụ `_mark` đánh dấu từng phần tử.
  - `ORIG-08`: sàng bước nhảy 6 (`6k ± 1`) bỏ sẵn bội của 2 và 3.
  - `ORIG-09`: đếm số hợp số khi sàng rồi lấy tổng trừ ngược (`n - 2 - composite_cnt`).
  - `ORIG-10`: tìm danh sách số nguyên tố nhỏ tới căn bậc hai trước rồi dùng `array('B')` để sàng.
- **5 bản sao thêm (`copied/copy-06-level-1.py` .. `copy-10-level-4.py`):** đủ 4 mức (1 Mức 1, 1 Mức 2, 2 Mức 3, 1 Mức 4), mô tả chi tiết ở [`ground-truth.csv`](ground-truth.csv).

*(10 file C++ ở `datasets/week-01/cpp/` hiện chưa có ground truth và bộ kiểm tra nên không gộp vào bộ 20 bài Python này.)*

## 5 cặp nghiệm thu bàn giao cho #29

File danh sách nằm tại [`experiments/week-02/ai-v1/pairs/pairs-acceptance.csv`](../../experiments/week-02/ai-v1/pairs/pairs-acceptance.csv), chọn từ 10 bài mới Tuần 2 (không dùng lại `pairs-dev.csv`):

- `ACC01`: 2 bài tự làm độc lập (`ORIG-07` vs `ORIG-09`), kỳ vọng `low`.
- `ACC02`: Mức 1 (`COPY-06` vs `ORIG-06`), kỳ vọng `high`.
- `ACC03`: Mức 2 (`COPY-07` vs `ORIG-07`), kỳ vọng `high`.
- `ACC04`: Mức 3 (`COPY-08` vs `ORIG-08`), kỳ vọng `high`.
- `ACC05`: Mức 4 (`COPY-10` vs `ORIG-10`), kỳ vọng `high`.

Chạy kiểm tra khô từ thư mục gốc repo:

```powershell
dotnet run --project experiments/week-02/ai-v1/AiV1Experiment -- --pairs experiments/week-02/ai-v1/pairs/pairs-acceptance.csv
```
