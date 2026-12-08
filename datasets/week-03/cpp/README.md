# Bộ dữ liệu C++ tuần 3 (Issue #41)

Phần dữ liệu của [issue #41](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/41) gồm 25 bài C++ cho cùng 2 đề bài với bộ Python tuần 3 ([#40](../python/README.md)): [LeetCode 204 — Count Primes](../../../docs/research/sample-problem.md) và [LeetCode 1 — Two Sum](../../code_templates/templates/1-two-sum.cpp). Mỗi cặp đối chiếu dùng cùng đề và cùng ngôn ngữ (`cpp`).

## Cấu trúc thư mục

```text
datasets/week-03/cpp/
├── .gitattributes          # Giữ nguyên byte cho 10 file kế thừa trên mọi hệ điều hành
├── original/               # 17 bài (10 bài kế thừa từ tuần 1 + 7 bài gốc độc lập mới)
├── copied/                 # 8 bài biến đổi Mức 1–4 có căn cứ trực tiếp
├── submissions.csv         # Schema 8 cột thống nhất với tuần 2 và tuần 3 Python
├── ground-truth.csv        # Schema 6 cột thống nhất, đường dẫn tương đối từ gốc repo
├── verify/
│   └── verify_dataset.py   # Script kiểm tra CSV, SHA-256 bài cũ, đặc trưng từng Mức 1–4, template và biên dịch C++
└── README.md
```

Dữ liệu của các tuần trước (`datasets/week-01/` và `datasets/week-02/`) được giữ nguyên, không chỉnh sửa. 10 bài C++ từ `datasets/week-01/cpp/` được sao chép nguyên byte sang `datasets/week-03/cpp/original/` với tên file ASCII không dấu cách.

## Xác minh nguồn gốc 10 bài C++ cũ (`datasets/week-01/cpp/`)

10 bài cũ tại `datasets/week-01/cpp/` được thêm ở commit `cc049a6` (tác giả `HienTran`) nhưng chưa có ground truth và ánh xạ bài gốc–bản sao trong repository:

| Mã bài | File tuần 3 | File gốc tuần 1 (`datasets/week-01/cpp/`) | Ghi chú |
| --- | --- | --- | --- |
| `CPP-CP-01`..`05` | `original/cp-legacy-01.cpp`..`05.cpp` | `1.cpp`..`5.cpp` | Giữ nguyên byte; `5.cpp` có lỗi biên `prime[1] = false` khi `n = 0`. |
| `CPP-CP-06` | `original/cp-legacy-06-nguyenban.cpp` | `Nguyen ban.cpp` | Bỏ dấu cách trong tên file; logic đếm ước `count == 0` khác `1.cpp`. |
| `CPP-CP-07`..`10` | `original/cp-legacy-07-doitenbien.cpp`..`10-nhoai.cpp` | `DoiTenBien.cpp`, `DoiVongLap.cpp`, `DoiCauTruc.cpp`, `NhoAI.cpp` | Chưa có xác nhận bài gốc từ tác giả (`DoiVongLap.cpp` vẫn dùng 2 vòng `for` và đổi cận sang `sqrt(i)`; `NhoAI.cpp` dùng mảng tĩnh `bool a[100001]` chỉ hợp lệ với `n <= 100000`). |

Theo yêu cầu của issue, không tự gán nhãn sao chép cho bài cũ khi chưa đủ căn cứ nên cả 10 bài kế thừa được đánh dấu `type=inherited_unverified` trong [`submissions.csv`](submissions.csv) (để trống `original_id` và `level`) và không đưa vào [`ground-truth.csv`](ground-truth.csv).

## Danh mục và nhãn

- [`submissions.csv`](submissions.csv) dùng đúng header 8 cột thống nhất với [`datasets/week-03/python/submissions.csv`](../python/submissions.csv): `submission_id,path,language,problem,type,source,original_id,level`.
- [`ground-truth.csv`](ground-truth.csv) dùng đúng header 6 cột và đường dẫn tương đối từ gốc repo: `copy_id,original_id,copy_path,original_path,level,change_description`.
- `level` (`1`–`4`) ghi mức biến đổi của ca sao chép có căn cứ, không dùng kết quả dự đoán của AI làm nhãn chuẩn.

## Ca đối chiếu theo Issue #41

| Yêu cầu | Ca đối chiếu và căn cứ |
| --- | --- |
| Bài độc lập cùng thuật toán | Count Primes: `CPP-CP-11` (sàng số lẻ) và `CPP-CP-12` (sàng tuyến tính Euler O(n)). Two Sum: `CPP-TS-01` (`unordered_map` một lượt) và `CPP-TS-02` (`unordered_map` hai lượt). |
| Biến đổi Mức 1–4 | Mức 1: `CPP-CP-13` → `CPP-CP-11`, `CPP-TS-06` → `CPP-TS-01`; Mức 2: `CPP-CP-14` → `CPP-CP-11`, `CPP-TS-07` → `CPP-TS-01`; Mức 3: `CPP-CP-15` → `CPP-CP-12`, `CPP-TS-08` → `CPP-TS-03`, `CPP-TS-09` → `CPP-TS-04`; Mức 4: `CPP-TS-10` → `CPP-TS-02`. |
| Dùng chung template | Toàn bộ 10 bài Two Sum (`CPP-TS-01`..`CPP-TS-10`) dùng đúng chữ ký khung trong [`datasets/code_templates/templates/1-two-sum.cpp`](../../code_templates/templates/1-two-sum.cpp) và khác với lời giải mẫu trong `source_code/1-two-sum.cpp`. |

## Kiểm tra

Chạy từ thư mục gốc repository:

```powershell
python datasets/week-03/cpp/verify/verify_dataset.py
python3 datasets/week-03/cpp/verify/verify_dataset.py --run-cpp
```

Dòng đầu chạy kiểm tra tĩnh (và tự biên dịch C++ nếu máy có `g++`/`clang++`), còn dòng thứ hai dùng trên Linux/WSL để bắt buộc biên dịch `-std=c++17 -Wall -Wextra` và chạy test chức năng cho 15 bài mới. Script kiểm tra header CSV khớp `week-02` và `week-03/python`, đủ 25 file, khớp nguyên byte 10 file kế thừa, không tự gán copy cho bài cũ, khớp khung template cho 10 bài Two Sum và đúng đặc trưng từng Mức 1–4.

Kết quả chạy trên WSL Ubuntu với `/usr/bin/g++`: kiểm tra tĩnh đạt cho cả 25 file và 8 cặp ground truth; cả 15 bài C++ mới biên dịch không cảnh báo và qua hết các ca chạy thử (9 ca Two Sum tới mảng 10.000 phần tử và Count Primes tới `n = 5.000.000` ra `348513`).

## Giới hạn nghiệm thu

- 10 bài kế thừa từ `datasets/week-01/cpp/` (commit `cc049a6` của `HienTran`) để trạng thái `inherited_unverified` vì chưa có ánh xạ bài gốc–bản sao trong repo; không tự suy đoán nhãn sao chép.
