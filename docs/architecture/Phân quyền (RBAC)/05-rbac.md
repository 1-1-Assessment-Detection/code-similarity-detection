# Phân quyền — Người dùng, dịch vụ tích hợp và phạm vi bài tập

**Trạng thái tại `ce87dc5`:** hai controller cùng kiểm tra một khóa cấu hình qua `ApiKeyFilter`. Web đi qua proxy Vite phía máy chủ. Backend chưa có tài khoản người dùng, bảng gán vai trò hoặc kiểm tra quyền sở hữu phiên. Figma đã có các màn Tài khoản. Ma trận dưới đây là thiết kế đề xuất khi nhóm đưa tính năng đó vào phạm vi.

## Ranh giới truy cập hiện có

| Thành phần | Kiểm soát hiện có | Ý nghĩa đối với bản demo |
|---|---|---|
| Trình duyệt → proxy phát triển | Frontend gọi `/api`. Dev proxy gắn `X-API-Key` từ biến `CSD_API_KEY` | Người dùng web có thể gọi các chức năng proxy cho phép. Khóa dịch vụ chưa xác định giảng viên nào đang thao tác |
| Proxy / Nhóm 1.2 → API | Filter so sánh header với `CSD-API-KEY:Key`. Sai/thiếu khóa trả 401 | Cùng một khóa bảo vệ cả `scans` và `analyze`. Bản hiện tại thiếu giới hạn quyền theo client |
| Controller → Postgres | Lọc theo nguồn `api` hoặc `upload` và mã phiên. Truy vấn compare xác nhận bài thuộc phiên | Các phiên cùng nguồn chưa được phân tách theo giảng viên hay nhóm tích hợp |
| Dữ liệu báo cáo | Compare trả mã đã che template/comment. DB có mã bài nộp gốc | Khi có nhiều giảng viên, cần kiểm tra phạm vi cả ở danh sách, báo cáo và truy xuất mã |

## Ma trận mục tiêu

“Được giao” là bài tập/phiên mà hệ thống gán cho danh tính hiện tại. “Của client” là phiên phát sinh từ danh tính dịch vụ đã xác thực. Dấu “—” biểu thị từ chối theo mặc định.

| Hành động | Khách | Giảng viên | Dịch vụ Nhóm 1.2 | Vận hành |
|---|---|---|---|---|
| Xem hướng dẫn chung, đăng ký/đăng nhập | Có | Có | — | Có nếu cần |
| Tạo phiên ZIP | — | Bài tập được giao | — | — |
| Xem danh sách ZIP, bảng xếp hạng | — | Phiên được giao | — | — |
| Xem code hai bài và đồ thị | — | Phiên được giao | — | — |
| Gửi phiên JSON qua POST /scans | — | — | Bài tập được cấp cho client | — |
| Poll kết quả JSON | — | — | Phiên của client | — |
| Mở báo cáo theo URL | — | Phiên được giao | Chuyển URL cho người dùng đã xác thực | — |
| Đọc chỉ số, trạng thái tác vụ và log kỹ thuật đã lọc | — | — | — | Có |
| Triển khai, rollback, luân chuyển khóa | — | — | — | Theo quyền môi trường của người trực |

Sinh viên là chủ thể dữ liệu trong bài nộp. Phạm vi hiện tại chưa có cổng tự xem các bài khác. Nếu cần chia sẻ bằng chứng với một sinh viên, hai nhóm phải chốt phần mã được xem, người phê duyệt và thời hạn truy cập.

## Cách thực thi đề xuất

1. Xác thực phiên web phía server. Đăng ký tạo tài khoản chờ cấp quyền nếu chưa có lời mời / phân công. Vai trò và danh sách bài tập lấy từ nguồn tin cậy phía server.
2. Cấp danh tính riêng cho proxy web và client tích hợp. Ràng buộc khóa với môi trường, trạng thái hiệu lực và nhóm endpoint. Khi tạo scan, ghi chủ sở hữu hoặc client nguồn cùng mã bài tập. Các phiên cũ thiếu chủ sở hữu chờ gán có kiểm soát.
3. Áp chính sách trong API cho từng yêu cầu. Lọc danh sách ngay ở truy vấn DB. Khi compare, kiểm tra quyền đọc scan và cả hai submission thuộc scan trước khi lấy mã. Áp cùng chính sách cho deep link báo cáo.
4. Ghi thời gian, tác nhân, hành động, tài nguyên và kết quả khi cấp/thu hồi quyền, truy cập mã nguồn hoặc đổi khóa. Loại khóa, mật khẩu và nội dung bài khỏi log.
5. Khi đổi khóa, phát hành khóa mới phía máy chủ, chuyển client, kiểm tra bằng thao tác đọc rồi thu hồi khóa cũ. Nếu cần đổi không gián đoạn, phải bổ sung cơ chế hai khóa có thời gian chồng lấn.

## Ca nghiệm thu quyền

| ID | Chuẩn bị và thao tác | Kỳ vọng |
|---|---|---|
| ACL-01 | Gửi request với khóa rỗng/sai | 401, không trả dữ liệu. Đây là cơ chế đã có |
| ACL-02 | GV A và B phụ trách hai bài tập khác nhau. A mở danh sách rồi dùng URL phiên của B | Danh sách chỉ có phiên được giao. Truy vấn ngoài phạm vi bị từ chối |
| ACL-03 | GV có quyền phiên A yêu cầu một submission thuộc phiên B | API từ chối, không trả mã nguồn dù tên bài tồn tại |
| ACL-04 | Client Nhóm 1.2 gửi JSON rồi gọi endpoint ZIP hoặc đọc phiên của client khác | Chỉ tạo/đọc phiên JSON đúng phạm vi đã cấp |
| ACL-05 | Kỹ thuật viên mở dashboard vận hành và thử mở mã bài | Đọc được chỉ số dịch vụ, bị từ chối ở nội dung bài |
| ACL-06 | Thu hồi tài khoản hoặc khóa và thử lại bằng phiên đã cấp | Chính sách thu hồi có hiệu lực theo thời hạn đã chốt, nhật ký đủ để tra cứu |

Với chính sách mục tiêu, 401 cho danh tính không hợp lệ, 403 cho danh tính hợp lệ thiếu quyền. Với mã phiên riêng tư, hai nhóm có thể chốt 404 thống nhất để tránh tiết lộ sự tồn tại. Các ca ACL-02 đến ACL-06 cần nghiệm thu khi có triển khai phân quyền.

**Nguồn:** [ApiKeyFilter](https://github.com/1-1-Assessment-Detection/code-similarity-detection/blob/ce87dc5513cbc2c3d41b4b2e6cbd84f0a53c1b70/src/backend/CodeSimilarity.Api/Filters/ApiKeyFilter.cs) · [OWASP — Authorization](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html) · [Runbook](08-devops-runbook.md)
