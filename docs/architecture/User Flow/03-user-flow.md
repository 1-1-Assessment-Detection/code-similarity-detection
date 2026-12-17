# User Flow — Quét bài và đọc bằng chứng

**Phiên bản đối chiếu:** `main@ce87dc5`. Hai điểm vào dùng controller, phản hồi và phạm vi mã phiên riêng. Luồng của giảng viên bắt đầu ở trang chủ. Luồng của Nhóm 1.2 bắt đầu tại dịch vụ gửi bài.

## F1 · Giảng viên tải ZIP — US-01, US-03, US-04

**Điều kiện vào:** proxy có khóa hợp lệ, API truy cập được DB. ZIP chứa các bài một file cùng ngôn ngữ. Giảng viên có thể đặt `template.py` hoặc `template.cpp` trong ZIP.

```mermaid
flowchart TD
  H["Trang chủ"] --> Z["Chọn ZIP và bắt đầu"]
  H --> L["Mở lượt quét gần đây"]
  Z --> V{"ZIP hợp lệ?"}
  V -->|Không| E["Hiện lý do và cho đổi tệp"]
  E --> Z
  V -->|Có| P["Che khung, lọc bài, so cặp và lưu"]
  P --> R["Kết quả của phiên"]
  L --> R
  R --> Q{"Có cặp đạt 50%?"}
  Q -->|Có| B["Xếp hạng giảm dần"]
  Q -->|Không| N["Hiện ngưỡng và bảng rỗng"]
  B --> C["Mở hai bài và tô đoạn trùng"]
  C -->|Quay lại| R
```

1. Chọn ZIP, kiểm tra tên tệp rồi bấm **Bắt đầu quét**. Web khóa nút cho đến khi POST hoàn tất hoặc có lỗi. Yêu cầu quét ZIP xử lý đồng bộ và trả HTTP 200 khi thành công.
2. Backend nhận diện ngôn ngữ theo đuôi file, tìm code khung, bỏ tệp rác/rỗng. Thiếu khung có cảnh báo. Bài chỉ còn khung/comment vào danh sách `skipped`.
3. Trang kết quả lấy lại phiên với ngưỡng 50%. Chọn **So sánh** để lấy hai bản mã theo tên file, kể cả thư mục con.
4. Đọc hai cột theo số dòng gốc. **Quay lại kết quả** giữ cùng phiên. React quản lý màn bằng trạng thái trong bộ nhớ, tải lại trình duyệt sẽ về trang chủ. Có thể chọn lại phiên từ bảng gần đây.

## F2 · Nhóm 1.2 gửi JSON — US-02

```mermaid
flowchart TD
  S["Gửi bài qua POST /scans"] --> V{"Khóa và dữ liệu hợp lệ?"}
  V -->|Không| E["401 hoặc 400, sửa trước khi gửi lại"]
  V -->|Có| ID["Lưu bài và trả 202 cùng scan_id"]
  ID --> G["GET trạng thái theo scan_id"]
  G --> A{"Trạng thái"}
  A -->|processing| W["Chờ có giới hạn"]
  W --> G
  A -->|done| R["Ghép results theo submission_id"]
  A -->|failed| F["Ghi nhận lỗi và báo vận hành"]
  W -->|Hết hạn| T["Giữ scan_id để tra soát"]
```

**Điểm tích hợp còn thiếu:** controller có thể đọc trạng thái kết thúc đã lưu trong DB. Bản đối chiếu chưa đăng ký worker tự đưa phiên JSON từ `processing` sang `done` hoặc `failed`.

**Quy ước client đề xuất:** lưu `scan_id` ngay, tăng dần khoảng chờ, dừng poll khi kết thúc hoặc quá hạn. Nếu POST mất phản hồi, tra soát trước khi gửi lại vì chưa có khóa chống tạo phiên trùng. Nếu GET trả 404, đối chiếu mã và nguồn phiên. [Hợp đồng API](04-api-contract.md)

## F3 · Xử lý cặp khó — US-05, thiết kế mục tiêu

| Bước | Thành phần | Điều kiện chuyển tiếp |
|---|---|---|
| 1 | Lớp 1 che khung và lập dấu vân tay | Lưu điểm và tọa độ A/B. Chuyển ca khó theo tiêu chí đã hiệu chỉnh trên tập gán nhãn |
| 2 | AI Harness đối chiếu cặp, khung mẫu và tần suất trong lớp | Yêu cầu JSON gồm risk_level, matched_lines, ai_explanation. Ba công cụ cho phép đối chiếu bằng chứng |
| 3 | Self-check xác minh schema và phạm vi dòng | Lưu đầu ra hợp lệ kèm phiên bản prompt. Nếu sai, đưa lỗi trở lại theo giới hạn đã chốt |
| 4 | Hết lượt thử hoặc nhà cung cấp lỗi | Đề xuất giữ điểm Lớp 1, ghi trạng thái AI lỗi và cho phép người xem mở bằng chứng đã có |
| 5 | Giảng viên rà soát | Đọc giải thích tiếng Việt cùng hai bài, xét phần đề buộc phải giống trước khi quyết định |

## F4 · Điều hướng theo Figma — US-06, US-07

- **Hướng dẫn:** từ tổng quan, bắt đầu tour qua tạo phiên ZIP → theo dõi phiên → xếp hạng → so sánh → đồ thị. Sidebar sáng và mục hiện tại có viền. Bỏ qua hoặc hoàn tất trả về màn làm việc. Có thể mở lại từ Hướng dẫn.
- **Tài khoản:** mở Đăng ký → nhập họ tên, email, mật khẩu, xác nhận → kiểm tra dữ liệu → xử lý theo chính sách đăng ký được duyệt. Người đã có tài khoản đi qua Đăng nhập. Figma tách khu vực này khỏi hướng dẫn.
- **Đồ thị:** mở phiên hoàn tất → xem cụm → chọn cạnh/cặp → đọc Side-by-Side → trở về phiên. Khi A nối B và B nối C, giảng viên cần kiểm tra cạnh A–C riêng nếu muốn đánh giá cặp đó.

**Nguồn:** Báo cáo mục 1–3, 6–7 · [Figma — Screens](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/) · [Controllers](https://github.com/1-1-Assessment-Detection/code-similarity-detection/tree/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/src/backend/CodeSimilarity.Api/Controllers) · [UI/UX](02-ui-ux.md)
