-- Đăng ký / đăng nhập.
-- Chạy MỘT lần trên database hiện tại, TRƯỚC khi chạy backend bản mới.
-- Ví dụ: psql "<chuỗi kết nối>" -v ON_ERROR_STOP=1 -f 001_auth.sql

BEGIN;

CREATE TABLE users (
    id             uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
    name           text        NULL,                       -- họ và tên
    email          text        NOT NULL UNIQUE,            -- luôn lưu chữ thường
    email_verified boolean     NOT NULL DEFAULT false,
    password_hash  text        NULL,                       -- bcrypt; NULL nếu chỉ đăng nhập Google
    created_at     timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE user_identities (
    id               uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id          uuid NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    provider         text NOT NULL,                        -- 'google'
    provider_user_id text NOT NULL,                        -- claim "sub" của Google
    UNIQUE (provider, provider_user_id)
);

CREATE INDEX ix_user_identities_user_id ON user_identities (user_id);

-- Chủ của lượt quét. NULL = quét không đăng nhập (kể cả dữ liệu cũ) hoặc do Nhóm 1.2 gửi qua API.
ALTER TABLE scans ADD COLUMN user_id uuid NULL REFERENCES users (id);

CREATE INDEX ix_scans_user_id_created_at ON scans (user_id, created_at DESC);

COMMIT;
