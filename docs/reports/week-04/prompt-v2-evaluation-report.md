# Báo cáo Đánh giá AI Lớp 2 — Prompt v2 (Tuần 4)

- **Model:** `deepseek-chat` | **Ngôn ngữ:** `cpp, python` | **Số lần chạy/cặp:** `3` | **Tổng:** `96` cặp (`288` lượt, 0 lỗi API) | **Thời gian xuất:** `2026-12-16 15:43 +07:00`

**Lệnh chạy lại báo cáo:**
```powershell
docker run --rm -v "${PWD}:/repo" -w /repo -e RUN_AI_TESTS=1 mcr.microsoft.com/dotnet/sdk:10.0 dotnet test tests/CodeSimilarity.AiHarness.Tests --filter "FullyQualifiedName~EvaluatePromptV2_AndGenerateReportAndLogs"
```

## 1. Tổng quan nhanh

| Phạm vi | Số cặp | Tổng lượt | Chấm đúng | Độ ổn định | Báo nhầm (FP) | Self-check chặn | TB giây/lượt |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| C++ | 48 | 144 | 89/144 (61.8%) | 43/48 (89.6%) | 40/66 (60.6%) | 8 | 3.4 s |
| Python | 48 | 144 | 94/144 (65.3%) | 43/48 (89.6%) | 33/66 (50.0%) | 6 | 3.2 s |
| **Tổng cộng** | 96 | 288 | 183/288 (63.5%) | 86/96 (89.6%) | 73/132 (55.3%) | 14 | 3.3 s |

## 2. Tỷ lệ phát hiện theo Mức độ sao chép (Mức 1–4 và Medium)

| Ngôn ngữ | Nhóm / Mức | Kỳ vọng | Số cặp | Đúng / Tổng lượt | Tỷ lệ | Độ ổn định | Phân bố (H / M / L) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| C++ | Mức 1 | `high` | 5 | 15/15 | **100.0%** | 5/5 | 15 / 0 / 0 |
| C++ | Mức 2 | `high` | 5 | 15/15 | **100.0%** | 5/5 | 15 / 0 / 0 |
| C++ | Mức 3 | `high` | 5 | 15/15 | **100.0%** | 5/5 | 15 / 0 / 0 |
| C++ | Mức 4 | `high` | 6 | 18/18 | **100.0%** | 6/6 | 18 / 0 / 0 |
| C++ | Medium (chép 1 phần) | `medium` | 5 | 0/15 | **0.0%** | 5/5 | 15 / 0 / 0 |
| Python | Mức 1 | `high` | 5 | 15/15 | **100.0%** | 5/5 | 15 / 0 / 0 |
| Python | Mức 2 | `high` | 5 | 15/15 | **100.0%** | 5/5 | 15 / 0 / 0 |
| Python | Mức 3 | `high` | 5 | 15/15 | **100.0%** | 5/5 | 15 / 0 / 0 |
| Python | Mức 4 | `high` | 6 | 15/18 | **83.3%** | 5/6 | 15 / 1 / 2 |
| Python | Medium (chép 1 phần) | `medium` | 5 | 1/15 | **6.7%** | 4/5 | 14 / 1 / 0 |

## 3. Tỷ lệ báo nhầm (False Positive — cặp kỳ vọng `low`)

### 3.1. 20 cặp tự làm (`problem_1` + `problem_2`)

| Ngôn ngữ | Bài toán | Số cặp | Đúng (`low`) | Báo nhầm (`medium`/`high`) | Tỷ lệ báo nhầm | Độ ổn định | Phân bố (H+M / L) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| C++ | problem_1 | 10 | 17/30 | 13/30 | **43.3%** | 8/10 | 13 / 17 |
| C++ | problem_2 | 10 | 3/30 | 27/30 | **90.0%** | 7/10 | 27 / 3 |
| C++ | **Tổng 20 cặp tự làm** | 20 | 20/60 | 40/60 | **66.7%** | 15/20 | 40 / 20 |
| Python | problem_1 | 10 | 10/30 | 20/30 | **66.7%** | 9/10 | 20 / 10 |
| Python | problem_2 | 10 | 17/30 | 13/30 | **43.3%** | 8/10 | 13 / 17 |
| Python | **Tổng 20 cặp tự làm** | 20 | 27/60 | 33/60 | **55.0%** | 17/20 | 33 / 27 |

### 3.2. Các cặp thuật toán chuẩn (`QuickSort` và `DFS` độc lập)

| Ngôn ngữ | Cặp bài | Lớp 1 | Báo nhầm | Độ ổn định | Phân bố (H / M / L) |
| :--- | :--- | :---: | :---: | :---: | :---: |
| C++ | `quicksort_indi2` vs `quicksort_indi1` | 8.6% | 0/3 | 3/3 | 0 / 0 / 3 |
| C++ | `dfs_indi2` vs `dfs_indi1` | 7.6% | 0/3 | 3/3 | 0 / 0 / 3 |
| Python | `quicksort_indi2` vs `quicksort_indi1` | 2.9% | 0/3 | 3/3 | 0 / 0 / 3 |
| Python | `dfs_indi2` vs `dfs_indi1` | 1.5% | 0/3 | 3/3 | 0 / 0 / 3 |

## 4. Mức 4 và vùng xám Lớp 1 (50–85%, `PairSelector`)

- Tổng số cặp Mức 4: **12** | Vào vùng xám 50–85%: **0/12** | Đạt >= 85%: **0/12** | Bị Lớp 1 chấm **< 50% (bị bỏ sót)**: **12/12**

| Ngôn ngữ | Bài toán | Cặp Mức 4 | Điểm Lớp 1 | Trạng thái `PairSelector` | Độ ổn định | Phân bố (H / M / L) |
| :--- | :--- | :--- | :---: | :--- | :---: | :---: |
| C++ | `problem_1` | `chatgpt_sub` vs `chatgpt_L4` | **40.6%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| C++ | `problem_1` | `claude_sub` vs `claude_L4` | **42.1%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| C++ | `problem_1` | `deepseek_sub` vs `deepseek_L4` | **36.4%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| C++ | `problem_1` | `gemini_sub` vs `gemini_L4` | **38.2%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| C++ | `problem_1` | `grok_sub` vs `grok_L4` | **45.2%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| C++ | `quicksort` | `quicksort_indi1` vs `quicksort_L4` | **27.7%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| Python | `problem_1` | `chatgpt_sub` vs `chatgpt_L4` | **12.9%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| Python | `problem_1` | `claude_sub` vs `claude_L4` | **25.7%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| Python | `problem_1` | `deepseek_sub` vs `deepseek_L4` | **14.3%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| Python | `problem_1` | `gemini_sub` vs `gemini_L4` | **11.8%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| Python | `problem_1` | `grok_sub` vs `grok_L4` | **13.7%** | Bị bỏ sót (< 50%) | 3/3 | 3 / 0 / 0 |
| Python | `quicksort` | `quicksort_indi1` vs `quicksort_L4` | **16.3%** | Bị bỏ sót (< 50%) | Dao động | 0 / 1 / 2 |

## 5. Công cụ, Self-check, token và thời gian

| Chỉ số | C++ | Python | Tổng cộng |
| :--- | :---: | :---: | :---: |
| Tool `dem_tan_suat_ca_lop` | 350 | 382 | **732** |
| Tool `xem_doan_giong` | 144 | 144 | **288** |
| Tool `xem_code_mau_giang_vien` | 144 | 144 | **288** |
| Self-check chặn lỗi | 8 | 6 | **14** |
| Token đầu vào (TB/lượt) | 34,682 | 28,544 | **31,613** |
| Token đầu ra (TB/lượt) | 579 | 571 | **575** |
| Tổng token (vào + ra) | 5,077,474 | 4,192,456 | **9,269,930** |
| Thời gian TB / lượt chấm | 3.4 s | 3.2 s | **3.3 s** |

## 6. Nhận xét và đề xuất

1. AI bắt được các sao chép/gian lận và không nhận nhầm các thuật toán kinh điển độc lập (`QuickSort`, `DFS`), nhưng lại đánh giá quá gắt với bài chép một phần (`medium` bị check thành `high`) và dễ nhầm ở những bài tự làm có cấu trúc khung chuẩn giống nhau (cây AVL).
2. **Nguyên nhân bỏ sót nằm ở Lớp 1:** Khi được xem bài, AI nhận ra hầu hết các cặp Mức 4; vấn đề là ngưỡng sàn 50% của `PairSelector` đang loại sạch nhóm này từ vòng ngoài. Để bắt được Mức 4 trên hệ thống thật, nhóm cần cân nhắc hạ ngưỡng gửi AI hoặc bổ sung tín hiệu lọc bổ trợ cho Lớp 1.
3. **Harness, tools và Self-check đã sẵn sàng cho vận hành:** AI gọi đủ tools trên mọi lượt, tự sửa triệt để mỗi khi `SelfCheck.Validate` chặn lỗi định dạng, đạt tốc độ xử lý nhanh và độ nhất quán cao qua nhiều lượt chạy.
