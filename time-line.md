# Timeline dự án Code Similarity Detection

## 11/12
- Thiết kế lại HLD cho toàn bộ dự án ✅

## 12/12
- Tách template_code giữ đúng số dòng gốc 
  - Tokenizing toàn bộ các file nộp để so sánh với template code.
  - Xác định tọa độ vùng template trong bài nộp ✅
    - Thuật toán: Sử dụng nội dung đã được tokenized ✔️
    - AI (chỉ chạy các file tt không tìm ra): Sử dụng nội dung raw ✔️
  - Thiết kế cơ chế chống prompt injection ✅
- Thiết kế DB, làm 2 API trả dữ liệu mẫu và X-API-Key
  - Thiết kế DB ✅
  - Thiết kế dto cho request và response. ✅
  - Thêm xác thực API KEY ✅
- Thiết kế wireframe figma ✅
- Implement giao diện trên web ✅
- Kết nối database đã deploy vào BE ✅
- test thủ công luồng xử lý detect template code và che teplate ✅

## 13/12
- Luồng xử lý scan
  - Che code template dựa vào tọa độ thuật toán & Gọi AI ✅
  - Xóa hết các đoạn comment trong code.
  - Hash toàn bộ nội dung
  - Thực hiện tokenizing phần nội dung còn lại.
  - So sánh token
  - So sánh sử dụng thuật toán AST
  - Build thuật toán nhận diện code trùng lặp giữa cặp bài
    - So sánh độ lệch giữa các file raw với nhau (Cho các bài có lượng token ít)
  - Build gọi AI cho các case khó.
  - Sử dụng 2 đề bài cuối kỳ môn CTDL&GT để làm mẫu test.
