# Thực nghiệm AI v1 — Tuần 2

Ứng dụng console C#/.NET 8 gọi AI **v1** để đánh giá một cặp bài nộp và trả về JSON
đúng ba trường. Thuộc sub-issue #29 (Issue tổng #25). Chỉ dùng thư viện chuẩn .NET;
`AiV1Experiment.Tests/` dùng xUnit và không gọi API thật.

| Mục | Giá trị |
| --- | --- |
| Phiên bản prompt | `v1` ([`prompt/system-prompt-v1.txt`](prompt/system-prompt-v1.txt)) |
| Đầu ra AI | `risk_level`, `matched_lines`, `ai_explanation` ([schema](prompt/output-schema.json)) |
| Model đã chạy | `deepseek-flash`, `thinking: disabled` (API trả phí) |
| Dữ liệu | [`pairs/pairs-acceptance.csv`](pairs/pairs-acceptance.csv): 5 cặp **nghiệm thu** từ #28; [`pairs/pairs-dev.csv`](pairs/pairs-dev.csv): 5 cặp phát triển tạm từ Tuần 1 |
| Chưa có | Self-check tự sửa, 3 công cụ tra cứu, tích hợp Backend/API |

> **Trạng thái:** đã chạy một lượt trên 5 cặp nghiệm thu (2026-12-02): định dạng
> đạt 5/5, mức rủi ro đúng 3/5. Chi tiết và lỗi thực nghiệm ở
> [mục 8](#8-ghi-nhận-lỗi-thực-nghiệm). Nhãn trong `pairs-dev.csv` chỉ là nhận định
> tạm của dev, không dùng để đánh giá chất lượng.

## Mục lục

1. [Cấu trúc thư mục](#1-cấu-trúc-thư-mục)
2. [Chạy nhanh](#2-chạy-nhanh)
3. [Cấu hình](#3-cấu-hình)
4. [Danh sách cặp và prompt](#4-danh-sách-cặp-và-prompt)
5. [Quy ước tọa độ dòng](#5-quy-ước-tọa-độ-dòng)
6. [Kết quả và chạy lại](#6-kết-quả-và-chạy-lại)
7. [Mã lỗi và mã thoát](#7-mã-lỗi-và-mã-thoát)
8. [Ghi nhận lỗi thực nghiệm](#8-ghi-nhận-lỗi-thực-nghiệm)

## 1. Cấu trúc thư mục

```text
experiments/week-02/ai-v1/
├── README.md
├── prompt/                     Prompt và schema, có phiên bản
│   ├── system-prompt-v1.txt
│   └── output-schema.json
├── pairs/                      Danh sách cặp đầu vào
│   └── pairs-dev.csv
├── AiV1Experiment/             Mã ứng dụng (mỗi file một nhóm trách nhiệm)
│   ├── Program.cs              Điểm vào: đọc tham số, gọi runner, đổi lỗi thành mã thoát
│   ├── Configuration.cs        Tham số CLI (Options) và cấu hình .env.local (EnvConfig)
│   ├── Inputs.cs               Đọc danh sách cặp, giải quyết đường dẫn, dựng prompt
│   ├── AiClient.cs             IChatClient và DeepSeekChatClient (gọi API)
│   ├── ResponseValidator.cs    Kiểm tra JSON và tọa độ dòng của phản hồi
│   └── ExperimentRunner.cs     Vòng chạy từng cặp, resume, ghi kết quả
├── AiV1Experiment.Tests/       Test xUnit, dùng client giả
└── results/<model>/            Kết quả chạy: <pair_id>.json và summary.csv
```

Cách chia này theo mẫu Tuần 1 (`experiments/week-NN/<phương pháp>/`): dữ liệu bài
nộp nằm ở `datasets/`, phân tích lỗi sau này đặt ở `docs/research/week-02/`.

## 2. Chạy nhanh

Chạy từ **thư mục gốc repo**.

**Kiểm tra offline (không tốn phí, không cần cấu hình):**

```powershell
dotnet test experiments/week-02/ai-v1/AiV1Experiment.Tests/AiV1Experiment.Tests.csproj
dotnet run --project experiments/week-02/ai-v1/AiV1Experiment
dotnet run --project experiments/week-02/ai-v1/AiV1Experiment -- --show-prompt DEV02
```

Lệnh thứ hai là **chạy khô**: liệt kê cặp, kiểm tra đường dẫn và số dòng, không đọc
`.env.local`, không gọi mạng, không tạo `results/`. Lệnh thứ ba in prompt sẽ gửi.

**Gọi AI thật (tốn phí, cần `.env.local`, xem [mục 3](#3-cấu-hình)):**

```powershell
dotnet run --project experiments/week-02/ai-v1/AiV1Experiment -- --run --only DEV02   # thử một cặp
dotnet run --project experiments/week-02/ai-v1/AiV1Experiment -- --run               # chạy cả danh sách
```

| Tham số | Tác dụng |
| --- | --- |
| `--run` | Gọi API thật. Không có thì chỉ chạy khô |
| `--pairs <csv>` | Danh sách cặp (mặc định `pairs/pairs-dev.csv`) |
| `--only <pair_id>` | Chỉ xử lý một cặp |
| `--show-prompt <pair_id>` | In prompt của một cặp rồi thoát, không gọi mạng |
| `--out <thư mục>` | Thư mục kết quả (mặc định `results/<model>`) |
| `--force` | Chạy lại các cặp được chọn, thay kết quả cũ của chính chúng |
| `--help`, `-h` | In cách dùng, thoát 0 |

`--pairs` và `--out` tương đối theo thư mục đang đứng, hoặc nhận đường dẫn tuyệt đối.
Không có `--run` thì `--out` và `--force` không ghi gì.

Build thủ công nếu cần: `dotnet restore` rồi `dotnet build ... --no-restore` cho từng
project (`AiV1Experiment/AiV1Experiment.csproj`, `AiV1Experiment.Tests/AiV1Experiment.Tests.csproj`).
Test chỉ tham chiếu `Microsoft.NET.Test.Sdk` 18.0.1, `xunit` 2.9.3 và
`xunit.runner.visualstudio` 3.1.5.

## 3. Cấu hình

Chỉ `--run` mới nạp `.env.local` ở thư mục gốc repo (file đã nằm trong `.gitignore`).
Biến môi trường có ưu tiên cao hơn file, kể cả khi đặt thành chuỗi rỗng. Không đọc
`.env`, không có endpoint hay model mặc định và không tự chuyển sang nhà cung cấp khác.

Ví dụ **tham khảo** cho DeepSeek (khóa dưới đây chỉ là chỗ điền):

```dotenv
AI_ENDPOINT=https://api.deepseek.com/chat/completions
AI_API_KEY=<điền khóa riêng; không commit>
AI_MODEL=deepseek-flash
AI_THINKING=disabled
AI_TIMEOUT_SECONDS=120
AI_MAX_TOKENS=4096
```

| Biến | Bắt buộc | Ý nghĩa |
| --- | --- | --- |
| `AI_ENDPOINT` | Có | Địa chỉ Chat Completions. Phải là HTTPS; HTTP chỉ cho `localhost`/`127.0.0.1` |
| `AI_API_KEY` | Có | Khóa API, được bỏ khoảng trắng hai đầu |
| `AI_MODEL` | Có | Tên model; mỗi model dùng một thư mục kết quả riêng |
| `AI_THINKING` | Không | `disabled` (mặc định) hoặc `enabled` |
| `AI_TIMEOUT_SECONDS` | Không | Số nguyên dương, mặc định 120 |
| `AI_MAX_TOKENS` | Không | Số nguyên dương, mặc định 4096 |

Request gồm `temperature: 0`, `response_format: {"type":"json_object"}`,
`stream: false`, `max_tokens` và `thinking: {"type": ...}`; không gửi
`reasoning_effort`. Không theo redirect. Khóa không bao giờ được in, log hay lưu, và
nội dung lỗi HTTP không được ghi lại.

File `.env.local` hỗ trợ `KEY=value`, dòng trống, comment cả dòng bắt đầu bằng `#` và
giá trị bọc nháy đơn hoặc đôi; không nội suy biến, không xử lý comment cuối dòng.

## 4. Danh sách cặp và prompt

CSV UTF-8, header bắt buộc `pair_id,path_a,path_b`; ba cột tùy chọn `expected_risk,level,reason`.

```csv
pair_id,path_a,path_b,expected_risk,level,reason
DEV01,datasets/week-01/original/solution-02.py,datasets/week-01/original/solution-04.py,low,,Dữ liệu phát triển tạm
```

- `pair_id` duy nhất, chỉ gồm chữ ASCII, số, `_`, `-`, bắt đầu bằng chữ hoặc số.
- Đường dẫn dùng `/`, **tương đối với thư mục gốc repo** (không phải thư mục CSV hay
  thư mục đang đứng). Root được tìm bằng cách đi lên từ vị trí binary đến thư mục có
  `.git` (cũng nhận `.git` là file trong worktree).
- File phải tồn tại và nằm trong repo sau khi resolve cả symlink; không nhận đường
  dẫn tuyệt đối. Từ chối thành phần bắt đầu bằng `.env` hoặc `.git`. Chỉ nhận
  `.py/.cpp/.c/.h/.java`, tối đa 200 KB.
- Các cột `expected_risk`, `level`, `reason` chỉ dùng để đối chiếu trong `summary.csv`.
- File bộ nghiệm thu từ #28 đặt tại `pairs/pairs-acceptance.csv` và chạy bằng
  `--pairs experiments/week-02/ai-v1/pairs/pairs-acceptance.csv`. `pairs-dev.csv`
  chỉ là dữ liệu phát triển tạm, giữ lại để chạy khô và kiểm thử trước khi có bộ nghiệm thu.

AI chỉ thấy: System Prompt (nạp nguyên văn từ `prompt/system-prompt-v1.txt`), dòng
`BÀI A có N dòng (to_line <= N)`, rồi hai bài dưới `=== BÀI A ===` / `=== BÀI B ===`,
mỗi dòng có tiền tố số dòng dạng `   1: code`. Tên file, `expected_risk`, `level`,
`reason` và mọi nhãn gợi ý **không** được đưa vào prompt. Code trong bài nộp được coi
là dữ liệu không đáng tin cậy và không bao giờ được thực thi.

## 5. Quy ước tọa độ dòng

`matched_lines` thuộc **BÀI A (`path_a`)**. Mỗi `{from_line, to_line}` là dòng đầu và
dòng cuối của **cùng một đoạn trong A**, đếm từ 1, tính cả hai đầu. Không ghép đầu
của A với cuối của B. Không có đoạn tương đồng thì trả `[]`. AI không được suy luận
chiều sao chép.

> Đây là **quy ước tạm của v1**, cần thống nhất khi tích hợp với Nhóm 1.2/Backend.

Cách đếm dòng: chuẩn hóa CRLF và CR thành LF rồi tách bằng LF, bỏ phần tử rỗng cuối
khi file kết thúc bằng newline; `\f` và U+2028 trong dòng không làm tăng số dòng.
Prompt và validator dùng chung cách đếm này.

[`prompt/output-schema.json`](prompt/output-schema.json) là JSON Schema draft 2020-12.
Validator C# tự kiểm tra bằng `System.Text.Json` (không cần thư viện schema), kiểm
thêm thứ tự khoảng và giới hạn số dòng bài A. Chỉ nhận số nguyên JSON (không bool,
float hay chuỗi số); giải thích phải là chuỗi có nội dung.

## 6. Kết quả và chạy lại

`--out` mặc định là `results/<model-slug>` (ví dụ `fake/model` thành `fake-model`).

| File | Nội dung |
| --- | --- |
| `<pair_id>.json` | pair, path A/B, model, thinking, `prompt_version` `v1`, thời điểm UTC, latency (giây), usage, `http_status`, `finish_reason`, `status`, `errors`, `raw_response`, `parsed` nếu parse được |
| `summary.csv` | `pair_id,status,errors,risk_level,matched_line_count,expected_risk,level,risk_match,latency_seconds,prompt_tokens,completion_tokens,reasoning_tokens,finish_reason` |

Ghi chú về `summary.csv`: `matched_line_count` đếm số dòng A duy nhất trong hợp các
khoảng hợp lệ (để trống nếu khoảng sai); `risk_match` là `true|false` khi có nhãn và
risk hợp lệ; usage thiếu thì để trống, không ước lượng. `finish_reason` lấy từ
`choices[0].finish_reason`, giá trị `length` nghĩa là JSON có thể bị cắt do `max_tokens`.

**Chạy lại (resume):** chạy lại đúng lệnh cũ. Cặp `ok` và `invalid` được bỏ qua
(`invalid` là lỗi định dạng của AI nên được tính vào kết quả); cặp `error` hoặc chưa
có kết quả được hỏi lại ở lượt sau. Không tự retry trong cùng lượt và không gửi lỗi
validator lại cho AI. `--force` chạy lại mọi cặp được chọn.

**Bảo vệ kết quả:**
- Mỗi cặp được ghi ngay sau khi xong (qua file tạm rồi thay thế), nên một cặp lỗi
  không làm mất cặp khác.
- Script dừng trước khi gọi API nếu thư mục có kết quả của model khác, nếu `pair_id`
  cũ đổi path A/B, hoặc nếu `thinking`/`prompt_version` khác cấu hình hiện tại. Khi
  đổi prompt, dữ liệu hay cấu hình, dùng `--out` mới để không trộn lượt chạy.
- HTTP 401/402/403/429 được lưu rồi dừng cả lượt; summary đánh dấu cặp chưa xử lý là
  `error` / `missing_result`. Với `--only`, summary chỉ phản ánh các cặp được chọn.
- `raw_response` giữ nguyên nội dung AI, trừ khi provider phản chiếu API key: khi đó
  chuỗi khóa được thay bằng `[REDACTED]`.

`results/` **không** bị gitignore; nhóm quyết định có commit kết quả hay không.

## 7. Mã lỗi và mã thoát

**Mã lỗi của validator** (phản hồi AI không hợp lệ, status `invalid`; chỉ ghi nhận,
chưa có vòng Self-check tự gửi lỗi lại cho AI):

| Mã | Ý nghĩa |
| --- | --- |
| `empty_response` | Phản hồi rỗng hoặc chỉ khoảng trắng (status `error`) |
| `invalid_json` | Không parse được JSON, gồm NaN/Infinity và khóa trùng |
| `not_object` | JSON không phải đối tượng |
| `markdown_wrapped` | Bọc Markdown hoặc có lời dẫn ngoài JSON; vẫn thử parse |
| `missing_field:<tên>` | Thiếu trường bắt buộc |
| `extra_field:<tên>` | Có trường ngoài ba trường quy định |
| `invalid_risk_level` | Không thuộc `low`/`medium`/`high` |
| `invalid_matched_lines` | Không phải mảng, hoặc phần tử sai hai trường/sai kiểu số nguyên |
| `line_range_invalid` | Đầu hoặc cuối nhỏ hơn 1, hoặc `from_line > to_line` |
| `line_out_of_range` | `to_line` vượt số dòng bài A |
| `invalid_explanation` | Giải thích không phải chuỗi có nội dung |

Lỗi vận chuyển/API được ghi riêng với status `error` và được thử lại ở lượt sau:
`network_error`, `http_<mã>`, `api_error`, `invalid_api_response`, `unexpected_error`
(không lưu nội dung exception).

**Mã thoát:**

| Mã | Ý nghĩa |
| --- | --- |
| 0 | Chạy khô thành công, hoặc mọi cặp được chọn đã có kết quả `ok`/`invalid`; cũng dùng cho `--help` |
| 2 | HTTP 401/402/403/429 (kể cả `error.code` 429 trong HTTP 200) làm dừng lượt, hoặc tham số CLI sai cú pháp |
| 3 | Còn cặp `error`/thiếu, hoặc lỗi cấu hình, đầu vào, lưu kết quả |

## 8. Ghi nhận lỗi thực nghiệm

### 8.1. Lượt chạy nghiệm thu

| Mục | Giá trị |
| --- | --- |
| Ngày chạy | 2026-12-02 (UTC) |
| Dữ liệu | [`pairs/pairs-acceptance.csv`](pairs/pairs-acceptance.csv) (5 cặp, #28) |
| Model / cấu hình | `deepseek-flash`, `thinking: disabled`, `temperature: 0`, prompt `v1` |
| Kết quả | [`results/deepseek-flash/`](results/deepseek-flash/) (`summary.csv` và `<pair_id>.json`) |
| Số lượt | 1 lượt, chưa chạy lặp để kiểm tra độ ổn định |
| Token | 5.683 prompt + 846 completion cho 5 cặp |
| Thời gian | 1,45–2,45 giây mỗi cặp |

| Cặp | Mức sao chép | Kỳ vọng | AI trả | Khớp | `matched_lines` (bài A) | Nhận xét |
| --- | --- | --- | --- | --- | --- | --- |
| ACC01 | Tự làm độc lập | low | low | ✅ | 6–8 | Chỉ ra đúng đoạn trùng `if n <= 2: return 0` và coi là trùng thông dụng |
| ACC02 | 1 | high | **low** | ❌ | 1–19 | Bỏ sót: hai bài gần như nguyên văn nhưng AI cho là "cài đặt chuẩn, kinh điển" |
| ACC03 | 2 | high | high | ✅ | 1–19 | Nêu đúng các cặp tên bị đổi (`arr→flags`, `cnt→ans`, …) |
| ACC04 | 3 | high | high | ✅ | 1–35 | Kết luận đúng, nhưng mô tả ngược bài nào đổi `for`/`while` |
| ACC05 | 4 | high | medium | ❌ | 4–28 | Nhận ra cấu trúc rất giống nhưng hạ mức vì khác cách cài đặt |

**Tổng hợp:** định dạng JSON đạt 5/5 (không có lỗi validator, `finish_reason` đều là
`stop`, mọi khoảng dòng nằm trong bài A); mức rủi ro khớp 3/5; 2 ca bỏ sót bài sao
chép, không có ca báo nhầm bài tự làm.

### 8.2. Lỗi thực nghiệm

1. **Bỏ sót sao chép Mức 1 (ACC02, nghiêm trọng).** `copy-06-level-1.py` và
   `solution-06.py` chỉ khác nhau một dòng (gộp `if n <= 2: return 0`) sau khi bỏ dòng
   trống và comment, nhưng AI trả `low` dù đánh dấu trùng toàn bộ dòng 1–19.
   *Giả thuyết:* prompt v1 nhấn mạnh "không coi cùng thuật toán là đủ để kết luận rủi ro
   cao" nhưng không có quy tắc ngược lại cho code gần như nguyên văn, nên model nghiêng
   về bỏ sót khi thuật toán phổ biến.
2. **Hạ mức ca viết lại giữ ý tưởng (ACC05).** Mức 4 là ca khó; AI liệt kê đủ chi tiết
   đặc thù (hàm phụ tạo sàng nhỏ, `math.isqrt(n-1)`, sàng từ `p*p`) nhưng vẫn chọn
   `medium` vì khác `bytearray`/`array` và cách gán slice.
3. **Mô tả sai chiều thay đổi (ACC04, nhẹ).** Giải thích nói "Bài B chuyển while sang
   for", trong khi bài A (bản sao) mới là bài dùng `while`. Không ảnh hưởng
   `risk_level` nhưng giải thích chưa chính xác.

### 8.3. Hướng xử lý đề xuất (chưa thực hiện)

- Giữ nguyên prompt v1, nhãn kỳ vọng và kết quả lượt này để làm mốc so sánh.
- Chạy lặp ACC02 và ACC05 (`--force`, `--out` riêng) để xem lỗi có ổn định không.
- Không sửa v1 để "chữa" ACC02: theo mục 4 tài liệu yêu cầu, v1 là bản thô của
  Phương án B, còn `v2` → `v3` thuộc Phương án C (lọc code mẫu + Lớp 1 + công cụ tra
  cứu + Self-check), ngoài phạm vi #25. Khi làm v2, đưa vào quy tắc "code gần như
  nguyên văn hoặc chỉ khác định dạng, comment, tên biến thì là `high` dù thuật toán phổ
  biến", lưu thành file prompt riêng, chạy với `--out` mới và so với v1 trên cùng dữ liệu.
