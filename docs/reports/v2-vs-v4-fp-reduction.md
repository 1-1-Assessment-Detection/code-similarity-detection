# Đối chiếu prompt v2, v3, v4 của AI Lớp 2 — tỷ lệ báo nhầm

- **Model:** `cx/gpt-6-luna` (qua 9router) | **Ngày đo:** 2026-12-28 | **Dữ liệu:** 96 cặp có nhãn (48 C++, 48 Python) | **Số lần chạy/cặp:** 1 | **Lỗi gọi AI:** 0
- **Log thô của v4:** [`experiments/results/prompt_v4_attempts.jsonl`](../../experiments/results/prompt_v4_attempts.jsonl) (123 dòng, mỗi dòng một lần AI thử)
- **Trạng thái:** số liệu trên bộ dữ liệu hiện có. Phải đo lại khi có 12 bài Mức 4 mới, hoặc khi sửa prompt, công cụ hay đổi model.

## 1. Kết luận

**v4 đạt mọi chỉ tiêu nghiệm thu.**

| Chỉ tiêu | Yêu cầu | v4 | Đạt |
| :--- | :---: | :---: | :---: |
| Báo nhầm bài tự làm (chấm `medium`/`high`) | ≤ 15% | C++ 0/20, Python 0/20 (0%) | ✓ |
| Phát hiện Mức 1–3 | ≥ 95% | 30/30 (100%) | ✓ |
| Phát hiện Mức 4 | ≥ 80% | 12/12 (100%) | ✓ |
| Phát hiện chung Mức 1–4 | ≥ 85% | 42/42 (100%) | ✓ |
| Có gọi công cụ trước khi kết luận | 100% | 96/96 cặp | ✓ |

Khi chạy cùng model và cùng công cụ, cả v2, v3, v4 đều báo nhầm 0/40. Vì vậy **không thể nói v4 báo nhầm ít hơn v2**. Điểm v4 hơn là bắt đủ bài chép Mức 4 (12/12 so với 10/12).

## 2. So sánh ba phiên bản

| Ngôn ngữ | Nhóm | Kỳ vọng | v2 | v3 | v4 |
| :--- | :--- | :---: | :---: | :---: | :---: |
| C++ | Mức 1–3 | `high` | 15/15 | 15/15 | 15/15 |
| C++ | Mức 4 | `high` | 5/6 | 5/6 | 6/6 |
| C++ | Chép một phần | `medium` | 5/5 | 5/5 | 4/5 |
| Python | Mức 1–3 | `high` | 15/15 | 15/15 | 15/15 |
| Python | Mức 4 | `high` | 5/6 | 5/6 | 6/6 |
| Python | Chép một phần | `medium` | 4/5 | 4/5 | 5/5 |
| Cả hai | Thuật toán chuẩn tự làm (QuickSort, DFS) | `low` | 4/4 | 4/4 | 4/4 |
| Cả hai | 40 cặp tự làm (`problem_1`, `problem_2`) | `low` | 40/40 | 40/40 | 40/40 |
| **Tổng** | | | **93/96 (96,9%)** | **93/96 (96,9%)** | **95/96 (99,0%)** |

**Số lượt gọi công cụ và chi phí:**

| | v2 | v3 | v4 |
| :--- | :---: | :---: | :---: |
| `xem_doan_giong` | 96 | 96 | 96 |
| `xem_code_mau_giang_vien` | 96 | 96 | 99 |
| `dem_tan_suat_ca_lop` | 120 | 114 | 147 |
| Bị trả lại vì chưa đếm tần suất | 14 | 0 | 26 |
| Lỗi định dạng bị Self-check chặn | 0 | 0 | 1 (sửa được ở lần sau) |
| Token trung bình/cặp | 42.857 | 37.798 | 49.452 |
| Giây trung bình/cặp | 15,0 | 15,0 | 19,3 |

## 3. Hai lỗi đã tìm ra và cách sửa

Lượt đo đầu tiên trong ngày cho thấy hai lỗi. Prompt v4 đã có luật cho cả hai nhưng AI không làm theo, nên phần sửa nằm ở code.

| Lỗi | Cách sửa |
| :--- | :--- |
| Lớp ít bài: đoạn chỉ có ở hai bài đang so chiếm 2/6 = 33%, AI tưởng là phổ biến nên bỏ qua bằng chứng | Công cụ đếm báo thẳng "không bài nào khác có đoạn này, không phải đoạn phổ biến" và không đưa tỷ lệ |
| AI chấm `medium`/`high` khi chưa đếm tần suất lần nào | Hệ thống trả lại một lần, yêu cầu đếm và xem lại đoạn đó có phải thuật toán kinh điển không |

**Kết quả trước và sau khi sửa**:

| | v2 | v3 | v4 |
| :--- | :---: | :---: | :---: |
| Báo nhầm 40 cặp tự làm | 1 → 0 | 0 → 0 | 1 → 0 |
| Phát hiện Mức 1–4 (trên 42) | 41 → 40 | 40 → 40 | 42 → 42 |
| Đúng `medium` (trên 10) | 4 → 9 | 6 → 9 | 7 → 9 |
| **Tổng đúng (trên 96)** | **88 → 93** | **90 → 93** | **92 → 95** |

Cải thiện rõ nhất là nhóm chép một phần, ở cả ba phiên bản. Riêng việc trả lại có cả mặt lợi và hại: ở v4, 2/26 cặp đổi từ sai thành đúng và không cặp nào đổi từ đúng thành sai; ở v2, 1/14 cặp đổi từ đúng thành sai (`quicksort_L4` C++).

## 4. So với báo cáo Tuần 4

[Báo cáo Tuần 4](week-04/prompt-v2-evaluation-report.md) ghi v2 báo nhầm 66,7% (C++) và 55,0% (Python). Lần này chính v2 cũng còn 0%, nên mức giảm **không đến từ riêng prompt v4**. Hai lần đo khác nhau ở:
- **Model:** Tuần 4 dùng `deepseek-chat`, lần này dùng `cx/gpt-6-luna`.
- **Danh sách bài của lớp** đưa cho công cụ đếm (mục 5).
- **Hai chỗ sửa trong code** ở mục 3. Phần này đóng góp ít: trước khi sửa, v2 đã chỉ báo nhầm 1/40.

Chưa đo riêng từng yếu tố nên chưa biết mỗi yếu tố đóng góp bao nhiêu.

## 5. Cách dựng "lớp học" khi đo

Mỗi cặp được chấm với một lớp gồm các bài tự làm của đề, cộng bài chép của chính cặp đó. Ví dụ 5 bài tự làm + 1 bài chép, gần với tỷ lệ của lớp thật (khoảng 38 tự làm / 7 chép).

Nếu đưa mọi bản chép nhân tạo vào cùng một lớp, một đoạn quen thuộc có ở 4/5 bài tự làm chỉ còn 4/35 (11,4%), khiến AI tưởng là đoạn hiếm.

## 6. Các cặp còn chấm sai

| Phiên bản | Cặp | Đáp án | AI chấm |
| :--- | :--- | :---: | :---: |
| v4 | C++ problem_1: `claude_sub` – `claude_medium` | `medium` | `low` |
| v2, v3 | C++ quicksort: `quicksort_indi1` – `quicksort_L4` | `high` | `low` |
| v2, v3 | Python quicksort: `quicksort_indi1` – `quicksort_L4` | `high` | `low` |
| v2, v3 | Python problem_1: `deepseek_sub` – `deepseek_medium` | `medium` | `high` |

Cặp v4 chấm sai: AI cho rằng các hàm giống nhau (`getSite`, `toLower`, sắp xếp top 3) là cách viết quen thuộc. AI chấm `low` nên không bị yêu cầu đếm tần suất. Cặp này cũng sai ở lượt đo trước.

## 7. Hạn chế

- Mỗi phiên bản chỉ đo **1 lượt** (Tuần 4 đo 3 lượt). Chênh lệch 2 cặp giữa v4 và v2, v3 có thể do ngẫu nhiên, và chưa đo được độ ổn định.
- Các chỗ sửa được làm sau khi xem lỗi trên **chính bộ dữ liệu này**, nên kết quả có thể đẹp hơn thực tế. Cần kiểm tra lại trên bài mới.
- Lớp khi đo chỉ có 5–6 bài. Lỗi "2 bài đã là phổ biến" chủ yếu xảy ra ở lớp ít bài, nên với lớp 45 bài mức cải thiện `medium` có thể nhỏ hơn.
- v4 được đo trước v2 và v3 khoảng 10 phút, cùng code và cùng model.
- Bộ dữ liệu chỉ có 5 bài gốc cho mỗi đề `problem_1`, `problem_2`, do AI viết, chưa phải bài của sinh viên thật.
- v4 tốn token và thời gian hơn v2, v3, do bị trả lại nhiều hơn.

## 8. Việc tiếp theo

1. Khi có 12 bài Mức 4 mới: đo lại cả v2, v3, v4, mỗi cặp 3 lượt để có độ ổn định như Tuần 4.
2. Cập nhật bảng số, các cặp sai và log trong báo cáo này.

## 9. Cách chạy lại

Cấu hình `AIProvider__ApiKey`, `AIProvider__BaseUrl`, `AIProvider__Model` trước, rồi chạy cho từng phiên bản (`v2`, `v3`, `v4`) và từng ngôn ngữ (`cpp`, `python`):

```powershell
$env:RUN_AI_TESTS="1"; $env:AI_PROMPT_VERSION="v4"; $env:AI_BATCH_LANG="cpp"
$env:AI_REPORT_DIR="<thư mục kết quả>"
dotnet test tests/CodeSimilarity.AiHarness.Tests --filter "FullyQualifiedName~AiPairCheckerBatchTests"
```

Mỗi đề sinh một file `.md` và một file `.jsonl`. File log nộp là các file `.jsonl` của v4 gộp lại.
