# UI/UX — Từ một lượt quét đến đoạn mã cần đọc

**Đối tượng:** giảng viên, nhóm giao diện và QA. Figma là thiết kế đích. Cột “React hiện tại” đối chiếu với nhánh `main` tại `ce87dc5` ngày 15/12/2026.

## Bản đồ màn hình

Năm màn nghiệp vụ trong trang **Screens** có hai bản Light/Dark, khung desktop 1440 × 1120 px. Các frame sáng bên dưới mở đúng màn tương ứng. Phần đăng nhập/đăng ký dùng một giao diện cho mỗi màn.

| Màn trong Figma | Tác vụ chính và dữ liệu người dùng cần thấy | React hiện tại |
|---|---|---|
| [01 · Tạo phiên quét ZIP](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/?node-id=4-77) | Chọn bài tập, ngôn ngữ, mã khung, ZIP. Tóm tắt số bài hợp lệ, số cặp dự kiến và tùy chọn AI trước khi chạy | Trang chủ có chọn/đổi ZIP, nút Bắt đầu quét. Backend suy ngôn ngữ từ đuôi file và lấy template ngay trong ZIP |
| [02 · Danh sách phiên quét](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/?node-id=4-213) | Nhận biết mã phiên, bài tập, trạng thái, thời gian và lối mở kết quả. Prototype có tìm, lọc, phân trang | Bảng “Lượt quét gần đây” chung trang chủ, lấy tối đa 10 bản ghi đầu và có liên kết Xem |
| [03 · Xếp hạng cặp nghi vấn](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/?node-id=4-360) | Xem hai mã bài, điểm tương đồng, mức nghi vấn và hành động So sánh | Có thống kê, nhóm bài giống hệt, cảnh báo, bảng giảm dần. Web hiện truy vấn các cặp từ 50% |
| [04 · So sánh hai bài](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/?node-id=4-505) | Hai cột A/B có định danh riêng, số dòng, phần tô màu. Thiết kế thêm nhận định AI tiếng Việt và thông tin bằng chứng | Có hai bản mã đã che template/comment, danh sách tọa độ và đánh dấu ký tự. Chưa có khối giải thích AI trong trang React |
| [05 · Cluster Graph](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/?node-id=4-712) | Nút là bài nộp, cạnh là quan hệ tương đồng. Có điểm trên cạnh, thông tin cụm và danh sách thành viên | Tab “Sơ đồ nhóm” đang hiển thị thông báo giữ chỗ. Bảng “nhóm bài giống hệt” ở màn kết quả là một chức năng khác |

### Tài khoản và hướng dẫn

| Khu vực độc lập | Nội dung thiết kế | Điều kiện chấp nhận khi triển khai |
|---|---|---|
| [Tài khoản](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/?node-id=35-1005) | **Đăng nhập** gồm email, mật khẩu. **Đăng ký** gồm họ tên, email, mật khẩu, xác nhận mật khẩu. Hai màn liên kết với nhau | Một phiên bản hình thức cho mỗi màn. Nêu lỗi trường bắt buộc hoặc mật khẩu xác nhận sai tại trường đó. Đăng ký mới chỉ cấp quyền theo chính sách đã duyệt |
| [Hướng dẫn lần đầu](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/?node-id=38-1060) | Một tổng quan và năm bước: Tạo phiên → Theo dõi → Xếp hạng → So sánh → Đồ thị. Thẻ hướng dẫn nêu bước hiện tại, chức năng và thao tác tiếp theo | Giữ sidebar sáng, viền rõ mục đang hướng dẫn và làm tối phần nội dung còn lại. Bước đầu có Bỏ qua/Tiếp theo, các bước sau cho quay lại, bước cuối Hoàn tất. Có lối mở lại từ Hướng dẫn |

Tài khoản và tour đã có frame Figma. Các view đang khai báo trong React gồm `home`, `result` và `compare`. Việc ghi nhớ đã xem tour theo tài khoản hoặc theo trình duyệt là quyết định cần chốt khi tích hợp.

## Quy tắc hiển thị dữ liệu

- Điểm tương đồng biểu thị mức giao nhau giữa các tập dấu vân tay. Trong bảng hiện tại, **50 đến dưới 70%** là Cần xem, **70 đến dưới 85%** là Cao, **từ 85%** là Rất cao. Đây là nhãn giao diện. Trường `risk_level` phía API Nhóm 1.2 có bộ giá trị riêng.
- Mỗi cột mã phải giữ đúng tên file, thứ tự A/B và số dòng, kể cả dòng bị che trắng. Backend đánh số dòng từ 1, cột từ 0, điểm cuối nằm ngay sau ký tự cuối. Chẳng hạn `(3,4) → (3,8)` tô bốn ký tự ở dòng 3.
- “Số cặp đã so” trên web được tính từ số bài còn lại sau khi bỏ bài chỉ có khung/comment. Số hàng trên bảng phụ thuộc ngưỡng hiển thị. Nếu 5 bài hợp lệ có 10 cặp có thể so nhưng chỉ 2 cặp đạt ngưỡng, hai con số cần mang nhãn riêng.
- Các tỷ lệ, họ tên, thời gian và số bài trong frame Figma là dữ liệu minh họa. Khi có AI, hiển thị riêng “Chưa phân tích AI” nếu thiếu nhận định. Giữ quyền kết luận ở người đọc.

## Trạng thái và khả năng sử dụng

| Tình huống | Phản hồi cần có |
|---|---|
| Chưa chọn ZIP / đang quét | Mời chọn tệp. Sau khi chọn, hiện tên và cho đổi. Khi POST đang chờ, vô hiệu hóa nút gửi lặp và hiển thị “Đang quét…” |
| ZIP sai / trộn ngôn ngữ | Hiện lý do sát vùng chọn tệp. Người dùng có thể thay ZIP và thử lại |
| Thiếu khung / bài chỉ có khung | Bề mặt kết quả cần hiển thị cảnh báo thiếu khung và giải thích số bài bị bỏ qua. API đã có `warnings` và `skipped`. React hiện render `warnings` và dùng `skipped` để tính tổng |
| Không có cặp / tải thất bại | Khi không có cặp đạt ngưỡng, nêu ngưỡng đang dùng. Lỗi HTTP có thông báo riêng và lối quay về phiên |
| Bàn phím, màn hẹp, Light/Dark | Tiêu chí nghiệm thu đề xuất: thao tác được bằng Tab/Enter, focus nhìn thấy được, tag có nhãn chữ, tour trả focus về nơi mở. Ở màn hẹp vẫn nhận biết bài A/B và cuộn mã từng cột. Kiểm tra các tiêu chí này trên bản build |

**Đối chiếu:** [Mã React của các màn hình](https://github.com/1-1-Assessment-Detection/code-similarity-detection/tree/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/src/frontend/src/pages) · [Luồng người dùng](03-user-flow.md) · [Phân quyền](05-rbac.md)
