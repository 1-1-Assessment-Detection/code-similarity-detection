# Kế hoạch thực hiện và bàn giao — 8 tuần

**Mốc theo báo cáo:** tuần 5 demo MVP, tuần 6 tích hợp thật và đồ thị, tuần 7–8 thực nghiệm và báo cáo. Đơn vị thời gian là tuần dự án. Nhóm chưa cung cấp ngày bắt đầu và người chịu trách nhiệm theo tên. Các vai trò dưới đây dùng phân công bốn mảng của báo cáo.

| Vai trò | Phụ trách | Đầu ra cần phối hợp |
|---|---|---|
| M1 · Thuật toán | Token hóa, che template, Winnowing, tọa độ | Chốt quy ước dòng/cột với M3 và M4. Gửi cặp nghi vấn cho M2 |
| M2 · AI và dữ liệu | Nhãn chuẩn, prompt, ba công cụ, self-check, thực nghiệm | Cung cấp tập âm/dương và tiêu chí chọn ca khó. Đối chiếu giải thích với dòng thật |
| M3 · Backend / DB / tích hợp | Hai họ API, lưu dữ liệu, worker, quyền dịch vụ, môi trường | Bàn giao mẫu JSON và cấu hình staging cho Nhóm 1.2, mã phiên và dữ liệu cho M4 |
| M4 · Web / QA | ZIP, kết quả, so sánh, đồ thị, kiểm thử luồng người dùng | Đối chiếu Figma với React, lưu bằng chứng nghiệm thu cùng giảng viên |
| Nhóm 1.2 / giảng viên | Bên tiêu thụ API / người nghiệm thu nghiệp vụ | Xác nhận contract, mở báo cáo từ luồng thật và phản hồi về độ hữu ích của bằng chứng |

## Lịch và điều kiện hoàn thành

| Tuần | Chủ trì | Việc cần hoàn thành | Bàn giao / cách xác nhận |
|---|---|---|---|
| 1 · Chốt bài toán | M1–M4 + 1.2 | Một đề Python/C++, 10 bài mẫu gồm 5 bài độc lập và 5 bài biến đổi. Thử so văn bản và hỏi AI trực tiếp. Thống nhất POST/GET | 10 bài, bảng lỗi cơ sở, sơ đồ gửi/nhận và hai fixture được Nhóm 1.2 xác nhận |
| 2 · Dựng khung | M1, M3, M4 | Che template giữ dòng gốc, lọc Python, DB riêng, API key và API mẫu. M2 mở rộng lên khoảng 20 bài, thử AI v1 trên 5 cặp | Upload ZIP tạo scan_id. Đối chiếu số dòng trước/sau, lưu kết quả gọi GET và 401 |
| 3 · Ghép Lớp 1 | M1, M3, M4 | Thêm C++, worker nền, xếp hạng và Side-by-Side. M2 chuẩn bị 30–50 bài có nhãn và ba công cụ | Hai ngôn ngữ quét được, có tọa độ A/B. Phiên JSON tự kết thúc. Từ bảng mở đúng cặp ở web |
| 4 · AI Harness v2 | M2 + M3 | Chọn ca khó, gọi AI, ép schema, tra hai đoạn/khung/tần suất lớp, self-check và giới hạn thử lại. M4 hiển thị nhận định | Lưu prompt version, log gọi công cụ, một ca trả sai dòng được phát hiện và một ca hết lượt được xử lý |
| 5 · Demo MVP | Cả nhóm | Tinh chỉnh v3, giảm báo nhầm, xử lý ca cú pháp lỗi, ZIP lẫn rác/thiếu khung, sai khóa. Đối chiếu JSON với 1.2 | Demo từ lô 30–50 bài đến kết quả, có ca khó giải thích tiếng Việt, tô đúng hai bên và fixture đầu-cuối. Ghi ca chưa đạt |
| 6 · Ghép hệ thống | M3, M4 + 1.2 | Chạy API thật với đối tác, làm Cluster Graph, khóa truy cập báo cáo, đo thời gian lô | Từ giao diện phía 1.2 mở đúng report_url. Từ cạnh đồ thị mở đúng cặp. Hai nhóm cùng lưu mã phiên nghiệm thu |
| 7 · Thực nghiệm | M1, M2 + QA | Khóa bộ dữ liệu/nhãn, chạy A chỉ thuật toán, B gọi trực tiếp AI v1, C kết hợp thuật toán và AI Harness | Bảng TP/FP/TN/FN theo mức, danh sách ca sai, thời gian, token, chi phí và điều kiện chạy |
| 8 · Nghiệm thu và bàn giao | M4 + hai nhóm | Chạy lại ca lỗi, hoàn thiện báo cáo, diễn tập demo và khôi phục bản phát hành | Biên bản UAT ghi người duyệt, phiên bản, kết quả, tồn đọng. Có hướng dẫn chạy lại và người nhận bàn giao |

## Việc cần chốt từ bản main hiện tại

| Ưu tiên | Khoảng cách cần xử lý | Chủ trì / phụ thuộc | Xong khi |
|---|---|---|---|
| 1 | Worker phiên JSON, schema PostgreSQL tái lập được và cách trả bài không có cặp | M3 + Nhóm 1.2. Phụ thuộc quy ước trạng thái, hợp đồng và migration | Một DB mới cài đặt theo quy trình đã duyệt. POST → GET done, kể cả ca không có cặp. Restart không làm mất tác vụ |
| 2 | Ghép AI Harness đúng điểm vào pipeline và kiểm chứng tự kiểm tra | M2 + M3. Cần bộ nhãn và tiêu chí gửi AI | Có bằng chứng chạy ca khó đầu-cuối, giải thích hợp lệ, trường hợp AI hỏng vẫn tra được kết quả Lớp 1 |
| 3 | Deep link báo cáo và đồ thị đang giữ chỗ | M4 + M3. Cần mô hình quyền của người mở link | Trình duyệt mở link mới đúng phiên/bài, đồ thị liên kết đúng cặp, quyền được kiểm tra |
| 4 | Tài khoản và tour đã có trên Figma | Nhóm thống nhất HLD và phạm vi trước khi đưa vào lịch phát hành | Chốt vai trò, chính sách đăng ký và yêu cầu nghiệm thu tour 5 bước |
| 5 | Triển khai / vận hành | M3 phối hợp QA. Cần staging, bộ schema, artifact và thông tin trực sự cố | Smoke test staging đạt, có bản trước để quay lại và bằng chứng diễn tập phục hồi |

**Rủi ro cần theo dõi.** Sai lệch nhãn làm sai FPR/recall nên M2 cần một người rà độc lập và bảng ánh xạ nhãn trước tuần 7. API phía 1.2 chậm hoàn thiện thì hai nhóm dùng fixture đã chốt để phát triển song song. Bài cùng thuật toán có điểm nền cao thì M1/M2 đo riêng theo đề trước khi đổi ngưỡng. Trễ AI hoặc đồ thị được ghi thành tồn đọng theo đúng mốc, tránh đánh dấu nghiệm thu chỉ dựa vào prototype.

**Nguồn:** Báo cáo mục 4–7 · [Timeline nội bộ](https://github.com/1-1-Assessment-Detection/code-similarity-detection/blob/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/time-line.md) · [PRD/BRD](01-prd-brd.md) · [QA/UAT](07-qa-uat.md)
