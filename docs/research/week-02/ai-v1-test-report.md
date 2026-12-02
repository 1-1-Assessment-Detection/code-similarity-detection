# Báo cáo kiểm thử script AI v1 (#30)

## Thông tin chung

- **Nhánh:** `feat/week-02-ai-v1`
- **Commit kiểm thử:** `5c70dd9`
- **Máy kiểm thử:** Windows, .NET SDK `11.0.100`, runtime `10.0.15` (chưa có runtime `.NET 8.0`).
- **Ghi chú:**
  - `dotnet restore` và `dotnet build` chạy bình thường trên máy (`0` lỗi, `0` cảnh báo).
  - Khi chạy `dotnet test` / `dotnet run` thì báo thiếu `.NET 8.0`; bật thêm `DOTNET_ROLL_FORWARD=Major` vẫn bị chặn lúc nạp `AiV1Experiment.dll` (`An Application Control policy has blocked this file (0x800711C7)`).
  - Do chưa chạy được file `.dll` trên máy này nên bộ test xUnit có sẵn **chưa có kết quả pass**, các ca kiểm tra lệnh/CLI dưới đây chủ yếu dựa trên đọc code; phần 5 cặp chính thức sẽ đối chiếu thẳng trên các file kết quả đã chạy ở commit `5c70dd9`.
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
| `TC05` | Truyền chung `--show-prompt <pair_id>` với `--run` (`ExperimentRunner.cs:94-116`) | Theo README, `--show-prompt` chỉ in prompt để xem rồi dừng, không gọi API | Đọc code `ExperimentRunner.cs:94-109`: in prompt xong không `return 0;`, nên nếu có thêm `--run` sẽ chạy tiếp xuống phần gọi API | Chưa tái hiện (đọc code) | BUG-01 (#29) |

---

## Chi tiết lỗi phát hiện

### `BUG-01` - Truyền `--show-prompt` kèm `--run` không dừng sau khi in prompt

- **Trạng thái:** Mới phát hiện khi đọc code (`ExperimentRunner.cs:94-109`), chưa chạy tái hiện được trên máy do lỗi `0x800711C7`.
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
- **Kiểm tra lại sau khi sửa:** Chờ `#29` xử lý.
