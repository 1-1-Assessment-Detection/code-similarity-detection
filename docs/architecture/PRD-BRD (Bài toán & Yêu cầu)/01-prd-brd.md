# PRD / BRD — Phát hiện mã nguồn tương đồng

**Nhóm 1.1 · Coside · Mốc tham chiếu 15/12/2026**  
**Quyết định nghiệp vụ:** hệ thống xếp thứ tự các cặp bài cần đọc và chỉ ra bằng chứng trên mã nguồn. Giảng viên xem xét bối cảnh đề bài và quyết định có cần trao đổi với sinh viên.

## Bài toán và giá trị

Một bài tập có 30 bài nộp tạo ra 435 cặp, 50 bài tạo ra 1.225 cặp. Việc đọc lần lượt mọi cặp tốn thời gian, trong khi code khung dùng chung và thuật toán kinh điển có thể làm hai lời giải độc lập trông giống nhau. Nhóm 1.1 cung cấp bảng xếp hạng và tọa độ đoạn trùng cho giảng viên. Nhóm 1.2 nhận kết quả qua HTTP để dùng trong quy trình đánh giá bài lập trình. Mỗi nhóm quản lý cơ sở dữ liệu riêng.

| Người dùng | Việc cần làm | Dấu hiệu nhu cầu được đáp ứng |
|---|---|---|
| Giảng viên phụ trách bài tập | Sàng lọc cả lớp, xem đúng phần sinh viên tự viết | Từ một cặp trong bảng mở được hai bài, nhận ra đoạn trùng và phần khung đã loại |
| Người tích hợp Nhóm 1.2 | Gửi cả lô mà không phải giữ kết nối đến khi quét xong | Nhận mã phiên, tra trạng thái và ghép kết quả về đúng mã bài nộp |
| Thành viên Nhóm 1.1 phụ trách QA/AI | Đo tính đúng và chi phí trước khi đổi thuật toán hoặc prompt | Tái lập được các phương án trên cùng dữ liệu và giải thích được ca báo nhầm |
| Sinh viên có bài được đối chiếu | Được đánh giá theo phần tự viết, có bằng chứng cụ thể | Khoảng dòng truy về được bài gốc. Quy trình xem xét thuộc giảng viên |

## Phạm vi và mốc

| Phạm vi | Nội dung |
|---|---|
| MVP mục tiêu, hết tuần 5 | Một file cho mỗi bài nộp, cùng ngôn ngữ Python hoặc C++ cho mỗi đợt. Nhận ZIP hoặc JSON, che code khung, lọc bằng thuật toán, AI đánh giá ca khó, xếp hạng, so sánh hai bài và trả kết quả cho Nhóm 1.2 |
| Sau MVP | Tuần 6 hoàn thiện Cluster Graph và tích hợp thật với Nhóm 1.2. Tuần 7–8 đo A/B/C, chốt báo cáo và demo chung |
| Mở rộng theo Figma | Đăng nhập, đăng ký một giao diện mỗi màn và hướng dẫn lần đầu. HLD hiện xếp đăng nhập ngoài MVP. Việc đưa tài khoản vào bản phát hành cần có quyết định về phạm vi và quyền truy cập |
| Ngoài phạm vi | Quản lý lớp/bài tập, điểm danh, email, chấm điểm tự động, dự án nhiều file, RAR và ngôn ngữ ngoài Python/C++ |

**Hiện trạng bản tham chiếu.** Web có luồng ZIP → xếp hạng → so sánh. API JSON có phần nhận và đọc phiên. Worker cho luồng JSON, báo cáo mở bằng URL trực tiếp, AI chạy trong pipeline quét và đồ thị tương tác là các phần còn thiếu ở bản này.

## User stories và tiêu chí chấp nhận

| ID | Nhu cầu | Chấp nhận khi |
|---|---|---|
| US-01 | Là giảng viên, tôi muốn quét ZIP độc lập với Nhóm 1.2 | Với ZIP hợp lệ có hai bài cùng ngôn ngữ, nhận một mã phiên và mở lại được kết quả. ZIP trộn Python/C++ báo lỗi có thể sửa. Thiếu template có cảnh báo |
| US-02 | Là người tích hợp, tôi muốn gửi bài và tra kết quả sau | POST hợp lệ trả 202 và một scan_id. GET trả trạng thái, khi hoàn tất trả kết quả đúng submission_id. Sai khóa trả 401. Kiểm chứng toàn luồng trên staging |
| US-03 | Là giảng viên, tôi muốn loại phần đề bài cấp sẵn | Với hai bài chỉ giống template, đoạn khung không bị tô nghi trùng. Số dòng sau khi che trùng với vị trí trong bản gốc. Bài chỉ còn khung/comment được ghi nhận |
| US-04 | Là giảng viên, tôi muốn đọc các cặp đáng xem trước | Cặp được xếp giảm dần theo điểm. Chọn cặp hiển thị đúng hai bài, đúng chiều A/B và khoảng ký tự của mỗi bên. Khi không có cặp đạt ngưỡng, hiển thị trạng thái rỗng |
| US-05 | Là giảng viên, tôi muốn hiểu ca đã viết lại logic | AI trả lời tiếng Việt, nêu bằng chứng trong phạm vi dòng thật, phân biệt thuật toán phổ biến với dấu hiệu sao chép. Đầu ra JSON lỗi phải qua self-check, có giới hạn thử lại và lưu trạng thái khi hết lượt |
| US-06 | Là giảng viên, tôi muốn kiểm tra nhóm bài liên quan | Từ một phiên có ít nhất hai cặp chung một bài, xem được các nút/cạnh và mở đúng cặp đã chọn. Mốc tuần 6 |
| US-07 | Là người mới, tôi muốn biết từng mục dùng làm gì | Từ Hướng dẫn mở được tour 5 bước, nhìn rõ mục sidebar đang học, có thể bỏ qua hoặc hoàn tất. Khi triển khai tài khoản, đăng ký/đăng nhập nằm ở khu riêng |

## KPI và phương pháp đo

Dữ liệu nghiệm thu theo báo cáo gồm 30–50 bài cho 1–2 đề. Gán nhãn cặp trước khi đo, có mẫu tự làm, mẫu chỉ giống khung và mẫu cùng thuật toán. Ghi phiên bản dữ liệu, commit, mô hình, prompt và ngưỡng quyết định. Các đích số dưới đây là **đề xuất để nhóm duyệt**, chưa phải kết quả đo.

| Chỉ số | Cách tính / đơn vị | Đích hoặc cách ra quyết định |
|---|---|---|
| Khả năng phát hiện theo từng mức 1–4 của báo cáo | Recall = TP/(TP+FN) trên các cặp dương của từng mức | Đề xuất ≥90% ở mức 1–2. Với mức 3–4, so sánh C và A trên cùng cặp, công bố cả tử và mẫu |
| Báo nhầm trên bài độc lập | FPR = FP/(FP+TN) trong tập âm. Tách riêng mẫu có chung template | Đề xuất ≤5%. Nếu chưa có nhãn âm đáng tin cậy, để trống kết quả |
| Thời gian giảng viên rà một lô | Số phút từ mở kết quả đến xác định các cặp cần trao đổi | So cùng giảng viên, lô tương đương, đọc thủ công và dùng bảng xếp hạng. Chốt mục tiêu sau lần đo đầu |
| Độ đúng của bằng chứng | Số khoảng hợp lệ / tổng khoảng trả về. Kiểm tra thêm nội dung trên hai bài | Đề xuất 100% khoảng trong biên. Ghi riêng các khoảng đúng biên nhưng tô nhầm template |
| Thời gian và chi phí hệ thống | Giây/lô từ tiếp nhận đến trả kết quả. Token đầu vào/ra, số lần gọi và chi phí/lô theo bảng giá lúc chạy | So A chỉ thuật toán, B gọi AI trực tiếp, C lọc + AI Harness. Duyệt C khi giảm chi phí so B và đạt yêu cầu chất lượng |
| Tích hợp | Số ca hợp đồng bắt buộc đạt / tổng số ca đã thống nhất | 100% ca bắt buộc trước nghiệm thu với Nhóm 1.2. Truy cập report_url là một ca riêng |

**Nguồn:** Báo cáo đính kèm *Nhóm 1.1: Phát hiện mã nguồn tương đồng (Code Similarity Detection)*, mục 1–4 và 6–7. [HLD của Nhóm 1.1](https://github.com/1-1-Assessment-Detection/code-similarity-detection/blob/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/docs/architecture/HLD/HLD.md) · [Kế hoạch bàn giao](06-ke-hoach.md) · [Kết quả QA/UAT](07-qa-uat.md)
