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
  - Xóa hết các đoạn comment trong code. ✅
  - - Thực hiện tokenizing phần nội dung còn lại. ✅
  - Hash toàn bộ nội dung (input là nội dung đã được tokenize) ✅
  - So sánh dạng hash trùng 100% trên mã hash ✅
  - So sánh token ✅
    - Loại các bài trống không có gì. ✅
    - Log chi tiết tọa độ dòng cho các đoạn trùng ✅
  - So sánh sử dụng thuật toán AST 
  - Build gọi AI cho các case khó.
  - Sử dụng 2 đề bài cuối kỳ môn CTDL&GT để làm mẫu test.

### MỨC ĐỘ SỬ DỤNG AI
Mức 1: Sửa bề ngoài (hash token bắt được)
- Đổi tên biến, tên hàm, tên class.
- Đổi, thêm hoặc xóa comment.
- Đổi thụt lề, xuống dòng, dòng trống, vị trí dấu ngoặc {.
- Thêm hoặc xóa ngoặc thừa, ví dụ (a + b) thành a + b. Hash token có thể không bắt được vì token ngoặc khác nhau.
Mức 2: Sửa nhỏ trong câu lệnh (cần so độ giống)
- Đổi giá trị số hoặc chuỗi: 10 thành 20, đổi chữ trong thông báo cout.
- Đổi cách viết tương đương: i++ thành i += 1, a = a + b thành a += b.
- Đổi chiều so sánh: a < b thành b > a.
- Đổi kiểu dữ liệu: int thành long, vector thành array.
- Đảo thứ tự khai báo biến hoặc thứ tự case.
Mức 3: Sửa cấu trúc, giữ nguyên ý tưởng (khó, cần so token và AST)
- Đổi vòng lặp: for thành while hoặc do-while.
- Đổi if/else thành toán tử ? :, hoặc switch thành chuỗi if.
- Đổi đệ quy thành vòng lặp, hoặc ngược lại.
- Tách một đoạn thành hàm riêng, hoặc gộp hàm nhỏ vào hàm lớn.
- Đảo vị trí các hàm. Hàm tìm đoạn trùng đã xử lý được kiểu này.
- Dùng biến trung gian: return a + b thành int t = a + b; return t;.
Mức 4: Che giấu nặng
- Chèn code vô nghĩa: biến không dùng, hàm không bao giờ gọi, câu lệnh vô hiệu.
- Đổi cấu trúc dữ liệu: vector sang mảng, list sang tự cài danh sách liên kết.
- Viết lại hoàn toàn thuật toán theo ý tưởng giống nhau (rất khó bắt, nên đưa cho AI xem).
- Trộn nhiều bài: lấy hàm này của bạn A, hàm kia của bạn B.
Các tình huống cần tránh báo nhầm (hai bài giống nhau nhưng không phải đạo)
- Bài ngắn hoặc bài đơn giản, khó viết khác nhau.
- Giống nhau do đề bài và template ép buộc.
- Cùng dùng một cách giải kinh điển, như vòng lặp tìm max.
- Bài trống hoặc gần như trống.

Gợi ý tạo biến thể từ 5 bài AI của bạn. Với mỗi bài, bạn nên tạo khoảng 6 biến thể: một bài chỉ đổi tên (mức 1), một bài đổi giá trị và cách viết (mức 2), một bài đổi for sang while và tách hàm (mức 3), một bài chèn code thừa (mức 4), một bài trộn hai bài gốc, và một bài hoàn toàn khác để làm mốc “không đạo”. Cách này cho 30 bài có đáp án biết trước, đủ để đo hệ thống bắt được bao nhiêu phần trăm ở từng mức.

1. Mức nghi vấn bằng chữ và màu, thay cho số
Dùng 4 mức: Rất cao (đỏ), Cao (cam), Cần xem (vàng), Bình thường (không hiện).
Số phần trăm chỉ để hệ thống tự xếp mức, giảng viên không phải thấy nó.
Timeline của bạn đã có risk_level, nên hướng này khớp sẵn.
2. Danh sách “xem trước” đã sắp xếp
Màn hình đầu chỉ hiện các cặp đáng nghi, xếp từ nặng đến nhẹ, kèm một câu giải thích.
Ví dụ: “Hai bài giống hệt nhau, chỉ khác tên biến” hoặc “Hai bài có chung 3 hàm, một hàm bị đảo vị trí”.
Giảng viên không phải tự đọc 100 cặp, chỉ xem vài cặp đầu.
3. Bản đối chiếu hai bài cạnh nhau
Hai bài hiện song song, các đoạn trùng được tô cùng màu và nối bằng đường kẻ hai bên. Hàm tìm đoạn trùng của bạn đã trả sẵn tọa độ cho việc này.
Đây là bằng chứng dễ hiểu nhất, giảng viên nhìn là biết.
4. Gom nhóm các bài liên quan
Nếu 4 bài giống nhau thì hiện thành một nhóm, kèm nhận xét “bài này có vẻ là bản gốc, các bài còn lại là bản sao”.
Giảng viên đỡ phải xử lý từng cặp.
5. Giải thích bằng lời của AI
Với các cặp khó (đổi cấu trúc, che giấu), AI viết 2–3 câu: bài B làm gì khác bài A, và vì sao vẫn nghi là copy.
Giảng viên đọc câu đó sẽ tin và chấp nhận kết luận hơn là nhìn một con số.
6. Điều chỉnh theo từng đề
Đề cây AVL hay đề nào buộc phải giống thì mức giống nền cao. Mức 80% ở đề đó chưa chắc nghi vấn.
Nên đặt ngưỡng riêng cho từng đề, để giảng viên không bị báo nhầm hàng loạt. Việc này đã thấy rõ ở phép đo vừa rồi.
Đề xuất: làm theo thứ tự 1, 2 và 3 trước, vì đó là cách dùng chính. Mức 4, 5 và 6 làm thêm sau. Với 5 bài AI vừa có, bạn cũng có thể dùng chúng làm bản demo: cho giảng viên xem một cặp “rõ ràng là copy” cạnh một cặp “độc lập” và thấy hệ thống phân biệt được.
