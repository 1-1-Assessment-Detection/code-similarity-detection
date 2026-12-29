-- Vai trò tài khoản. Chỉ developer và admin vào được trang nhà phát triển.
-- Chạy MỘT lần trên database hiện tại (sau 003_api_requests_scan_id.sql), TRƯỚC khi chạy backend bản mới.
-- Ví dụ: psql "<chuỗi kết nối>" -v ON_ERROR_STOP=1 -f 004_user_role.sql
--
-- Cấp quyền bằng tay (khi chưa có trang admin):
--   UPDATE users SET role = 'developer' WHERE email = 'ten@gmail.com';

BEGIN;

ALTER TABLE users ADD COLUMN role text NOT NULL DEFAULT 'user'
    CHECK (role IN ('user', 'developer', 'admin'));

COMMIT;
