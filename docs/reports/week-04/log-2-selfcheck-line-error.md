# Bằng chứng 2 (Tuần 4): Log Self-check chặn lỗi

## 1. Các lần Self-check chặn lỗi thật khi chạy với DeepSeek (14 lần)

- `cpp/problem_1` — `deepseek_sub` vs `deepseek_L1` (Lần thử 1): chặn `- Thiếu trường "ai_explanation".` -> thử lại lần 2 hợp lệ (`high`).
- `cpp/problem_1` — `chatgpt_sub` vs `chatgpt_L2` (Lần thử 1): chặn `- Thiếu trường "ai_explanation".` -> thử lại lần 2 hợp lệ (`high`).
- `cpp/problem_1` — `gemini_sub` vs `gemini_medium` (Lần thử 1): chặn `- Câu trả lời không phải JSON hợp lệ.` -> thử lại lần 2 hợp lệ (`high`).
- `cpp/problem_2` — `chatgpt_sub` vs `deepseek_sub` (Lần thử 1): chặn `- Thiếu trường "ai_explanation".` -> thử lại lần 2 hợp lệ (`high`).
- `cpp/problem_2` — `chatgpt_sub` vs `gemini_sub` (Lần thử 1): chặn `- Thiếu trường "ai_explanation".` -> thử lại lần 2 hợp lệ (`high`).

## 2. Ca kiểm chứng cố tình gây lỗi số dòng vượt quá số dòng bài A

- **Cặp bài:** `chatgpt_sub.cpp` (212 dòng) vs `chatgpt_L4.cpp`
- **Tổng số lần thử:** `2` | **Kết quả cuối:** `Hợp lệ (high)`

### Lần thử 1
- **Raw JSON từ AI:** `{"risk_level":"high","matched_lines":[{"from_line":1,"to_line":9999}],"ai_explanation":"Hai bài có cấu trúc tương đồng ở các hàm xử lý chính."}`
- **Self-check:** Bị chặn — `- matched_lines[1] = 1..9999 sai: phải có 1 <= from_line <= to_line <= 212 (số dòng bài A).`

### Lần thử 2
- **Raw JSON từ AI:** `{"risk_level":"high","matched_lines":[{"from_line":1,"to_line":20}],"ai_explanation":"Hai bài giống nhau rõ rệt về cấu trúc điều khiển và thứ tự xử lý dù đã đổi tên biến."}`
- **Self-check:** Hợp lệ (cho qua).
