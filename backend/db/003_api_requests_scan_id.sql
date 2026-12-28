-- Nối lượt gọi API với lượt quét nó tạo ra.
-- Chạy MỘT lần trên database hiện tại (sau 002_api_keys.sql), TRƯỚC khi chạy backend bản mới.
-- Ví dụ: psql "<chuỗi kết nối>" -v ON_ERROR_STOP=1 -f 003_api_requests_scan_id.sql

BEGIN;

-- Lượt quét do lượt gọi POST tạo ra, để trang Logs hiện số token AI. NULL = lượt gọi không tạo lượt quét.
ALTER TABLE api_requests ADD COLUMN scan_id uuid NULL REFERENCES scans (id) ON DELETE SET NULL;
CREATE INDEX ix_api_requests_scan_id ON api_requests (scan_id);

COMMIT;
