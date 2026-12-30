# CLAUDE.md

## Tổng quan dự án
<!-- Dự án làm gì, cho ai, kết nối với Nhóm 1.2 thế nào -->
- Dự án này là một dự án triển khai một hệ thống check trùng lặp giữa các bài nộp của sinh viên.
- Hệ thống này được xây dựng phục vụ cho người dùng chính là giảng viên
- Hệ thống nào có triển khai thêm public API để nhóm 1.2 giao tiếp và xác thực thông qua X-API-KEY

## Tech stack
<!-- Backend, DB, Frontend, AI provider, phiên bản -->
  - Backend: C#· .NET 10 · ASP.NET Core Web API
  - Frontend: TypeScript · React · latests ver
  - DB: PostgreSQL
  - AI Provider: DeepSeek

## Cấu trúc thư mục
<!-- Mỗi thư mục chính chứa gì -->
- docs/: chứa các tài liệu đặc tả về dự án, db,...
- docs/api: chứa hợp đồng api thống nhất với nhóm 1.2 và cả của backend của hệ thống này 'có thể thay đổi'
- assets/logo: logo và biểu tượng dùng chung của dự án, luôn lấy logo từ đây (xem README trong thư mục).
- apps/: chứa mã nguồn của FE, gồm ba ứng dụng riêng.
- apps/web: trang chính cho giảng viên (quét bài, xem báo cáo).
- apps/developer: trang dành cho nhà phát triển (khóa API, mức dùng, tài liệu).
- apps/admin: trang quản trị (tài khoản, service, máy chủ), hiện chỉ có giao diện với dữ liệu mẫu, chưa có đăng nhập nên chưa đưa lên mạng.
- backend/: chứa mã nguồn của BE.

## Lệnh thường dùng
<!-- Build, chạy, test, migrate DB, chạy FE -->
- ```dotnet run``` dùng trong source backend
- ```npm run dev``` dùng trong apps/web (cổng 5173), apps/developer (cổng 5174) hoặc apps/admin (cổng 5175)

## Hợp đồng API với Nhóm 1.2
<!-- Endpoint, JSON mẫu, mã lỗi. Không được tự ý đổi -->
- Endpoint mẫu: tất cả nằm trong folder /docs/api/examples
- Mã lỗi: file nằm trong /docs/api/examples/ tên là http-status-codes.json

## Quy ước code
<!-- Đặt tên, tổ chức file, xử lý lỗi, logging -->
- Cách đặt tên: tên được
- Tổ chức file: không quá rườm rà, lang man, scope dự án nhỏ nên chỉ cần tối giản đơn giản.

## Quy tắc bắt buộc
<!-- Những điều AI luôn phải làm hoặc không được làm -->
- Luôn commit lên bằng tiếng việt nhưng kèm theo tiền tố. 
Ví dụ: feat(...): Thêm tính năng ... 
hoặc chore(...): thay đổi font chữ

## Cách làm việc với tôi
<!-- Hỏi trước khi làm gì, cách báo cáo, mức độ chi tiết khi giải thích -->
- Luôn đặt câu hỏi khi không rõ một vấn đề gì đó.
- Báo cáo ngắn gọn, văn báo cáo không được quá technical - hãy tưởng tượng bạn đang nói chuyện với sếp của bạn về việc bạn đã làm gì, thay đổi gì, có ý nghĩa gì, ...
- Giải thích ngắn gọn nhưng đầy đủ

## Tài liệu tham khảo
<!-- Link requirement, HLD, LLD, tài liệu thuật toán -->
HLD: docs/
