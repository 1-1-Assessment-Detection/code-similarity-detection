-- Khóa API do Nhóm 1.2 tự tạo ở khu vực API của web giảng viên, và sổ ghi từng lượt gọi API.
-- Chạy MỘT lần trên database hiện tại (sau 001_auth.sql), TRƯỚC khi chạy backend bản mới.
-- Ví dụ: psql "<chuỗi kết nối>" -v ON_ERROR_STOP=1 -f 002_api_keys.sql

BEGIN;

CREATE TABLE api_projects (
    id         uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
    name       text        NOT NULL UNIQUE,
    created_at timestamptz NOT NULL DEFAULT now()
);
INSERT INTO api_projects (name) VALUES ('Dự án mặc định'), ('Nhóm 1.2');

CREATE TABLE api_keys (
    id           uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
    name         text        NOT NULL,
    project_id   uuid        NOT NULL REFERENCES api_projects (id),
    public_id    text        NOT NULL UNIQUE,        -- mã theo dõi, hiện trên web
    key_hash     text        NOT NULL UNIQUE,        -- SHA-256 hex của khóa; không lưu khóa gốc
    prefix       text        NOT NULL,               -- 8 ký tự đầu, vd csd-7f3a
    last4        text        NOT NULL,
    created_at   timestamptz NOT NULL DEFAULT now(),
    last_used_at timestamptz NULL,
    revoked_at   timestamptz NULL                    -- khác NULL = đã thu hồi
);

CREATE TABLE api_requests (
    id          bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    api_key_id  uuid        NULL REFERENCES api_keys (id),  -- NULL = khóa cấu hình cũ
    method      text        NOT NULL,
    endpoint    text        NOT NULL,                       -- vd "GET /api/v1/similarity/scans/{scanId}"
    status_code integer     NOT NULL,
    created_at  timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX ix_api_requests_created_at ON api_requests (created_at);
CREATE INDEX ix_api_requests_api_key_id_created_at ON api_requests (api_key_id, created_at);

-- Khóa đã tạo lượt quét. NULL = khóa cấu hình cũ hoặc web giảng viên.
ALTER TABLE scans ADD COLUMN api_key_id uuid NULL REFERENCES api_keys (id);

COMMIT;
