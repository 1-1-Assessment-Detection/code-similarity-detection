# Web Nhóm 1.2 (Code Similarity API)

Web riêng cho Nhóm 1.2: xem mức dùng API, tạo/đổi tên/thu hồi khóa API, đọc tài liệu API.
Ba mục: **Usage**, **API Keys**, **Tài liệu API**. Chưa có đăng nhập.

## Chạy lần đầu

1. Tạo bảng khóa API trong database (chạy một lần):

   ```bash
   psql -h localhost -p 5433 -U csd -d code_similarity -f src/backend/db/002_api_keys.sql
   ```

2. Chạy backend (cổng 5164):

   ```bash
   cd src/backend/CodeSimilarity.Api && dotnet run
   ```

3. Chạy web (cổng 5174, tự chuyển `/api` sang backend):

   ```bash
   cd app/web && npm install && npm run dev
   ```

   Backend ở địa chỉ khác: đặt `BACKEND_URL`, ví dụ `BACKEND_URL=http://localhost:5000 npm run dev`.

## Lệnh khác

| Lệnh | Dùng để |
|---|---|
| `npm test` | Chạy test các hàm định dạng |
| `npm run lint` | Kiểm tra code |
| `npm run build` | Đóng gói vào `dist/` |
| `npm run docs:sync` | Chép lại tài liệu khi API đổi: lấy Swagger từ backend đang chạy Development và các file trong `docs/api/examples`. Sau đó commit thư mục `src/docs-data/` |

## Ghi chú

- Khóa cũ cấu hình trong `appsettings` (`CSD-API-KEY:Key`) vẫn dùng được; trong Usage hiện là "Khóa cũ (cấu hình)".
- Khóa đầy đủ chỉ hiện một lần lúc tạo; database chỉ lưu mã băm.
- API `/api/v1/portal/*` chưa có đăng nhập: **không deploy công khai trước khi có đăng nhập.**
