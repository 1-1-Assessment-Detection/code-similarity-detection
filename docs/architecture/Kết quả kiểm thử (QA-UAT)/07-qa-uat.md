# Kết quả kiểm thử QA và trạng thái UAT

**Ngày chạy:** 15/12/2026 · **Đối tượng:** nhánh main, commit `ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70`.  
**Kết luận:** quét ZIP → xếp hạng → so sánh chạy được trong môi trường thử cục bộ. 17/17 kiểm tra HTTP/dữ liệu ở lần chạy cuối đạt kỳ vọng mô tả bên dưới. Luồng JSON nhận bài thành công nhưng chưa có worker hoàn tất phiên. UAT với giảng viên và Nhóm 1.2 còn mở.

## Môi trường và cách đọc kết quả

- API gốc ASP.NET Core .NET 10, SDK 10.0.405, Linux x64, PostgreSQL 19.0 thử nghiệm. FE dùng Node 24.24.0, npm 11.21.3 và lockfile của repo. Chạy HTTP thật qua localhost, trình duyệt Chromium headless đi qua Vite proxy thật.
- DB thử được tạo riêng từ mô hình EF. Khi dùng schema sinh tự động lần đầu, POST hợp lệ trả 500 do Npgsql tìm thấy đồng thời `public.scan_language` và `scan_language.scan_language`. Trong **DB thử riêng**, đã chuẩn hóa năm kiểu enum về một kiểu public cho mỗi tên trước khi chạy lại. Dịch vụ và thuật toán dùng nguyên mã ở commit trên. Kết quả chưa chứng minh một DB mới có thể triển khai chỉ từ checkout.
- Hai tập vào gồm ZIP Python tổng hợp để kiểm tra hành vi, cùng 5 bài gốc + 25 biến thể C++ của `dataset/cplusplus/problem_1`. Dùng khóa thử riêng, không gọi DeepSeek, không gửi bài thật của sinh viên.
- `npm ci`, `npm run lint` và `npm run build` thành công. Project API cùng phụ thuộc đã build thành công. Solution có tham chiếu hai project console không hiện diện. Kết quả build ở đây chỉ áp dụng cho project API và frontend.

## Các ca đã chạy

Các ID gộp cùng một hàng vẫn là những kiểm tra riêng. Tổng 17 chỉ tính từ HTTP-01 đến CPP-01. Hai quan sát trình duyệt và lỗi dựng schema được báo riêng.

| ID | Thao tác / dữ liệu | Kết quả thực tế | Đánh giá |
|---|---|---|---|
| HTTP-01, 02 | GET với khóa thiếu / sai | Cả hai trả 401, trường hợp thiếu khóa có mã unauthorized | Đạt 2/2 |
| HTTP-03, 04 | GET mã phiên không tồn tại với khóa đúng và POST JSON có hai submission_id trùng | Lần lượt 404 và 400 bad_request | Đạt 2/2 |
| HTTP-05, 06 | POST body từ fixture của repo rồi GET mã vừa tạo | 202 processing. GET 200 processing, chưa có trường results. Mã phiên thử `scan_294655d5c259` | Đạt 2/2 cho bước nhận/đọc |
| ZIP-01, 02 | ZIP trộn Python/C++ và gửi dữ liệu không phải ZIP | Đều trả 400 | Đạt 2/2 |
| ZIP-03, 04 | ZIP Python gồm hai bài, một bài chỉ có khung/comment, một file rỗng, một TXT, một template | 200 done. submission_count=3, skipped có blank.py. Phiên thử `scan_30361e69d5ed` | Đạt 2/2 |
| ZIP-05 | Hai bài ngắn đổi tên biến, sau khi che cùng khung | Điểm 100%, identical_groups rỗng. Bộ gom nhóm có ngưỡng riêng 20 token | Đạt |
| ZIP-06, 07 | Yêu cầu thứ tự b.py rồi a.py, xem đoạn tô và dòng template | Đúng thứ tự, span phía b.py từ dòng 2 cột 4 đến dòng 5 cột 16. Dòng khung đầu để trắng, hai phía nằm trong số dòng thật | Đạt 2/2 |
| ZIP-08, 09 | Danh sách page=0, page_size=999, rồi lấy mã phiên ZIP bằng endpoint của Nhóm 1.2 | Phân trang chuẩn hóa thành 1 và 100, có phiên vừa tạo. Truy vấn sai nguồn trả 404 | Đạt 2/2 |
| ZIP-10 | ZIP có hai bài nhưng thiếu template | 200, có cảnh báo phần code khung sẽ được tính khi so trùng | Đạt |
| CPP-01 | Quét lô C++ 30 bài và một template qua POST /analyze | 200 done, đủ 30 bài. Chi tiết độ phát hiện ở bảng dưới | Đạt |
| UI-01 | Chromium chọn ZIP Python → Bắt đầu quét → So sánh | Trang hiện 100.0%. Hai cột mã có tổng cộng 8 phần tử tô sáng | Đạt cho luồng ZIP |
| UI-02 | Từ So sánh quay lại kết quả và mở Sơ đồ nhóm | Hiện “Sơ đồ nhóm — chưa có thiết kế.” Figma đã có màn đồ thị | Chưa đạt yêu cầu đồ thị tuần 6 |

**Về luồng JSON:** poll thêm sau khi các lô ZIP kết thúc vẫn nhận `processing`. Đối chiếu mã khởi động chưa thấy đăng ký worker. Do đó `done`, `failed`, giải thích AI và việc mở `report_url` từ một phiên tạo mới chưa đạt nghiệm thu đầu-cuối.

## Thực nghiệm Lớp 1 trên 30 bài C++

**Phương pháp:** ghép mỗi biến thể với đúng `copiedFrom` trong `variants/labels.json`. Chấm đạt nếu cặp gốc–biến thể xuất hiện với similarity ≥50%, đúng ngưỡng của web. Bộ 30 bài tạo 435 cặp có thể so. API trả 77 cặp ở ngưỡng mặc định 30%, trong đó 52 cặp đạt 50%. Không bỏ qua bài nào. Hai lần đo thời gian POST trên máy thử là 1,27 giây và 1,02 giây, gồm xử lý, lưu và trả response.

| Nhãn repo | Biến đổi tích lũy điển hình | Cặp gốc–biến thể đạt ngưỡng | Tỷ lệ trên 5 cặp đã gán nhãn |
|---|---|---:|---:|
| L0 | Sao nguyên văn | 5/5 | 100% |
| L1 | Đổi tên, comment và định dạng | 5/5 | 100% |
| L2 | Thêm biến đổi biểu thức/câu lệnh | 5/5 | 100% |
| L3 | Thêm đổi vòng lặp, biến trung gian, đảo thứ tự thành phần | 4/5 | 80% |
| L4 | Thêm mã chết trên các biến đổi trước | 0/5 | 0% |
| **Tổng** | **Một đề C++, Lớp 1** | **19/25** | **76%** |

L4 của repo thêm mã chết. “Mức 4” trong PDF là AI viết lại nhưng giữ ý tưởng. Cần gán nhãn riêng cho ca viết lại trước khi đối chiếu hai thang. 33 cặp khác trong 52 cặp đạt ngưỡng **chưa có kết luận** trong phép đo này. Chưa đủ nhãn âm để tính FPR hoặc precision. Hai thời lượng cục bộ chưa đủ để báo p95 hay SLA. Phương án B/C và chi phí AI chưa đo.

### Tái lập phép đo

1. Dựng API và DB thử theo [runbook](08-devops-runbook.md). Ở thư mục gốc repo, chạy đoạn dưới với khóa thử đã nạp vào biến môi trường. Lệnh ZIP dùng tên file ở gốc để đối chiếu trực tiếp với labels.json.

```bash
case_dir=$(mktemp -d)
data_dir=dataset/cplusplus/problem_1
zip -q -j "$case_dir/QA-CPP30.zip" "$data_dir/template.cpp" \
  "$data_dir"/submissions/*.cpp "$data_dir"/variants/*.cpp
curl --fail-with-body --silent --show-error \
  -H "X-API-Key: $CSD_API_KEY" \
  -F "file=@$case_dir/QA-CPP30.zip" \
  'http://localhost:5164/api/v1/similarity/analyze' > "$case_dir/result.json"
```

2. Kiểm `submission_count=30`, lưu `scan_id` và thời lượng. Lập khóa cặp không thứ tự từ `submission_a, submission_b`. Với từng nhãn, tra khóa tạo từ `file, copiedFrom`, rồi đếm theo `level` nếu điểm ≥50. Cặp vắng ở kết quả ngưỡng 30 cũng không đạt 50. Ghi thêm commit, hệ điều hành, cấu hình máy và ngưỡng khi công bố lần đo mới.

## UAT và quyết định bàn giao

| ID / liên kết | Người xác nhận | Kịch bản và điều kiện ký | Trạng thái |
|---|---|---|---|
| UAT-01 · US-01/03/04 | Giảng viên | Quét ZIP bằng luồng web, giải thích được một cặp điểm cao và một đoạn template đã loại, mở lại kết quả | Đã có QA cục bộ. Chờ giảng viên xác nhận |
| UAT-02 · US-02 | Nhóm 1.2 + M3 | Gửi JSON thật trên staging, poll tới done, ghép đúng bài, mở report_url bằng danh tính hợp lệ | Chờ worker và deep link |
| UAT-03 · US-05 | Giảng viên + M2 | Đánh giá cặp cùng thuật toán kinh điển và cặp viết lại, kiểm tra dòng/giải thích tiếng Việt, lỗi schema được tự kiểm tra | Chờ nối AI và chạy tập có nhãn |
| UAT-04 · US-06 | Giảng viên + M4 | Mở đồ thị của phiên, chọn cụm/cạnh và mở đúng cặp | Bị chặn bởi tab giữ chỗ |
| UAT-05 · US-07 | Người dùng lần đầu + M4 | Đăng ký/đăng nhập theo phạm vi đã duyệt, chạy tour, bỏ qua/mở lại, xem sidebar được làm nổi bật | Có thiết kế. Chờ triển khai và duyệt phạm vi |
| UAT-06 · ACL | Người quản trị quyền + QA | Hai giảng viên khác phạm vi và một client dịch vụ thử đọc sai phiên rồi kiểm tra từ chối và nhật ký | Chờ triển khai RBAC |

**Điều kiện ký:** ghi người thực hiện, ngày, môi trường, commit, mã phiên, kỳ vọng/thực tế, liên kết bằng chứng và người duyệt cho từng ca. Bản hiện tại đủ bằng chứng cho demo ZIP cục bộ. Quyết định nghiệm thu tích hợp và production đang chờ các ca tương ứng.

**Nguồn:** [Bộ dữ liệu và nhãn](https://github.com/1-1-Assessment-Detection/code-similarity-detection/tree/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/dataset/cplusplus/problem_1) · [API fixture](https://github.com/1-1-Assessment-Detection/code-similarity-detection/tree/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/docs/api/examples) · Báo cáo mục 4 và 7 · [PRD và các KPI](01-prd-brd.md)
