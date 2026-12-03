# Báo cáo kiểm thử script AI v1 (#30)

## Thông tin chung

- **Nhánh:** `feat/week-02-ai-v1`
- **Commit kiểm thử:** `5c70dd9`; kiểm tra lại `BUG-01` sau khi sửa ở `cf5c5d3`.
- **Máy kiểm thử:** Windows, .NET SDK `11.0.100`, runtime `10.0.15` (chưa có runtime `.NET 8.0`).
- **Ghi chú:**
  - `dotnet restore` và `dotnet build` chạy bình thường trên máy (`0` lỗi, `0` cảnh báo).
  - Khi chạy `dotnet test` / `dotnet run` thì báo thiếu `.NET 8.0`; bật thêm `DOTNET_ROLL_FORWARD=Major` vẫn bị chặn lúc nạp `AiV1Experiment.dll` (`An Application Control policy has blocked this file (0x800711C7)`).
  - Do chưa chạy được file `.dll` trên máy này nên bộ test xUnit có sẵn **chưa có kết quả pass**, các ca kiểm tra lệnh/CLI dưới đây chủ yếu dựa trên đọc code; phần 5 cặp chính thức sẽ đối chiếu thẳng trên các file kết quả đã chạy ở commit `5c70dd9`.
  - Kiểm tra lại sau khi sửa `BUG-01` (commit `cf5c5d3`): với `DOTNET_ROLL_FORWARD=Major`, `dotnet test` chạy được và pass `72/72`, `dotnet run` chạy được (PowerShell, không bị chặn `.dll`). Kết quả `TC02` ở bảng dưới là lần kiểm thử gốc ở `5c70dd9`.
  - Không đưa API key vào báo cáo.

---

## Bảng kết quả kiểm thử

### 1. Kiểm tra cấu hình và chạy theo README

| Mã test | Trường hợp kiểm tra | Kết quả mong đợi | Kết quả thực tế | Đạt/Không đạt | Issue lỗi |
| --- | --- | --- | --- | --- | --- |
| `TC01` | Chạy `dotnet restore` và `dotnet build` cho 2 project theo README | Build xong cả `AiV1Experiment` và `AiV1Experiment.Tests`, không lỗi | Chạy thực tế trên máy: build pass cả 2 project (`0` lỗi, `0` cảnh báo) | Đạt | - |
| `TC02` | Chạy `dotnet test` và `dotnet run` đúng lệnh trong README trên máy chỉ có `.NET 10/11` | Chạy được test và chạy khô theo hướng dẫn | Báo thiếu `.NET 8.0`; bật `DOTNET_ROLL_FORWARD=Major` bị lỗi `FileLoadException: An Application Control policy has blocked this file (0x800711C7)` khi nạp `AiV1Experiment.dll` | Chưa chạy được (môi trường) | - |
| `TC03` | Đọc file `.env.local`, ưu tiên biến môi trường hệ thống và che API key (`Configuration.cs`, `ExperimentRunner.cs`) | `.env.local` chỉ điền biến chưa có, không đè biến môi trường; không ghi key thật ra log/file | Đọc code `Configuration.cs:66-93` và `ExperimentRunner.cs:155-166`: biến môi trường ghi đè `.env.local`, khi lưu JSON thì `ResultStore.Write` thay key (kể cả đã escape) bằng `[REDACTED]` (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC04` | Chạy khô mặc định (không truyền `--run`) và truyền `--help` (`Program.cs`, `ExperimentRunner.cs`) | Chạy khô không gọi API, thoát mã `0`; `--help` in hướng dẫn rồi thoát `0` | Đọc code `Program.cs` và `ExperimentRunner.cs`: phần đọc cấu hình API nằm sau nhánh `if (!options.Run) return 0;` (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC05` | Truyền chung `--show-prompt <pair_id>` với `--run` (`ExperimentRunner.cs:94-116`) | Theo README, `--show-prompt` chỉ in prompt để xem rồi dừng, không gọi API | Đọc code `ExperimentRunner.cs:94-109`: in prompt xong không `return 0;`, nên nếu có thêm `--run` sẽ chạy tiếp xuống phần gọi API | Không đạt ở `5c70dd9` (đọc code); đã sửa ở `cf5c5d3`, kiểm tra lại: Đạt | BUG-01 (#29) |

### 2. Kiểm tra đọc danh sách cặp, mã nguồn và đầu vào lỗi

| Mã test | Trường hợp kiểm tra | Kết quả mong đợi | Kết quả thực tế | Đạt/Không đạt | Issue lỗi |
| --- | --- | --- | --- | --- | --- |
| `TC06` | Đọc file CSV hợp lệ (`pairs-dev.csv`, `pairs-acceptance.csv`) và đếm dòng | Đọc đủ cột UTF-8, đếm dòng thống nhất giữa prompt và validator | Đọc `Inputs.cs:65-91, 139-144`: đọc đúng UTF-8, hỗ trợ ô có dấu phẩy trong ngoặc kép, đếm dòng thống nhất (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC07` | Dựng prompt gửi cho AI | Đánh số dòng cho 2 bài, không đưa `expected_risk`, `level`, `reason` vào prompt | Đọc `Inputs.cs:147-154`: chỉ lấy nội dung 2 bài để dựng prompt, không lộ các cột nhãn (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC08` | Thiếu file mã nguồn trong CSV | Báo lỗi và dừng, không gọi API | Đọc `Inputs.cs:42-43` và `Program.cs:20-24`: kiểm tra file tồn tại, thiếu thì báo lỗi và thoát mã `3` (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC09` | Đường dẫn sai hoặc nhạy cảm (`\`, tuyệt đối, `../`, symlink ra ngoài repo, `.env*`, `.git`, sai đuôi, > 200 KB) | Chặn không cho đọc file | Đọc `Inputs.cs:27-49`: có check đủ các ca trên, chỉ nhận `.py/.cpp/.c/.h/.java` tối đa 200 KB (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC10` | CSV thiếu cột bắt buộc (`pair_id`/`path_a`/`path_b`), rỗng hoặc thiếu dấu ngoặc kép đóng | Báo lỗi CSV và dừng trước khi gọi API | Đọc `Inputs.cs:67-90, 128`: cả 3 trường hợp đều bị chặn báo lỗi sớm (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC11` | `pair_id` bị trùng hoặc có ký tự lạ | Báo lỗi và không cho chạy | Đọc `Inputs.cs:80-82`: chỉ nhận chữ/số ASCII, `_`, `-` và có check trùng ID (chưa chạy thực tế) | Đạt (đọc code) | - |

### 3. Kiểm tra validator JSON và kiểu dữ liệu

| Mã test | Trường hợp kiểm tra | Kết quả mong đợi | Kết quả thực tế | Đạt/Không đạt | Issue lỗi |
| --- | --- | --- | --- | --- | --- |
| `TC12` | AI trả chuỗi rỗng, JSON bị hỏng hoặc có key bị lặp trong JSON | Báo lỗi `empty_response` (status `error`) hoặc `invalid_json` (status `invalid`) | Đọc `ResponseValidator.cs:17-21, 57-62`: chuỗi rỗng trả `empty_response`, JSON sai cú pháp hoặc trùng key đều trả `invalid_json` (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC13` | AI bọc JSON trong Markdown (` ```json ... ``` `) hoặc thêm lời dẫn bên ngoài | Ghi nhận lỗi `markdown_wrapped` (đánh `invalid`), vẫn thử đọc phần JSON bên trong | Đọc `ResponseValidator.cs:22-35`: cắt từ dấu `{` đầu tiên để đọc tiếp và gắn mã lỗi `markdown_wrapped` (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC14` | JSON không phải object (vd: trả mảng `[...]`), thiếu 1 trong 3 trường bắt buộc hoặc thừa trường lạ | Báo `not_object`, `missing_field:<tên>` hoặc `extra_field:<tên>` | Đọc `ResponseValidator.cs:68-71`: kiểm tra đúng 3 trường `risk_level`, `matched_lines`, `ai_explanation` (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC15` | `risk_level` sai giá trị (ngoài `low`/`medium`/`high`) hoặc `ai_explanation` rỗng/không phải chuỗi | Báo `invalid_risk_level` hoặc `invalid_explanation` | Đọc `ResponseValidator.cs:72, 87`: có kiểm tra chặt tập giá trị của `risk_level` và nội dung của `ai_explanation` (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC16` | `matched_lines` không phải mảng, thiếu/thừa key, hoặc `from_line`/`to_line` sai kiểu (`"1"`, `1.0`, `true`, `1e2`) | Từ chối và báo `invalid_matched_lines` | Đọc `ResponseValidator.cs:42-48, 73-82`: hàm `TryInteger` chỉ chấp nhận số nguyên JSON thuần, các kiểu chuỗi/thập phân/bool đều bị loại (chưa chạy thực tế) | Đạt (đọc code) | - |
| `TC17` | Khoảng dòng sai (`from_line < 1`, `to_line < 1`, `from_line > to_line`) hoặc `to_line` vượt số dòng bài A | Báo `line_range_invalid` hoặc `line_out_of_range` | Đọc `ResponseValidator.cs:83-84`: kiểm tra cả 2 điều kiện và gắn đúng mã lỗi (chưa chạy thực tế) | Đạt (đọc code) | - |

### 4. Đối chiếu kết quả chạy 5 cặp chính thức (`ACC01`–`ACC05`)

Kiểm tra trực tiếp trên 6 file kết quả đã chạy ở `experiments/week-02/ai-v1/results/deepseek-flash/` (`summary.csv` và `ACC01.json`..`ACC05.json`, commit `5c70dd9`) và đối chiếu với từng file bài nộp thật trong `datasets/week-02/`:

| Mã test | Trường hợp kiểm tra | Kết quả mong đợi | Kết quả thực tế | Đạt/Không đạt | Issue lỗi |
| --- | --- | --- | --- | --- | --- |
| `TC18` | Kiểm tra cấu trúc `summary.csv`, 5 file JSON và kiểm tra không lộ API key | Đủ 5/5 cặp, JSON hợp lệ, không chứa API key, số liệu khớp bảng Mục 8.1 trong README của `#29` | Đủ 5/5 cặp đều `status: ok`, `errors: []`, `finish_reason: stop`, không lộ API key; tổng `5.683` prompt tokens và `846` completion tokens khớp bảng Mục 8.1 | Đạt | - |
| `TC19` | Đối chiếu `ACC01` (`solution-07.py` 19 dòng vs `solution-09.py`, tự làm độc lập, kỳ vọng `low`) | `risk_level = low`; khoảng `matched_lines` nằm trong 1–19 và chỉ đúng đoạn trùng của Bài A | AI trả `low` (khớp); đánh dấu dòng `6–8` của `solution-07.py` khớp đúng phần `def countPrimes` và `if n <= 2: return 0` | Đạt | - |
| `TC20` | Đối chiếu `ACC02` (`copy-06-level-1.py` 19 dòng vs `solution-06.py`, Mức 1, kỳ vọng `high`) | `risk_level = high`; `matched_lines` nằm trong 1–19 của Bài A | Tọa độ `1–19` và JSON hợp lệ, nhưng AI trả `low` (bỏ sót Mức 1 dù hai bài gần như giống hệt — đã ghi nhận ở Mục 8.2 của `#29`) | Đạt định dạng & tọa độ; sai lệch dự đoán AI | - |
| `TC21` | Đối chiếu `ACC03` (`copy-07-level-2.py` 19 dòng vs `solution-07.py`, Mức 2, kỳ vọng `high`) | `risk_level = high`; `matched_lines` nằm trong 1–19 và nêu đúng đổi tên biến/hàm | AI trả `high` (khớp); tọa độ `1–19` đúng phạm vi Bài A, giải thích nêu đúng các cặp đổi tên (`arr->flags`, `d->p`, `bound->limit`, `cnt->ans`) | Đạt | - |
| `TC22` | Đối chiếu `ACC04` (`copy-08-level-3.py` 35 dòng vs `solution-08.py`, Mức 3, kỳ vọng `high`) | `risk_level = high`; `matched_lines` nằm trong 1–35 và mô tả đúng hướng thay đổi | AI trả `high` (khớp), tọa độ `1–35` đúng phạm vi Bài A; lời giải thích bị ngược chiều (*"Bài B chuyển while sang for"* trong khi Bài A mới dùng `while` — đã ghi nhận ở Mục 8.2 của `#29`) | Đạt định dạng, tọa độ & mức rủi ro; giải thích ngược chiều | - |
| `TC23` | Đối chiếu `ACC05` (`copy-10-level-4.py` 28 dòng vs `solution-10.py`, Mức 4, kỳ vọng `high`) | `risk_level = high`; `matched_lines` nằm trong 1–28 và chỉ đúng phần tương đồng của Bài A | Tọa độ `4–28` khớp đúng từ dòng `class Solution:` tới hết file (dòng 1 là `import math`, dòng 2–3 trống); AI hạ mức xuống `medium` (đã ghi nhận ở Mục 8.2 của `#29`) | Đạt định dạng & tọa độ; hạ mức dự đoán AI | - |

---

## Tóm tắt

- **Kết quả kiểm tra script (`TC01`–`TC17`):** Build pass trên máy kiểm thử; phần đọc CSV, kiểm tra đường dẫn, dựng prompt và validator JSON đều chặt khi đọc code; phát hiện **1 lỗi thật (`BUG-01`)** ở cờ `--show-prompt` kèm `--run` và đã báo sang `#29`.
- **Kết quả đối chiếu 5 cặp chính thức (`TC18`–`TC23`):** Lưu kết quả đạt 5/5, không lộ API key, 5/5 khoảng `matched_lines` khớp đúng dòng thực tế của Bài A; độ khớp mức rủi ro của AI v1 là 3/5 (bỏ sót `ACC02` Mức 1 và hạ mức `ACC05` Mức 4, đúng như ghi nhận thực nghiệm ở Mục 8.2 của `#29`).

---

## Chi tiết lỗi phát hiện

### `BUG-01` - Truyền `--show-prompt` kèm `--run` không dừng sau khi in prompt

- **Trạng thái:** Đã sửa ở `cf5c5d3` và kiểm tra lại đạt. Phát hiện ban đầu khi đọc code (`ExperimentRunner.cs:94-109`), chưa tái hiện được lúc đó do lỗi `0x800711C7`.
- **Đầu vào:** `experiments/week-02/ai-v1/pairs/pairs-dev.csv` (cặp `DEV01`), dùng biến môi trường giả (`AI_ENDPOINT`, `AI_API_KEY`, `AI_MODEL`) để không gọi API thật.
- **Lệnh tái hiện:**
  ```powershell
  $env:AI_ENDPOINT = "http://127.0.0.1:9"
  $env:AI_API_KEY = "dummy-key"
  $env:AI_MODEL = "test-model"
  dotnet run --project experiments/week-02/ai-v1/AiV1Experiment -- --show-prompt DEV01 --run
  ```
- **Mong đợi:** Theo `experiments/week-02/ai-v1/README.md` (dòng 82: *"In prompt của một cặp rồi thoát, không gọi mạng"*), lệnh phải in prompt của `DEV01` rồi thoát mã `0`, không đọc cấu hình API và không gửi request.
- **Thực tế (theo code):** Sau khi in prompt không có `return 0;`, chương trình chạy tiếp vào `EnvConfig.Load(root)` rồi gọi `RunAsync(...)` tới `AI_ENDPOINT` (nếu máy có sẵn key thật thì sẽ gọi API luôn).
- **Cách sửa:** Thêm `return 0;` ngay sau khi in prompt trong nhánh `--show-prompt` (`ExperimentRunner.cs`); thêm ca kiểm tra `--show-prompt` kèm `--run` vào `InputTests.cs`, và bỏ yêu cầu dòng "Chế độ khô" khi chỉ dùng `--show-prompt`.
- **Kiểm tra lại sau khi sửa (commit `cf5c5d3`):** Đạt.
  - Chạy lại đúng lệnh tái hiện ở trên trong PowerShell, thêm `$env:DOTNET_ROLL_FORWARD = "Major"`.
  - Kết quả: in System Prompt và User Prompt của `DEV01` rồi thoát, không báo lỗi kết nối tới `127.0.0.1:9`, không gọi API.
  - `dotnet test` (`DOTNET_ROLL_FORWARD=Major`): `72/72` pass, gồm ca mới cho `--show-prompt` kèm `--run`.
