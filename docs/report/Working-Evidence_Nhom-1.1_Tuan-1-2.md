# Working Evidence — Nhóm 1.1 (Code Similarity Detection)

**Bản báo cáo:** 2 tuần dự án 21/11 - Nay (3/12)
**Repo:** [1-1-Assessment-Detection/code-similarity-detection](https://github.com/1-1-Assessment-Detection/code-similarity-detection)
**Người tổng hợp:** Trần Minh Hiền (Team Lead)

---

## Bảng người phụ trách task đã thực hiện.

| Thành viên | Task |
| --- | --- |
| Nhân | 1, 2, 7 |
| Huy | 1, 2 |
| Vũ | 3, 4, 11 |
| Nguyên | 3, 4, 10, 12 |
| Hiền | 5, 8, 9 |
| Thiện | 6, 13 |

---

# TUẦN 1

## Việc chung — Thống nhất với Nhóm 1.2

- **Nội dung đã chốt:**
  - Ngôn ngữ của bài mẫu: Nhóm 1.2 dùng C++, Nhóm 1.1 dùng Python.
  - Cấu trúc API: giữ nguyên hai endpoint theo file requirment (`POST /api/v1/similarity/scans` và `GET /api/v1/similarity/scans/{scan_id}`).
  - Request và response: giữ nguyên cấu trúc theo file mentor.
  - Các mã HTTP status: lấy bảng 12 mã do Nhóm 1.1 đề xuất làm chuẩn.
  - Trạng thái quét: `processing` (đang quét), `done` (quét thành công), `failed` (quét thất bại).
  - Thêm cấu trúc Error Response JSON gồm `error.code`, `error.message` và `error.details` (nếu cần).
  - Nhóm 1.2 dựa vào đó làm Mock API và polling mỗi 5 giây.

### Evidence 1 — Thống nhất request/response (26/11/2026)

**Thống nhất về API scan:**

![Trao đổi chọn mẫu API scan với Nhóm 1.2](evidence/01-chat-thong-nhat-mau-api-scan.png)

**Mẫu gửi yêu cầu quét và phản hồi `202 Accepted`:**

![Mẫu request và response của API gửi yêu cầu quét](evidence/02-mau-request-response-scan.png)

**Mẫu phản hồi kết quả quét `200 OK`:**

![Mẫu response kết quả quét](evidence/03-mau-response-ket-qua-quet.png)

### Evidence 2 — Thống nhất mã HTTP status (26/11/2026)

**Bảng mã HTTP status Nhóm 1.1 đề xuất:**

![Bảng 12 mã HTTP status](evidence/04-bang-http-status-code.png)

**Team lead Nhóm 1.2 đồng ý:**

![Tin nhắn xác nhận của team lead Nhóm 1.2](evidence/05-chat-nhom-1.2-dong-y.png)

---

## Task 1 — Chuẩn bị bộ dữ liệu Python, đề đếm số nguyên tố nhỏ hơn n *(Nhân, Huy)*

**Mô tả:** 10 bài: 5 bài tự giải bằng các cách khác nhau; 5 bài sao chép từ 5 bài trên bằng các thay đổi như đổi cách trình bày, đổi tên biến, đổi vòng lặp (for ↔ while), đổi cách đánh dấu, viết tương đương.

**Source code / Dữ liệu**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `datasets/week-01/original/solution-01.py` | Thêm mới | Bài gốc 1: sàng Eratosthenes |
| `datasets/week-01/original/solution-02.py` | Thêm mới | Bài gốc 2: sàng chỉ xét số lẻ |
| `datasets/week-01/original/solution-03.py` | Thêm mới | Bài gốc 3: sàng phân đoạn |
| `datasets/week-01/original/solution-04.py` | Thêm mới | Bài gốc 4: sàng tuyến tính |
| `datasets/week-01/original/solution-05.py` | Thêm mới | Bài gốc 5: sàng `bytearray` với phép gán lát cắt |
| `datasets/week-01/copied/copy-01-level-1.py` | Thêm mới | Sao chép bài 1, mức 1: đổi cách trình bày, khoảng trắng |
| `datasets/week-01/copied/copy-02-level-2.py` | Thêm mới | Sao chép bài 2, mức 2: đổi tên tham số và biến |
| `datasets/week-01/copied/copy-03-level-3.py` | Thêm mới | Sao chép bài 3, mức 3: viết lại các vòng lặp (`for`/`while`) |
| `datasets/week-01/copied/copy-04-level-3.py` | Thêm mới | Sao chép bài 4, mức 3: đổi vòng lặp ngoài từ `for` sang `while` |
| `datasets/week-01/copied/copy-05-level-4.py` | Thêm mới | Sao chép bài 5, mức 4: AI viết lại, giữ ý tưởng thuật toán |
| `datasets/week-01/verify/verify_dataset.py` | Thêm mới | Script kiểm tra kết quả của 10 bài: ca biên, giá trị đã biết, đầu vào ngẫu nhiên có seed cố định, `n = 5.000.000` |
| `.gitignore` | Sửa | Bỏ qua file bytecode của Python (`__pycache__/`, `*.py[cod]`) |

**Docs**

| File | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `datasets/week-01/ground-truth.csv` | Thêm mới | Đáp án chuẩn: bản sao nào lấy từ bài gốc nào, mức sao chép và nội dung thay đổi |

---

## Task 2 — Chương trình test để so sánh code dạng văn bản (chuỗi) *(Nhân, Huy)*

**Link gợi ý:** [PR #19](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/19) · commit [`81b61b7`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/81b61b7), [`8aafc83`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/8aafc83)

**Source code**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `experiments/week-01/text-based/TextSimilarityExperiment/Program.cs` | Thêm mới | So sánh 45 cặp từ 10 bài Python bằng `string.Equals`, `string.Contains` và Levenshtein (ngưỡng 0,80), đối chiếu với `ground-truth.csv` rồi xuất file CSV |

**Docs / Kết quả**

| File | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `experiments/week-01/text-based/results.csv` | Thêm mới | Kết quả của 45 cặp: nhãn đúng, kết quả từng phương pháp, khoảng cách và điểm Levenshtein |

**Kết quả thử nghiệm:**

| Phương pháp | Phát hiện đúng | Báo nhầm | Bỏ sót | Loại đúng |
| --- | ---: | ---: | ---: | ---: |
| `string.Equals` | 0 | 0 | 5 | 40 |
| `string.Contains` | 0 | 0 | 5 | 40 |
| Levenshtein (≥ 0,80) | 1 | 0 | 4 | 40 |

- So khớp chính xác đã bỏ sót tất cả 5 cặp sao chép.
- Thuật toán Levenshtein chỉ phát hiện được cặp COPY-04 (mức 3, điểm 0,893).
- Nếu giảm ngưỡng đánh dấu từ 0,80 xuống 0,55 để bắt được cặp sao chép mức 4 (điểm 0,552), thì 3 cặp bài không sao chép cũng bị đánh dấu nhầm.

---

## Task 3 — Tạo prompt và thử nghiệm đánh giá mã nguồn bằng AI *(Vũ, Nguyên)*

**Mô tả:** Tạo prompt, test với một model AI trên bộ dataset đã chuẩn bị, viết nhận xét về output của AI.

**Link gợi ý:** [PR #14](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/14) · commit [`8ea2f61`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/8ea2f61), [`12cb179`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/12cb179), [`4c89261`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/4c89261)

**Source code**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `experiments/week-01/direct-ai/DirectAiExperiment/Program.cs` | Thêm mới | Ghép 45 cặp từ 10 bài Python, gửi từng cặp cho AI, đối chiếu với đáp án và lưu kết quả; chạy lại được để bổ sung cặp còn thiếu, đổi được model và dịch vụ AI qua cấu hình |
| `.env.example` | Thêm mới | Mẫu cấu hình địa chỉ API, API key và model (không chứa key thật) |

**Docs / Kết quả**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `experiments/week-01/direct-ai/prompt.md` | Thêm mới | Prompt `v1` hỏi trực tiếp: yêu cầu AI trả kết luận, điểm giống (0–100) và giải thích |
| `experiments/week-01/direct-ai/results.csv` | Thêm mới | Kết quả 45 cặp: kết luận và điểm của AI, nhãn đúng, thời gian phản hồi, số token |
| `experiments/week-01/direct-ai/responses/` | Thêm mới | 45 file phản hồi gốc của AI, mỗi cặp một file |

**Kết quả thử nghiệm** (model `nvidia/nemotron-3-ultra-550b-a55b:free` qua OpenRouter):

| Phát hiện đúng | Báo nhầm | Bỏ sót | Loại đúng | Thời gian trung bình mỗi cặp | Tổng token (vào / ra) |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 5 | 0 | 0 | 40 | ~28,5 giây | 23.850 / 37.123 |

**Nhận xét về output của AI:**

- AI kết luận đúng cả 45 cặp; điểm giống của các cặp sao chép với bài gốc từ 90 trở lên, còn các cặp không sao chép cao nhất là 40.
- Không câu trả lời nào nêu được số dòng cụ thể, dù prompt có yêu cầu.
- Ở 4/5 cặp sao chép, AI suy đoán ngược chiều (cho rằng bài gốc chép từ bản sao).
- Hạn chế của thử nghiệm: bộ dữ liệu nhỏ, bài ngắn và mới chạy một lượt.

---

## Task 4 — Báo cáo đánh giá 2 cách phát hiện code tương đồng *(Vũ, Nguyên)*

**Link gợi ý:** [PR #20](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/20) · commit [`1bebd06`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/1bebd06), [`1da1a21`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/1da1a21), [`8b4bde1`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/8b4bde1), [`50589f1`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/50589f1), [`63da178`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/63da178), [`083388c`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/083388c)

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `docs/research/week-01/error-analysis.md` | Thêm mới | Báo cáo đối chiếu so khớp văn bản và hỏi trực tiếp AI theo 4 mức sao chép: kết quả, nguyên nhân lỗi, ưu nhược điểm, hướng cải thiện |

**Kết luận của báo cáo:**

| Tiêu chí | So khớp văn bản | Hỏi trực tiếp AI |
| --- | --- | --- |
| Phát hiện 5 cặp sao chép | `Equals`/`Contains` 0/5; Levenshtein 1/5 (2/5 trên bộ dữ liệu đã xóa comment ở `copy-01`) | 5/5 |
| Báo nhầm trên 40 cặp còn lại | 0 | 0 |
| Giải thích | Không có | Có, nhưng còn lỗi (không nêu số dòng, đoán ngược chiều sao chép, lẫn ký tự ngoại ngữ) |
| Tốc độ, chi phí | Chạy cục bộ, không tốn phí API | Khoảng 21,4 phút và 60.973 token cho 45 cặp |

- Cả hai cách làm thô đều không thể dùng riêng lẻ cho sản phẩm hoàn chỉnh.
- Hướng cải thiện: kiến trúc 2 lớp, gồm Lớp 1 (tách code khung, Tree-sitter/Winnowing) lọc cặp nghi vấn và Lớp 2 (AI Harness với JSON Schema, Tool Calling, Self-check Loop) đánh giá ca khó.

---

## Task 5 — Viết file JSON mẫu request/response theo API đã thống nhất *(Hiền)*

**Link gợi ý:** [PR #9](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/9) · commit [`1ac5436`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/1ac5436), [`954dcbd`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/954dcbd), [`eac2830`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/eac2830) · cập nhật mẫu JSON ở commit [`4fd7cce`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/4fd7cce)

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `docs/api/API_CONTRACT.md` | Thêm mới | Hợp đồng API giữa Nhóm 1.1 và Nhóm 1.2 cho việc tạo phiên quét và lấy kết quả |
| `docs/api/examples/post-scan.request.json` | Thêm mới | Mẫu request tạo phiên quét |
| `docs/api/examples/post-scan.response.json` | Thêm mới | Mẫu response tạo phiên quét |
| `docs/api/examples/get-scan.request.json` | Thêm mới | Mẫu request lấy kết quả quét |
| `docs/api/examples/get-scan.response-processing.json` | Thêm mới | Mẫu response khi phiên quét đang xử lý |
| `docs/api/examples/get-scan.response-done.json` | Thêm mới | Mẫu response khi phiên quét đã hoàn tất |

---

## Task 6 — Sơ đồ tuần tự giao tiếp giữa 2 hệ thống, chi tiết các trường *(Thiện)*

**Link gợi ý:** [PR #13](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/13) · commit [`9c26659`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/9c26659), [`bc2f4e9`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/bc2f4e9), [`9892ae2`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/9892ae2)

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `docs/api/diagrams/inter-system-api-workflow-sequence.mmd` | Thêm mới | Mã nguồn Mermaid của sơ đồ tuần tự giao tiếp giữa hai hệ thống, kèm chi tiết các trường |
| `docs/api/diagrams/inter-system-api-workflow-sequence.svg` | Thêm mới | Ảnh xuất của sơ đồ tuần tự |

![Sơ đồ tuần tự giao tiếp giữa 2 hệ thống](../api/diagrams/inter-system-api-workflow-sequence.svg)

---

# TUẦN 2

## Task 7 — Thêm 10 đề, 20 file giải (Python + C++) và hàm lọc template code *(Nhân)*

**Mô tả:** Tìm thêm 10 đề, tạo 20 file giải bằng Python và C++. Dựa trên bộ dữ liệu đó xây dựng hàm lọc template code nhưng giữ nguyên phần lời giải.

**Link gợi ý:** [PR #32](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/32) · commit [`d1d8302`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/d1d8302), [`8ed56e5`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/8ed56e5)

**Source code**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `srcs/backend/CodeSimilarity.Core/Preprocessing/TemplateFilter.cs` | Thêm mới | Hàm `TemplateFilter.Filter` cho Python và C++: che phần code khung bằng khoảng trắng, giữ nguyên lời giải và số dòng, trả về các vùng đã bỏ qua |

**Dữ liệu**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `datasets/code_templates/templates/` | Thêm mới | 10 file code khung của 5 đề LeetCode (Two Sum, Valid Parentheses, Merge Sorted Array, Contains Duplicate, Binary Search), mỗi đề có bản Python và C++ |
| `datasets/code_templates/source_code/` | Thêm mới | 10 file bài giải tương ứng (Python và C++) |

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `docs/preprocessing/template-filter.md` | Thêm mới | Mô tả 5 đề, vùng bị che và kết quả sau lọc |

**Kết quả lọc:** cả 10 cặp (code khung, bài giải) đều đạt khi đối chiếu vùng che, nội dung sau lọc và số dòng.

---

## Task 8 — Thiết kế DB, cài ORM, thiết kế entity, chạy migration *(Hiền)*

**Link gợi ý:** [PR #34](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/34) · commit [`ea5bbf0`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/ea5bbf0), [`d9a606a`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/d9a606a), [`3fa0a7a`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/3fa0a7a), [`10bf449`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/10bf449)

**Source code**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `srcs/backend/CodeSimilarity.Api/Program.cs` | Thêm mới | Điểm khởi động Web API, đăng ký database |
| `srcs/backend/CodeSimilarity.Api/appsettings.json` | Thêm mới | Cấu hình ứng dụng |
| `srcs/backend/CodeSimilarity.Api/appsettings.Development.json` | Thêm mới | Cấu hình môi trường phát triển |
| `srcs/backend/CodeSimilarity.Api/Properties/launchSettings.json` | Thêm mới | Cấu hình chạy ứng dụng |
| `srcs/backend/CodeSimilarity.Api/Data/AppDbContext.cs` | Thêm mới | `DbContext` của Entity Framework Core, cấu hình bảng và quan hệ |
| `srcs/backend/CodeSimilarity.Api/Data/DatabaseServiceCollectionExtensions.cs` | Thêm mới | Đăng ký kết nối PostgreSQL |
| `srcs/backend/CodeSimilarity.Api/Data/Entities/` | Thêm mới | Các entity `Scan`, `Submission`, `PairMatch`, `MatchSegment`, `AiAttempt` và các enum |
| `srcs/backend/CodeSimilarity.Api/Data/Migrations/` | Thêm mới | Migration `InitialCreate` và model snapshot |
| `srcs/backend/CodeSimilarity.Api/Data/SampleDataSeeder.cs` | Thêm mới | Nạp dữ liệu mẫu |

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `docs/database/schema.dbml` | Thêm mới | Thiết kế schema (ERD) cho PostgreSQL |
| `AGENTS.md` | Sửa | Bổ sung lệnh build và migration |

---

## Task 9 — Thiết kế HLD, LLD của dự án *(Hiền)*

**Link gợi ý:** [PR #31](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/31) · commit [`5fdc448`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/5fdc448)

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `docs/design/high-level-design/so-do-hld.jpg` | Thêm mới | Kiến trúc tổng thể: Web UI và Nhóm 1.2 gọi Web API, hàng đợi và worker xử lý, PostgreSQL, DeepSeek API |
| `docs/design/low-level-design/so-do-lld-chi-tiet.png` | Thêm mới | Thiết kế chi tiết theo 5 phần (trình bày, ứng dụng và điều phối, Lớp 1, Lớp 2 AI Harness, lưu trữ): lớp, interface, phương thức, quan hệ phụ thuộc; đánh dấu phần đã có và phần dự kiến |

![Sơ đồ HLD](../design/high-level-design/so-do-hld.jpg)

![Sơ đồ LLD](../design/low-level-design/so-do-lld-chi-tiet.png)

---

## Task 10 — Thêm 10 bài vào dataset *(Nguyên)*

**Link gợi ý:** [PR #33](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/33) · commit [`3a5a117`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/3a5a117), [`66a68fd`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/66a68fd), [`3cf59f2`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/3cf59f2)

**Dữ liệu**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `datasets/week-02/original/` | Thêm mới | 5 bài gốc `solution-06` đến `solution-10`, mỗi bài một cách cài đặt sàng khác nhau |
| `datasets/week-02/copied/` | Thêm mới | 5 bản sao `copy-06` đến `copy-10` ở các mức 1, 2, 3, 3, 4 |
| `experiments/week-02/ai-v1/pairs/pairs-acceptance.csv` | Thêm mới | 5 cặp nghiệm thu: 1 cặp độc lập và 4 cặp sao chép từ mức 1 đến mức 4 |

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `datasets/week-02/ground-truth.csv` | Thêm mới | Đáp án chuẩn: cặp sao chép, mức và mô tả thay đổi |
| `datasets/week-02/submissions.csv` | Thêm mới | Danh sách 20 bài nộp (gồm cả bộ tuần 1) và nguồn gốc |

---

## Task 11 — System prompt v1, output JSON, chạy test 5 cặp mẫu *(Vũ)*

**Mô tả:** Dựa trên prompt tuần 1 viết system prompt v1, output JSON gồm `risk_level`, `matched_line`, `explanation`; chạy test trên 5 cặp mẫu, lưu kết quả từng cặp; viết docs hướng dẫn cấu hình; sửa các lỗi phát sinh.

**Link gợi ý:** [PR #33](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/33) · commit [`51151f8`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/51151f8), [`e5fefdc`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/e5fefdc), [`5d23be5`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/5d23be5), [`612d2fc`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/612d2fc), [`7afb6cb`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/7afb6cb), [`5c70dd9`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/5c70dd9), [`cf5c5d3`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/cf5c5d3), [`b3763e7`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/b3763e7)

**Source code**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `experiments/week-02/ai-v1/prompt/system-prompt-v1.txt` | Thêm mới | System prompt `v1` |
| `experiments/week-02/ai-v1/prompt/output-schema.json` | Thêm mới | Schema JSON đầu ra: `risk_level`, `matched_lines` (`from_line`, `to_line`), `ai_explanation` |
| `experiments/week-02/ai-v1/AiV1Experiment/` | Thêm mới | Chương trình chạy thử: đọc cấu hình và danh sách cặp, đánh số dòng, gọi DeepSeek, kiểm tra JSON và phạm vi dòng, chạy tiếp được và ghi kết quả |
| `experiments/week-02/ai-v1/AiV1Experiment.Tests/` | Thêm mới | Test xUnit dùng client giả, không gọi API thật |

**Dữ liệu / Kết quả**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `experiments/week-02/ai-v1/pairs/pairs-dev.csv` | Thêm mới | 5 cặp tạm dùng khi phát triển |
| `experiments/week-02/ai-v1/results/deepseek-flash/` | Thêm mới | Kết quả từng cặp (`ACC01.json` đến `ACC05.json`) và bảng tổng hợp `summary.csv` |

**Kết quả chạy 5 cặp nghiệm thu** (model `deepseek-flash`, temperature 0):

| Cặp | Mức sao chép | Mức rủi ro mong đợi | AI trả về | Khớp |
| --- | --- | --- | --- | --- |
| `ACC01` | Độc lập | low | low | Có |
| `ACC02` | 1 | high | low | Không |
| `ACC03` | 2 | high | high | Có |
| `ACC04` | 3 | high | high | Có |
| `ACC05` | 4 | high | medium | Không |

- JSON hợp lệ 5/5; mức rủi ro đúng 3/5. Phần giải thích của `ACC04` mô tả ngược chiều thay đổi.
- Thời gian 1,45–2,45 giây mỗi cặp; tổng 5.683 token vào và 846 token ra.

**Lỗi đã sửa:** BUG-01, dùng `--show-prompt` kèm `--run` không dừng sau khi in prompt (sửa ở commit [`cf5c5d3`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/cf5c5d3)).

---

## Task 12 — Test script các trường hợp lỗi, tổng hợp và viết báo cáo *(Nguyên)*

**Mô tả:** Test các trường hợp: đầu vào lỗi, CSV thiếu cột, JSON sai định dạng. Tổng hợp và viết báo cáo.

**Link gợi ý:** [PR #33](https://github.com/1-1-Assessment-Detection/code-similarity-detection/pull/33) · commit [`6150158`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/6150158), [`3b0ebf1`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/3b0ebf1), [`764651d`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/764651d), [`12f52ae`](https://github.com/1-1-Assessment-Detection/code-similarity-detection/commit/12f52ae)

**Docs**

| File / Thư mục | Thêm mới / Sửa | Ý nghĩa |
| --- | --- | --- |
| `docs/research/week-02/ai-v1-test-report.md` | Thêm mới | Báo cáo kiểm thử 23 ca (`TC01`–`TC23`): đầu vào lỗi, CSV thiếu cột, JSON sai định dạng và kiểm tra file kết quả |

**Kết quả kiểm thử:**

- `TC01` (build) đạt. `TC02` chưa chạy được ở lần đầu do môi trường (thiếu runtime .NET 8, bị Application Control chặn).
- `TC03`–`TC04` và `TC06`–`TC17` được đánh giá đạt bằng cách đọc code.
- `TC05` phát hiện lỗi BUG-01; đã sửa và kiểm tra lại.
- Khi chạy lại với `DOTNET_ROLL_FORWARD=Major`, `dotnet test` đạt 72/72.
- `TC18`–`TC23` kiểm tra file kết quả: định dạng và số dòng hợp lệ 5/5, mức rủi ro đúng 3/5.

---

## Task 13 — Thiết kế wireframe UI của ứng dụng trên Figma *(Thiện)*

**Mô tả:** Thiết kế wireframe UI của ứng dụng dự kiến trên Figma, gồm 5 màn hình chính:

1. Tạo phiên quét.
2. Danh sách phiên quét.
3. Xếp hạng cặp nghi vấn.
4. So sánh code side-by-side.
5. Cluster graph.

**Link Figma:** [Code Similarity Detection — Light & Dark Dashboard](https://www.figma.com/design/98xn4Yg9U5RUDOIQdrVFZN/Code-Similarity-Detection-%E2%80%94-Light---Dark-Dashboard?node-id=0-1)

**Thiết kế**

| Màn hình | Light | Dark |
| --- | --- | --- |
| Tạo phiên quét | ![Tạo phiên quét - light](evidence/figma-wireframe-design/light/01%20Tạo%20phiên%20quét%20ZIP.png) | ![Tạo phiên quét - dark](evidence/figma-wireframe-design/dark/01%20Tạo%20phiên%20quét%20ZIP.png) |
| Danh sách phiên quét | ![Danh sách phiên quét - light](evidence/figma-wireframe-design/light/02%20Danh%20sách%20phiên%20quét.png) | ![Danh sách phiên quét - dark](evidence/figma-wireframe-design/dark/02%20Danh%20sách%20phiên%20quét.png) |
| Xếp hạng cặp nghi vấn | ![Xếp hạng cặp nghi vấn - light](evidence/figma-wireframe-design/light/03%20Xếp%20hạng%20cặp%20nghi%20vấn.png) | ![Xếp hạng cặp nghi vấn - dark](evidence/figma-wireframe-design/dark/03%20Xếp%20hạng%20cặp%20nghi%20vấn.png) |
| So sánh code side-by-side | ![So sánh code side-by-side - light](evidence/figma-wireframe-design/light/04%20So%20sánh%20code%20Side-by-Side.png) | ![So sánh code side-by-side - dark](evidence/figma-wireframe-design/dark/04%20So%20sánh%20code%20Side-by-Side.png) |
| Cluster graph | ![Cluster graph - light](evidence/figma-wireframe-design/light/05%20Cluster%20Graph.png) | ![Cluster graph - dark](evidence/figma-wireframe-design/dark/05%20Cluster%20Graph.png) |

---