-- Khóa API gắn với tài khoản tạo ra nó, không còn khái niệm "dự án".
-- Chạy MỘT lần trên database hiện tại (sau 004_user_role.sql), TRƯỚC khi chạy backend bản mới.
-- Ví dụ: psql "<chuỗi kết nối>" -v ON_ERROR_STOP=1 -f 005_api_keys_user_id.sql
--
-- Khóa tạo trước bản này giữ user_id = NULL: vẫn gọi API được, nhưng không hiện trong danh sách khóa của ai.
-- Muốn thu hồi thì làm bằng tay: UPDATE api_keys SET revoked_at = now() WHERE public_id = '...';

BEGIN;

ALTER TABLE api_keys ADD COLUMN user_id uuid NULL REFERENCES users (id);
CREATE INDEX ix_api_keys_user_id ON api_keys (user_id);

ALTER TABLE api_keys DROP COLUMN project_id;
DROP TABLE api_projects;

COMMIT;
