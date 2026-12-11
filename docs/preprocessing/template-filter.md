# Code khung mẫu và kết quả lọc của 5 đề

Issue #21 của Nhóm 1.1 dùng 5 đề để kiểm thử hàm `TemplateFilter.Filter`. Mỗi đề có một cặp template và bài nộp cho Python, một cặp cho C++. Các file được ghép theo cùng tên và đuôi mở rộng. [Thư mục template](../../datasets/code_templates/templates) · [Thư mục bài nộp mẫu](../../datasets/code_templates/source_code)

## Kết quả tổng hợp

Lần chạy thử trên 10 cặp đã đối chiếu vùng che, nội dung sau lọc và số dòng. Số dòng sau lọc được đếm lại từ `FilteredCode`. Cả 10 cặp đều đạt và giữ nguyên số dòng.

| Đề | Python trước → sau | C++ trước → sau |
| --- | ---: | ---: |
| Two Sum | 11 → 11 | 23 → 23 |
| Valid Parentheses | 12 → 12 | 31 → 31 |
| Merge Sorted Array | 14 → 14 | 22 → 22 |
| Contains Duplicate | 10 → 10 | 18 → 18 |
| Binary Search | 15 → 15 | 24 → 24 |

## Mô tả từng đề

Trong mỗi khối kết quả, số bên trái là số dòng gốc. Dòng trống sau khi lọc được hiển thị bằng số dòng và dấu `|`. Đối chiếu với bảng vùng che để biết dòng nào chứa code khung bị che.

Các số dòng trong phần dưới tính trên **bài nộp gốc**. Với Python, `pass` trong template là chỗ điền lời giải. Các bài nộp mẫu đã thay `pass` bằng thân hàm, nên vùng che bao gồm khai báo lớp và chữ ký hàm. Với C++, phần khung chung gồm `#include` có trong template, `using namespace std;`, khai báo lớp, `public:`, chữ ký hàm và dấu đóng tương ứng của hàm và lớp.

### 1. Two Sum

Cho mảng số nguyên `nums` và giá trị `target`. Trả về chỉ số của hai phần tử có tổng bằng `target`. Cặp file có tên `1-two-sum.py` và `1-two-sum.cpp`.

**Template Python**

```python
class Solution(object):
    def twoSum(self, nums, target):
        pass
```

**Template C++**

```cpp
#include <vector>
using namespace std;

class Solution {
public:
    vector<int> twoSum(vector<int>& nums, int target) {
    }
};
```

| Ngôn ngữ | Dòng có vùng che | Phần còn lại sau khi lọc |
| --- | --- | --- |
| Python | 1, 2 | Tạo từ điển `index_by_value`, duyệt mảng, tra số bù `target - value` và trả về cặp chỉ số. |
| C++ | 1, 3, 5, 6, 7, 22, 23 | Giữ `#include <unordered_map>`, bảng `indexByValue`, vòng lặp tra số bù và lệnh trả về kết quả. |

**Kết quả sau khi lọc (Python)**

```text
 1 |
 2 |
 3 |         index_by_value = {}
 4 |
 5 |         for index, value in enumerate(nums):
 6 |             complement = target - value
 7 |             if complement in index_by_value:
 8 |                 return [index_by_value[complement], index]
 9 |             index_by_value[value] = index
10 |
11 |         return []
```

**Kết quả sau khi lọc (C++)**

```text
 1 |
 2 | #include <unordered_map>
 3 |
 4 |
 5 |
 6 |
 7 |
 8 |         unordered_map<int, int> indexByValue;
 9 |
10 |         for (int i = 0; i < static_cast<int>(nums.size()); ++i) {
11 |             int complement = target - nums[i];
12 |             auto match = indexByValue.find(complement);
13 |
14 |             if (match != indexByValue.end()) {
15 |                 return {match->second, i};
16 |             }
17 |
18 |             indexByValue[nums[i]] = i;
19 |         }
20 |
21 |         return {};
22 |
23 |
```

### 2. Valid Parentheses

Cho chuỗi `s` chứa các ký tự ngoặc `()[]{}`. Trả về giá trị đúng nếu mọi dấu mở có dấu đóng cùng loại theo thứ tự lồng nhau. Cặp file có tên `2-valid-parentheses.py` và `2-valid-parentheses.cpp`.

**Template Python**

```python
class Solution(object):
    def isValid(self, s):
        pass
```

**Template C++**

```cpp
#include <string>
using namespace std;

class Solution {
public:
    bool isValid(string s) {
    }
};
```

| Ngôn ngữ | Dòng có vùng che | Phần còn lại sau khi lọc |
| --- | --- | --- |
| Python | 1, 2 | Bảng `closing_by_opening` và danh sách `expected_closings` dùng như ngăn xếp. Khi gặp dấu đóng, chương trình đối chiếu với phần tử trên cùng. |
| C++ | 1, 3, 5, 6, 7, 30, 31 | Giữ `#include <stack>`, ngăn xếp `expectedClosings`, các nhánh `switch` và điều kiện phát hiện dấu đóng sai. |

**Kết quả sau khi lọc (Python)**

```text
 1 |
 2 |
 3 |         closing_by_opening = {"(": ")", "[": "]", "{": "}"}
 4 |         expected_closings = []
 5 |
 6 |         for bracket in s:
 7 |             if bracket in closing_by_opening:
 8 |                 expected_closings.append(closing_by_opening[bracket])
 9 |             elif not expected_closings or expected_closings.pop() != bracket:
10 |                 return False
11 |
12 |         return not expected_closings
```

**Kết quả sau khi lọc (C++)**

```text
 1 |
 2 | #include <stack>
 3 |
 4 |
 5 |
 6 |
 7 |
 8 |         stack<char> expectedClosings;
 9 |
10 |         for (char bracket : s) {
11 |             switch (bracket) {
12 |                 case '(':
13 |                     expectedClosings.push(')');
14 |                     break;
15 |                 case '[':
16 |                     expectedClosings.push(']');
17 |                     break;
18 |                 case '{':
19 |                     expectedClosings.push('}');
20 |                     break;
21 |                 default:
22 |                     if (expectedClosings.empty() || expectedClosings.top() != bracket) {
23 |                         return false;
24 |                     }
25 |                     expectedClosings.pop();
26 |             }
27 |         }
28 |
29 |         return expectedClosings.empty();
30 |
31 |
```

### 3. Merge Sorted Array

Cho hai mảng đã sắp xếp. `nums1` có `m` phần tử ban đầu và chỗ trống cho `n` phần tử của `nums2`. Bài làm ghi kết quả đã trộn vào `nums1`. Cặp file có tên `3-merge-sorted-array.py` và `3-merge-sorted-array.cpp`.

**Template Python**

```python
class Solution(object):
    def merge(self, nums1, m, nums2, n):
        pass
```

**Template C++**

```cpp
#include <vector>
using namespace std;

class Solution {
public:
    void merge(vector<int>& nums1, int m, vector<int>& nums2, int n) {
    }
};
```

| Ngôn ngữ | Dòng có vùng che | Phần còn lại sau khi lọc |
| --- | --- | --- |
| Python | 1, 2 | Hai chỉ số đọc `first`, `second`, chỉ số ghi `write_index` và vòng lặp đưa phần tử lớn hơn về cuối `nums1`. |
| C++ | 1, 2, 4, 5, 6, 21, 22 | Các chỉ số `first`, `second`, `writeIndex` cùng phần so sánh, gán và lùi chỉ số. |

**Kết quả sau khi lọc (Python)**

```text
 1 |
 2 |
 3 |         first = m - 1
 4 |         second = n - 1
 5 |         write_index = m + n - 1
 6 |
 7 |         while second >= 0:
 8 |             if first >= 0 and nums1[first] > nums2[second]:
 9 |                 nums1[write_index] = nums1[first]
10 |                 first -= 1
11 |             else:
12 |                 nums1[write_index] = nums2[second]
13 |                 second -= 1
14 |             write_index -= 1
```

**Kết quả sau khi lọc (C++)**

```text
 1 |
 2 |
 3 |
 4 |
 5 |
 6 |
 7 |         int first = m - 1;
 8 |         int second = n - 1;
 9 |         int writeIndex = m + n - 1;
10 |
11 |         while (second >= 0) {
12 |             if (first >= 0 && nums1[first] > nums2[second]) {
13 |                 nums1[writeIndex] = nums1[first];
14 |                 --first;
15 |             } else {
16 |                 nums1[writeIndex] = nums2[second];
17 |                 --second;
18 |             }
19 |             --writeIndex;
20 |         }
21 |
22 |
```

### 4. Contains Duplicate

Cho mảng số nguyên `nums`. Trả về giá trị đúng nếu có ít nhất một giá trị xuất hiện nhiều lần. Cặp file có tên `4-contains-duplicate.py` và `4-contains-duplicate.cpp`.

**Template Python**

```python
class Solution(object):
    def containsDuplicate(self, nums):
        pass
```

**Template C++**

```cpp
#include <vector>
using namespace std;

class Solution {
public:
    bool containsDuplicate(vector<int>& nums) {
    }
};
```

| Ngôn ngữ | Dòng có vùng che | Phần còn lại sau khi lọc |
| --- | --- | --- |
| Python | 1, 2 | Tập hợp `seen`, điều kiện `value in seen`, thao tác ghi nhận giá trị mới và các lệnh trả kết quả. |
| C++ | 1, 3, 5, 6, 7, 17, 18 | Giữ `#include <unordered_set>`, tập hợp `seen` và điều kiện phát hiện phần tử đã tồn tại khi gọi `insert`. |

**Kết quả sau khi lọc (Python)**

```text
 1 |
 2 |
 3 |         seen = set()
 4 |
 5 |         for value in nums:
 6 |             if value in seen:
 7 |                 return True
 8 |             seen.add(value)
 9 |
10 |         return False
```

**Kết quả sau khi lọc (C++)**

```text
 1 |
 2 | #include <unordered_set>
 3 |
 4 |
 5 |
 6 |
 7 |
 8 |         unordered_set<int> seen;
 9 |
10 |         for (int value : nums) {
11 |             if (!seen.insert(value).second) {
12 |                 return true;
13 |             }
14 |         }
15 |
16 |         return false;
17 |
18 |
```

### 5. Binary Search

Cho mảng đã sắp xếp `nums` và giá trị `target`. Trả về chỉ số của `target` nếu tìm thấy, hoặc `-1` nếu giá trị không xuất hiện. Cặp file có tên `5-binary-search.py` và `5-binary-search.cpp`.

**Template Python**

```python
class Solution(object):
    def search(self, nums, target):
        pass
```

**Template C++**

```cpp
#include <vector>
using namespace std;

class Solution {
public:
    int search(vector<int>& nums, int target) {
    }
};
```

| Ngôn ngữ | Dòng có vùng che | Phần còn lại sau khi lọc |
| --- | --- | --- |
| Python | 1, 2 | Hai biên `left`, `right`, phép tính `middle`, các nhánh thu hẹp phạm vi và lệnh trả `-1` khi tìm hết. |
| C++ | 1, 2, 4, 5, 6, 23, 24 | Phép lấy kích thước mảng, vòng lặp tính điểm giữa, điều kiện trả chỉ số và cập nhật hai biên. |

**Kết quả sau khi lọc (Python)**

```text
 1 |
 2 |
 3 |         left = 0
 4 |         right = len(nums) - 1
 5 |
 6 |         while left <= right:
 7 |             middle = left + (right - left) // 2
 8 |             if nums[middle] == target:
 9 |                 return middle
10 |             if nums[middle] < target:
11 |                 left = middle + 1
12 |             else:
13 |                 right = middle - 1
14 |
15 |         return -1
```

**Kết quả sau khi lọc (C++)**

```text
 1 |
 2 |
 3 |
 4 |
 5 |
 6 |
 7 |         int left = 0;
 8 |         int right = static_cast<int>(nums.size()) - 1;
 9 |
10 |         while (left <= right) {
11 |             int middle = left + (right - left) / 2;
12 |             if (nums[middle] == target) {
13 |                 return middle;
14 |             }
15 |             if (nums[middle] < target) {
16 |                 left = middle + 1;
17 |             } else {
18 |                 right = middle - 1;
19 |             }
20 |         }
21 |
22 |         return -1;
23 |
24 |
```

## Đọc kết quả của bộ lọc

`TemplateFilter.Filter(sourceCode, templateCode, language)` nhận mã bài nộp, mã khung và ngôn ngữ `SourceLanguage.Python` hoặc `SourceLanguage.Cpp`. Bộ lọc tách token rồi đối chiếu các khai báo hoặc câu lệnh trong phạm vi tương ứng. Một đơn vị phải xuất hiện đúng một lần ở cả hai phía trong phạm vi đó mới được che. Dấu đóng khối C++ được đối chiếu theo khai báo mở của chính khối.

| Thuộc tính | Ý nghĩa |
| --- | --- |
| `FilteredCode` | Phần khớp được thay bằng dấu cách. Ký tự xuống dòng và nội dung ngoài vùng che được giữ nguyên. |
| `IgnoredRegions` | Tọa độ trên mã gốc, theo thứ tự xuất hiện. Dòng và cột UTF-16 bắt đầu từ 1. Điểm kết thúc nằm ngay sau ký tự cuối của vùng. Một tab tính là một đơn vị UTF-16. |
| `OriginalLineCount` và `FilteredLineCount` | Số dòng vật lý trước và sau khi lọc. `CRLF`, `LF` và `CR` được tính là dấu xuống dòng. Chuỗi rỗng có 0 dòng. Dấu xuống dòng cuối chuỗi kết thúc dòng hiện tại. |

Với ví dụ trong Issue #21, vùng `(1, 1) → (1, 13)` che `def solve():` trên dòng 1. Dòng 1 vẫn tồn tại dưới dạng 12 dấu cách, còn nội dung ở dòng 2–4 giữ nguyên.

```text
1 | [12 dấu cách]
2 |     n = int(input())
3 |     result = n * 2
4 |     print(result)
```

### Phạm vi nhận diện

- Khác biệt về khoảng trắng giữa các token vẫn có thể khớp. Chú thích giữa các token và nội dung ngoài vùng khớp được giữ lại. Khung đã đổi tên hoặc đổi cấu trúc có thể còn lại trong kết quả.
- Bộ lọc giữ các khối điều khiển để tránh ghép nhầm các nhánh. Cú pháp chưa hỗ trợ, chẳng hạn f-string Python hoặc chỉ thị C++ ngoài `#include` trực tiếp, có thể khiến bộ lọc trả nguyên bài gốc cùng danh sách vùng rỗng. Một số dạng khai báo như constructor viết trực tiếp trong lớp C++ có thể khiến một phần khung còn lại.
- Template rỗng hoặc chỉ có khoảng trắng trả về bài gốc. Mã nguồn hoặc template `null` và giá trị ngôn ngữ ngoài enum báo lỗi đối số. Mã đã che dùng cho phép so sánh và có thể mất cú pháp cần thiết để chạy hoặc biên dịch.

## Chuẩn hóa và ánh xạ trong bộ lọc Lớp 1

`WinnowingDetector` giữ mã gốc của mỗi bài nộp để tra tọa độ. Bộ quét chuẩn hóa khoảng trắng trình bày của bài và template theo cùng quy tắc, giữ nội dung literal và thụt lề Python. Mỗi bài được ghi vào tệp tạm riêng. Bộ quét đọc tệp tạm rồi tự dọn tệp khi đóng. Với cú pháp đang được parser phục hồi hoặc có dấu nối dòng, bước này sao nguyên văn để giữ cách phân tích hiện có.

`TemplateFilter` đối chiếu nội dung tệp tạm với template đã chuẩn hóa. Lớp 1 dùng cây cú pháp để bổ sung vùng khung khi lexer chưa nhận diện đủ. Khi tạo fingerprint, nó loại token trong vùng khung và tách các đoạn ở hai phía của vùng bị loại. Cách tính điểm vẫn dựa trên số token khớp một-một sau lọc.

Khi tạo tệp tạm, bộ chuẩn hóa ghi bảng ánh xạ offset UTF-16 sang mã gốc. `PairMatcher` dùng bảng này để quy đổi hai đầu của từng đoạn khớp trước khi tạo `PairMatch`. Mỗi `MatchedRegion` giữ khoảng dòng và cột gốc của cả hai bài, bắt đầu từ 1 và có đầu cuối loại trừ. AI Harness đọc khoảng này trực tiếp trên mã gốc. API vẫn chiếu `matched_lines` theo phía bài đang được báo cáo.

## Sử dụng hàm trong mã C#

Dùng [TemplateFilter.cs](../../srcs/backend/CodeSimilarity.Core/Preprocessing/TemplateFilter.cs) qua project `CodeSimilarity.Core` (.NET 8). Chạy lệnh build từ thư mục gốc repository.

```powershell
dotnet restore srcs/backend/CodeSimilarity.Core/CodeSimilarity.Core.csproj
dotnet build srcs/backend/CodeSimilarity.Core/CodeSimilarity.Core.csproj --no-restore
```

Trong ứng dụng C# tham chiếu `CodeSimilarity.Core`, đọc cặp file và truyền ngôn ngữ tương ứng. Ví dụ dưới đây dùng đường dẫn tính từ thư mục gốc repository.

```csharp
using System;
using System.IO;
using CodeSimilarity.Core.Preprocessing;

var sourceCode = File.ReadAllText("datasets/code_templates/source_code/1-two-sum.py");
var templateCode = File.ReadAllText("datasets/code_templates/templates/1-two-sum.py");
var result = TemplateFilter.Filter(sourceCode, templateCode, SourceLanguage.Python);

using var reader = new StringReader(result.FilteredCode);
var countedLines = 0;
while (reader.ReadLine() is not null)
{
    countedLines++;
}

Console.WriteLine($"{result.OriginalLineCount} → {countedLines}"); // 11 → 11
```

Để dùng cho đề khác, truyền template và bài nộp của đề đó. Chọn `SourceLanguage.Cpp` khi cả hai file là C++.

