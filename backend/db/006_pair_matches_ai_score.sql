-- Phần trăm chép do AI tự chấm, để so với điểm thuật toán (layer1_score).
-- Chạy MỘT lần trên database hiện tại (sau 005_api_keys_user_id.sql), TRƯỚC khi chạy backend bản mới.
-- Ví dụ: psql "<chuỗi kết nối>" -v ON_ERROR_STOP=1 -f 006_pair_matches_ai_score.sql

BEGIN;

-- NULL = cặp không gửi AI, hoặc được chấm trước khi có bản này.
ALTER TABLE pair_matches ADD COLUMN ai_score integer NULL
  CONSTRAINT "CK_pair_matches_ai_score" CHECK (ai_score BETWEEN 0 AND 100);

COMMIT;
