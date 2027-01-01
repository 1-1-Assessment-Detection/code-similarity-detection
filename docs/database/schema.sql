-- Cấu trúc database (xuất từ Neon, chỉ gồm schema public, không có dữ liệu)

CREATE TYPE ai_status AS ENUM ('skipped', 'pending', 'done', 'failed');
CREATE TYPE risk_level AS ENUM ('low', 'medium', 'high');
CREATE TYPE scan_language AS ENUM ('python', 'cpp');
CREATE TYPE scan_source AS ENUM ('api', 'upload');
CREATE TYPE scan_status AS ENUM ('queued', 'processing', 'done', 'failed');

CREATE TABLE ai_attempts (
  id uuid DEFAULT gen_random_uuid() NOT NULL,
  pair_match_id uuid NOT NULL,
  prompt_version character varying(16) NOT NULL,
  attempt_no integer NOT NULL,
  tool_calls jsonb,
  raw_response text,
  validation_error text,
  prompt_tokens integer,
  completion_tokens integer,
  latency_ms integer,
  created_at timestamp with time zone DEFAULT now() NOT NULL,
  CONSTRAINT "PK_ai_attempts" PRIMARY KEY (id)
);

CREATE TABLE pair_matches (
  id uuid DEFAULT gen_random_uuid() NOT NULL,
  scan_id uuid NOT NULL,
  submission_a_id uuid NOT NULL,
  submission_b_id uuid NOT NULL,
  layer1_score numeric(5,2) NOT NULL,
  segments jsonb DEFAULT '[]'::jsonb NOT NULL,
  ai_status ai_status DEFAULT 'skipped'::ai_status NOT NULL,
  risk_level risk_level,
  -- % chép do AI tự chấm, NULL = AI chưa chấm (006_pair_matches_ai_score.sql)
  ai_score integer,
  ai_explanation text,
  created_at timestamp with time zone DEFAULT now() NOT NULL,
  updated_at timestamp with time zone DEFAULT now() NOT NULL,
  CONSTRAINT "PK_pair_matches" PRIMARY KEY (id),
  CONSTRAINT "CK_pair_matches_submission_order" CHECK ((submission_a_id < submission_b_id)),
  CONSTRAINT "CK_pair_matches_ai_score" CHECK (ai_score BETWEEN 0 AND 100)
);

CREATE TABLE scans (
  id uuid DEFAULT gen_random_uuid() NOT NULL,
  public_id character varying(64) NOT NULL,
  source scan_source NOT NULL,
  assignment_id character varying(64),
  language scan_language NOT NULL,
  template_code text,
  status scan_status DEFAULT 'queued'::scan_status NOT NULL,
  error_message text,
  pipeline_config jsonb,
  created_at timestamp with time zone DEFAULT now() NOT NULL,
  started_at timestamp with time zone,
  finished_at timestamp with time zone,
  CONSTRAINT "PK_scans" PRIMARY KEY (id)
);

CREATE TABLE submissions (
  id uuid DEFAULT gen_random_uuid() NOT NULL,
  scan_id uuid NOT NULL,
  external_id character varying(64) NOT NULL,
  student_id character varying(64) NOT NULL,
  source_code text NOT NULL,
  line_count integer NOT NULL,
  parse_failed boolean DEFAULT false NOT NULL,
  created_at timestamp with time zone DEFAULT now() NOT NULL,
  CONSTRAINT "PK_submissions" PRIMARY KEY (id)
);

ALTER TABLE ai_attempts ADD CONSTRAINT "FK_ai_attempts_pair_matches_pair_match_id" FOREIGN KEY (pair_match_id) REFERENCES pair_matches(id) ON DELETE CASCADE;
ALTER TABLE pair_matches ADD CONSTRAINT "FK_pair_matches_scans_scan_id" FOREIGN KEY (scan_id) REFERENCES scans(id) ON DELETE CASCADE;
ALTER TABLE pair_matches ADD CONSTRAINT "FK_pair_matches_submissions_submission_a_id" FOREIGN KEY (submission_a_id) REFERENCES submissions(id) ON DELETE RESTRICT;
ALTER TABLE pair_matches ADD CONSTRAINT "FK_pair_matches_submissions_submission_b_id" FOREIGN KEY (submission_b_id) REFERENCES submissions(id) ON DELETE RESTRICT;
ALTER TABLE submissions ADD CONSTRAINT "FK_submissions_scans_scan_id" FOREIGN KEY (scan_id) REFERENCES scans(id) ON DELETE CASCADE;

CREATE UNIQUE INDEX "IX_ai_attempts_pair_match_id_attempt_no" ON public.ai_attempts USING btree (pair_match_id, attempt_no);
CREATE INDEX "IX_ai_attempts_prompt_version" ON public.ai_attempts USING btree (prompt_version);
CREATE INDEX "IX_pair_matches_scan_id_layer1_score" ON public.pair_matches USING btree (scan_id, layer1_score);
CREATE INDEX "IX_pair_matches_scan_id_submission_a_id" ON public.pair_matches USING btree (scan_id, submission_a_id);
CREATE UNIQUE INDEX "IX_pair_matches_scan_id_submission_a_id_submission_b_id" ON public.pair_matches USING btree (scan_id, submission_a_id, submission_b_id);
CREATE INDEX "IX_pair_matches_scan_id_submission_b_id" ON public.pair_matches USING btree (scan_id, submission_b_id);
CREATE INDEX "IX_pair_matches_submission_a_id" ON public.pair_matches USING btree (submission_a_id);
CREATE INDEX "IX_pair_matches_submission_b_id" ON public.pair_matches USING btree (submission_b_id);
CREATE UNIQUE INDEX "IX_scans_public_id" ON public.scans USING btree (public_id);
CREATE INDEX "IX_scans_status" ON public.scans USING btree (status);
CREATE UNIQUE INDEX "IX_submissions_scan_id_external_id" ON public.submissions USING btree (scan_id, external_id);

-- Đăng ký / đăng nhập (xem backend/db/001_auth.sql)

CREATE TABLE users (
    id             uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
    name           text        NULL,                       -- họ và tên
    email          text        NOT NULL UNIQUE,            -- luôn lưu chữ thường
    email_verified boolean     NOT NULL DEFAULT false,
    password_hash  text        NULL,                       -- bcrypt; NULL nếu chỉ đăng nhập Google
    created_at     timestamptz NOT NULL DEFAULT now(),
    -- developer / admin mới vào được trang nhà phát triển (004_user_role.sql)
    role           text        NOT NULL DEFAULT 'user' CHECK (role IN ('user', 'developer', 'admin'))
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

-- Khóa API và sổ ghi lượt gọi (002_api_keys.sql, 005_api_keys_user_id.sql)
CREATE TABLE api_keys (
    id           uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
    name         text        NOT NULL,
    user_id      uuid        NULL REFERENCES users (id),  -- tài khoản sở hữu; NULL = khóa tạo trước 005
    public_id    text        NOT NULL UNIQUE,        -- mã theo dõi, hiện trên web
    key_hash     text        NOT NULL UNIQUE,        -- SHA-256 hex của khóa; không lưu khóa gốc
    prefix       text        NOT NULL,               -- 8 ký tự đầu, vd csd-7f3a
    last4        text        NOT NULL,
    created_at   timestamptz NOT NULL DEFAULT now(),
    last_used_at timestamptz NULL,
    revoked_at   timestamptz NULL                    -- khác NULL = đã thu hồi
);

CREATE INDEX ix_api_keys_user_id ON api_keys (user_id);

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

-- Lượt quét do lượt gọi POST tạo ra, để trang Logs hiện số token AI. NULL = lượt gọi không tạo lượt quét.
ALTER TABLE api_requests ADD COLUMN scan_id uuid NULL REFERENCES scans (id) ON DELETE SET NULL;
CREATE INDEX ix_api_requests_scan_id ON api_requests (scan_id);
