# Bộ dữ liệu Python tuần 3

Phần dữ liệu của [issue #40](https://github.com/1-1-Assessment-Detection/code-similarity-detection/issues/40) gồm 20 bài [Count Primes](../../../docs/research/sample-problem.md) kế thừa từ tuần 1–2 và 5 lời giải Python đã được công bố cho [LeetCode 1 — Two Sum](https://leetcode.com/problems/two-sum/). Mỗi cặp đối chiếu dùng cùng đề và cùng ngôn ngữ.

## Nguồn của 5 lời giải Two Sum

Các nguồn dưới đây được cố định theo commit. Cả năm file thuộc đề ID `1`. Chưa xác minh được ID bài nộp LeetCode của từng file. [Template Python dùng để đối chiếu chữ ký](../../code_templates/templates/1-two-sum.py)

| File | Nguồn và tác giả hoặc người đóng góp | Quyền sử dụng và thay đổi khi nhập |
| --- | --- | --- |
| `two-sum-01.py` | Abhishek Chaudhary, kho đồng bộ lời giải của `theabbie`. [File nguồn](https://github.com/theabbie/leetcode/blob/d18cd7128696f37a8a0b24416b5662f5291578d4/two-sum.py) · [Commit của file](https://github.com/theabbie/leetcode/commit/c7f7ca1e00961c139e435f59b574c54db32d59ad) | MIT, giữ nguyên byte. |
| `two-sum-02.py` | Kho `kamyu104/LeetCode-Solutions`, commit cuối sửa file do Allen Liu thực hiện. [File nguồn](https://github.com/kamyu104/LeetCode-Solutions/blob/cc2703d886cd2a90bfaae0cb4248468f111f3673/Python/two-sum.py) · [Commit của file](https://github.com/kamyu104/LeetCode-Solutions/commit/cc2703d886cd2a90bfaae0cb4248468f111f3673) | MIT, giữ nguyên byte. Thay bản `walkccc/LeetCode` trước đó để có cặp dùng đúng khung template. |
| `two-sum-03.py` | `LONGNEW` đóng góp lời giải hai con trỏ, bản quyền kho ghi Qiyuan Gong. [File nguồn](https://github.com/qiyuangong/leetcode/blob/a6f3b711afecd57ba6fdced8554af3f9f87cbaac/python/001_Two_Sum.py) · [Commit của file](https://github.com/qiyuangong/leetcode/commit/9c0ddc4ef9522c90ef020cb0608f86acded02f12) | MIT, giữ nguyên byte. |
| `two-sum-04.py` | `neetcode-gh`, kho lời giải công khai. [File nguồn](https://github.com/neetcode-gh/leetcode/blob/e3ba7727bd2bfefa0f3ba7970c9663f95c884cf4/python/0001-two-sum.py) · [Commit của file](https://github.com/neetcode-gh/leetcode/commit/55561bc4f5e106f40b62765286e45d325dba3f1f) | MIT, giữ nguyên byte. |
| `copied/two-sum-06.py` | Ví dụ Python do LC Tracker công bố, có ghi công NeetCode. [Trang nguồn](https://lc-tracker.app/library/two-sum/explanation) · [Bài NeetCode được dẫn](https://github.com/neetcode-gh/leetcode/blob/3186ede2ea4c4788e87be4b509bf2b66d5eba0e9/articles/two-integer-sum.md) | MIT. Trích nguyên khối Python từ trang, chuẩn hóa xuống dòng LF và giữ một dòng kết thúc file. |

Tác giả `theabbie` mô tả bộ sưu tập công khai của mình là các lời giải đã được chấp nhận. Bản nhập lấy từ commit `Leetcode submissions` trong kho tác giả. Ba file còn lại trong `original/` là lời giải công khai trên GitHub, với trạng thái nộp trên LeetCode chưa xác minh. File trong `copied/` là ví dụ đã xuất bản, dùng làm ca kiểm tra dẫn xuất. [Giới thiệu dataset của theabbie](https://www.kaggle.com/writeups/theabbie/leetcode)

SHA-256 của năm file nhập nằm trong [`verify_dataset.py`](verify/verify_dataset.py). Bốn file trong `original/` giữ nguyên byte của nguồn. [Thông báo giấy phép](#giấy-phép-của-mã-nhập)

## Danh mục và nhãn

- [`submissions.csv`](submissions.csv) giữ schema và 20 dòng cũ. Bốn lời giải Two Sum trong `original/` có `type=collected`. Ví dụ LC Tracker có `type=copied`, trỏ tới mã NeetCode `PY-W3-04` ở Mức 1.
- [`ground-truth.csv`](ground-truth.csv) giữ schema cũ, kế thừa 10 quan hệ Count Primes và ghi thêm quan hệ `PY-W3-06` → `PY-W3-04`. Hai CSV dùng đường dẫn tương đối từ gốc repo. [Ground truth tuần 1](../../week-01/ground-truth.csv) · [Ground truth tuần 2](../../week-02/ground-truth.csv)

LC Tracker ghi rõ ví dụ được chuyển thể từ NeetCode. AST của lớp `Solution` khớp giữa ví dụ LC Tracker, bài NeetCode mà trang đó dẫn và file `PY-W3-04` đã nhập. LC Tracker thêm `from typing import List` ngoài lớp. Mức 1 ghi nhận phần lời giải `Solution` được chép nguyên bản. Chín cặp Two Sum còn lại có trạng thái **chưa xác minh**, kể cả khi mã hoặc tác giả khác nhau. Cặp vắng mặt trong CSV không mặc định mang nhãn âm. `level` mô tả mức biến đổi, còn `risk_level` là đầu ra đánh giá của hệ thống. [Yêu cầu mentor](../../../docs/requirments/nhom-1.1-code-similarity-detection.md)

## Ca đối chiếu theo Issue #40

| Yêu cầu | Ca đối chiếu và căn cứ |
| --- | --- |
| Hai bài độc lập cùng thuật toán | `ORIG-07` và `ORIG-09` cùng dùng sàng Eratosthenes với mảng đánh dấu. Một bài đếm trực tiếp số nguyên tố, bài kia đếm hợp số rồi lấy tổng trừ đi. Tính độc lập được kế thừa từ ghi nhận của nhóm cho ca `ACC01`. [Tài liệu tuần 2](../../week-02/README.md#5-cặp-nghiệm-thu-bàn-giao-cho-29) · [Ca ACC01](../../../experiments/week-02/ai-v1/pairs/pairs-acceptance.csv) |
| Biến đổi Mức 1–4 | Mức 1 `COPY-01` → `ORIG-01`, Mức 2 `COPY-02` → `ORIG-02`, Mức 3 `COPY-03` → `ORIG-03`, Mức 4 `COPY-05` → `ORIG-05`. Các mức và mô tả biến đổi lấy từ nhãn kế thừa. [Ground truth](ground-truth.csv) |
| Cùng khung bài tập | `PY-W3-02` và `PY-W3-03` giữ đúng khung template Python Two Sum: `class Solution(object):` và `def twoSum(self, nums, target):`. `TemplateFilter` của Core che dòng 4–5 của `PY-W3-02` và dòng 1, 48 của `PY-W3-03`. Điểm Lớp 1 của cặp giảm từ 28,4 khi không dùng template xuống 16,6 khi có template. Quan hệ giữa hai lời giải vẫn chưa xác minh. `PY-W3-01` và `PY-W3-04` chỉ cùng chữ ký có chú giải kiểu nên không bị template che. [Template](../../code_templates/templates/1-two-sum.py) |

## Kiểm tra

Từ gốc repo, chạy kiểm tra tĩnh bằng Python 3. Bộ kiểm tra xác nhận CSV, ID, đường dẫn, cú pháp và SHA-256 của năm file nhập. Nó cũng kiểm tra ca `ACC01` theo hồ sơ tuần 2, độ phủ Mức 1–4, cặp Two Sum giữ đúng khung template và AST của cặp dẫn xuất. Kiểm tra tĩnh chỉ đọc và biên dịch cú pháp bài nộp.

```powershell
py -3 datasets/week-03/python/verify/verify_dataset.py
```

Bộ kiểm tra chức năng có 9 ca cho mỗi bài, gồm ví dụ chuẩn, số âm, số 0, phần tử trùng, đáp án có chỉ số 0, biên giá trị và mảng 10.000 phần tử. Nó kiểm tra hai chỉ số hợp lệ, khác nhau và có tổng đúng, chấp nhận cả hai thứ tự. Trình kiểm tra cung cấp `typing.List` cho các lời giải dùng chú giải kiểu mà không sửa mã nguồn. Chạy từ gốc repo trong container tắt mạng, với dữ liệu gắn chỉ đọc.

```powershell
$dataset = (Resolve-Path 'datasets/week-03/python').Path
docker pull python:3.13-slim
docker run --rm --pull=never --network none --read-only --cap-drop ALL --security-opt no-new-privileges --memory 256m --cpus 1 --pids-limit 64 --user 65534:65534 --mount "type=bind,source=$dataset,target=/repo/datasets/week-03/python,readonly" python:3.13-slim python -B /repo/datasets/week-03/python/verify/verify_dataset.py --run-two-sum
```

Kiểm tra tĩnh đạt với 25 file, 10 cặp Count Primes kế thừa và 1 cặp Two Sum có căn cứ. Cả 5 lời giải Two Sum, gồm `two-sum-02.py` bản `kamyu104`, qua 9 ca chức năng mỗi bài, tổng cộng 45/45 lượt trong Docker (chạy lại ngày 08/12/2026). Image dùng để kiểm tra có digest `sha256:168d3a5d10f2152f8e8d77b6843ac82c22a846cfefeef7afdf9aa630404e82a7`.

## Giới hạn nghiệm thu

Bộ Python có đủ 25 file và có ca đối chiếu cho từng nhóm yêu cầu ở trên. Nguồn công khai và quyền sử dụng đã ghi cho cả năm lời giải Two Sum. ID bài nộp trên LeetCode của từng file và quan hệ của chín cặp Two Sum còn lại chưa được xác minh. Bộ năm lời giải công khai hiện chưa đủ để đo tỷ lệ báo nhầm trên bài nộp thật.

## Giấy phép của mã nhập

```text
MIT License

two-sum-01.py | theabbie/leetcode
Copyright (c) 2022 Abhishek Chaudhary
https://github.com/theabbie/leetcode/blob/d18cd7128696f37a8a0b24416b5662f5291578d4/LICENSE

two-sum-02.py | kamyu104/LeetCode-Solutions
Copyright (c) 2018 https://github.com/kamyu104/LeetCode-Solutions
https://github.com/kamyu104/LeetCode-Solutions/blob/cc2703d886cd2a90bfaae0cb4248468f111f3673/LICENSE.md

two-sum-03.py | qiyuangong/leetcode
Copyright (c) 2016 Qiyuan Gong
https://github.com/qiyuangong/leetcode/blob/a6f3b711afecd57ba6fdced8554af3f9f87cbaac/LICENSE

two-sum-04.py | neetcode-gh/leetcode
Copyright (c) 2022 neetcode-gh
https://github.com/neetcode-gh/leetcode/blob/e3ba7727bd2bfefa0f3ba7970c9663f95c884cf4/LICENSE

copied/two-sum-06.py | LC Tracker, adapted from neetcode-gh/leetcode
Copyright (c) 2022 neetcode-gh
https://lc-tracker.app/neetcode-license.txt

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
