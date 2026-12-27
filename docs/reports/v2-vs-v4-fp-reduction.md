# Đối chiếu prompt v2, v3, v4 của AI Lớp 2 — tỷ lệ báo nhầm

- **Model:** `cx/gpt-6-luna` (qua 9router) | **Ngày đo:** 2026-12-28 | **Dữ liệu:** 96 cặp có nhãn (48 C++, 48 Python) | **Số lần chạy/cặp:** 1 | **Lỗi AI:** 0
- **Log thô của v4:** [`experiments/results/prompt_v4_attempts.jsonl`](../../experiments/results/prompt_v4_attempts.jsonl) (97 dòng, mỗi dòng một lần AI thử)
- **Trạng thái:** số liệu trên bộ dữ liệu hiện có. Phải đo lại khi có 12 bài Mức 4 mới hoặc khi sửa prompt v4.

## 1. Kết luận

**v4 đạt cả 4 chỉ tiêu nghiệm thu.** Tuy nhiên v4 **không** báo nhầm ít hơn v2 khi chạy cùng model: cả hai đều 1/40. Phần v4 nhỉnh hơn v2 là bắt đủ bài chép (42/42 so với 41/42) và chấm đúng nhiều cặp chép một phần hơn (7/10 so với 4/10).

| Chỉ tiêu | Yêu cầu | v4 | Đạt |
| :--- | :---: | :---: | :---: |
| Báo nhầm bài tự làm (chấm `medium`/`high`) | ≤ 15% | C++ 1/20 (5,0%), Python 0/20 (0%) | ✓ |
| Phát hiện Mức 1–3 | ≥ 95% | 30/30 (100%) | ✓ |
| Phát hiện Mức 4 | ≥ 80% | 12/12 (100%) | ✓ |
| Phát hiện chung Mức 1–4 | ≥ 85% | 42/42 (100%) | ✓ |
| Có gọi công cụ trước khi kết luận | 100% | 96/96 cặp | ✓ |

## 2. So sánh ba phiên bản

Ba phiên bản được chấm cùng lúc, cùng model, cùng bộ cặp.

| Ngôn ngữ | Nhóm | Kỳ vọng | v2 | v3 | v4 |
| :--- | :--- | :---: | :---: | :---: | :---: |
| C++ | Mức 1–3 | `high` | 15/15 | 15/15 | 15/15 |
| C++ | Mức 4 | `high` | 6/6 | 6/6 | 6/6 |
| C++ | Chép một phần | `medium` | 3/5 | 3/5 | 3/5 |
| Python | Mức 1–3 | `high` | 15/15 | 14/15 | 15/15 |
| Python | Mức 4 | `high` | 5/6 | 5/6 | 6/6 |
| Python | Chép một phần | `medium` | 1/5 | 3/5 | 4/5 |
| Cả hai | Thuật toán chuẩn tự làm (QuickSort, DFS) | `low` | 4/4 | 4/4 | 4/4 |
| Cả hai | 40 cặp tự làm | `low` | 39/40 | 40/40 | 39/40 |
| **Tổng** | | | **88/96 (91,7%)** | **90/96 (93,8%)** | **92/96 (95,8%)** |

**Báo nhầm trên 20 cặp tự làm của mỗi ngôn ngữ:**

| Ngôn ngữ | Bài toán | v2 | v3 | v4 |
| :--- | :--- | :---: | :---: | :---: |
| C++ | problem_1 | 1/10 | 0/10 | 0/10 |
| C++ | problem_2 (cây AVL) | 0/10 | 0/10 | 1/10 |
| Python | problem_1 | 0/10 | 0/10 | 0/10 |
| Python | problem_2 | 0/10 | 0/10 | 0/10 |
| **Tổng** | | **1/40 (2,5%)** | **0/40 (0%)** | **1/40 (2,5%)** |

**Số lượt gọi công cụ và chi phí:**

| | v2 | v3 | v4 |
| :--- | :---: | :---: | :---: |
| `xem_doan_giong` | 96 | 96 | 96 |
| `xem_code_mau_giang_vien` | 96 | 96 | 96 |
| `dem_tan_suat_ca_lop` | 42 | 118 | 50 |
| Lỗi bị Self-check chặn | 0 | 0 | 1 (sửa được ở lần 2) |
| Token trung bình/cặp | 32.004 | 38.352 | 34.204 |
| Giây trung bình/cặp | 11,5 | 14,6 | 13,1 |

## 3. So với báo cáo Tuần 4

[Báo cáo Tuần 4](week-04/prompt-v2-evaluation-report.md) ghi v2 báo nhầm 66,7% (C++) và 55,0% (Python). Lần này chính v2 chỉ còn 5,0% và 0%.

Mức giảm đó **không đến từ prompt v4**. Hai lần đo khác nhau ở:
- **Model:** Tuần 4 dùng `deepseek-chat`, lần này dùng `cx/gpt-6-luna`.
- **Danh sách bài của lớp** đưa cho công cụ đếm tần suất (mục 4).

Chưa đo riêng từng yếu tố nên chưa biết mỗi yếu tố đóng góp bao nhiêu.

## 4. Cách dựng "lớp học" khi đo

Mỗi cặp được chấm với một lớp gồm các bài tự làm của đề, cộng bài chép của chính cặp đó. Ví dụ 5 bài tự làm + 1 bài chép, gần với lớp thật (khoảng 38 tự làm / 7 chép).

Nếu đưa mọi bản chép nhân tạo vào cùng một lớp, một đoạn code quen thuộc có ở 4/5 bài tự làm chỉ còn 4/35 (11,4%), khiến AI tưởng là đoạn hiếm.

Lớp nhỏ lại gây lỗi ngược: đoạn chỉ có ở hai bài đang so đã chiếm 2/6 = 33%, vượt mốc "phổ biến" 30%. Vì vậy v4 có thêm luật: đoạn chỉ có ở Bài A và Bài B thì không tính là phổ biến.

## 5. Phân tích 4 cặp v4 chấm sai

| Cặp | Đáp án | v4 | Nguyên nhân |
| :--- | :---: | :---: | :--- |
| C++ problem_2: `chatgpt_sub` – `claude_sub` | `low` | `high` | Phần xóa nút cây AVL giống nhau. AI thừa nhận AVL là thuật toán kinh điển nhưng vẫn coi là bằng chứng, và **không gọi công cụ đếm tần suất**. |
| C++ problem_1: `chatgpt_sub` – `chatgpt_medium` | `medium` | `low` | Đoạn `getHost` có ở 2/6 bài, chính là hai bài đang so, nhưng AI vẫn coi là phổ biến. |
| Python problem_1: `gemini_sub` – `gemini_medium` | `medium` | `low` | Cùng lỗi trên, với đoạn xóa trang theo website và `_extract_domain`. |
| C++ problem_1: `claude_sub` – `claude_medium` | `medium` | `low` | AI coi các đoạn giống nhau là cách viết quen thuộc, không đếm tần suất. |

Hai điểm yếu còn lại của v4:
1. **AI chưa tuân thủ luật "phải đếm tần suất trước khi dùng làm bằng chứng".** Trong 43 cặp bị chấm `high`, 27 cặp không có lượt đếm nào, gồm cả ca báo nhầm duy nhất.
2. **Luật mới ở mục 4 chưa chặn hết lỗi:** 2 cặp vẫn sai vì hiểu nhầm 2/6 là phổ biến.

## 6. Hạn chế

- Mỗi phiên bản chỉ đo **1 lượt** (Tuần 4 đo 3 lượt). Chênh lệch 1–4 cặp giữa v2, v3, v4 có thể do ngẫu nhiên, và chưa đo được độ ổn định.
- Luật mới của v4 được viết sau khi xem lỗi trên chính bộ dữ liệu này, nên cần kiểm tra lại trên bài mới.
- Bộ dữ liệu chỉ có 5 bài gốc mỗi đề, do AI viết, chưa phải bài của sinh viên thật.
- Kết quả chỉ đúng với `cx/gpt-6-luna`. Đổi model thì phải đo lại.

## 7. Việc tiếp theo

1. Khi có 12 bài Mức 4 mới: xử lý hai điểm yếu ở mục 5 nếu cần, rồi đo lại cả v2, v3, v4.
2. Đo 3 lượt mỗi cặp để có độ ổn định như Tuần 4.
3. Cập nhật bảng số và log trong báo cáo này.

## 8. Cách chạy lại

Cấu hình `AIProvider__ApiKey`, `AIProvider__BaseUrl`, `AIProvider__Model` trước, rồi chạy cho từng phiên bản (`v2`, `v3`, `v4`) và từng ngôn ngữ (`cpp`, `python`):

```powershell
$env:RUN_AI_TESTS="1"; $env:AI_PROMPT_VERSION="v4"; $env:AI_BATCH_LANG="cpp"
$env:AI_REPORT_DIR="<thư mục kết quả>"
dotnet test tests/CodeSimilarity.AiHarness.Tests --filter "FullyQualifiedName~AiPairCheckerBatchTests"
```

Mỗi đề sinh một file `.md` và một file `.jsonl`. File log nộp là các file `.jsonl` của v4 gộp lại.
