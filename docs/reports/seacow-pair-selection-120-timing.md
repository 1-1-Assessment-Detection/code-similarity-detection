# Đo thời gian và số cặp đúng: chọn 120 cặp gửi AI

Ngày đo: 29/12/2026. Nhánh `feature/layer1-pair-selection-improvement` (commit `ec60bf9`), 8 worker, model `cds-combo` qua 9router, chạy 1 lần.

Cấu hình chọn cặp: `MaxPairs = 120`, `MaxTier1Pairs = 80` (giống từ 50% trở lên), `MaxTier2Pairs = 40` (giống dưới 50%).

## Kết luận

| | Kết quả |
|---|---|
| Tổng thời gian | **6 phút 3 giây** (so khớp 2,6 giây, AI 360,2 giây) |
| Số cặp AI chấm đúng | **115/120 (95,8%)** |
| Cặp bị lỗi | 0 |
| Lượt gọi AI / token | 583 lượt / 5,74 triệu token |

- 40 cặp dưới 50% có ích rõ rệt: số bài Mức 4 được báo đúng cặp với bài gốc tăng từ **0/40 lên 29/40**.
- 80 cặp từ 50% trở lên đều được AI chấm đúng, nhưng **không làm đổi kết luận nào**: điểm so khớp vốn đã xếp cả 80 cặp ở mức cao.

"Đúng" nghĩa là hai bài cùng xuất phát từ một bài gốc (theo nhãn trong tên file) và AI kết luận mức cao.

## Dữ liệu

File `browser-history-120-L1-L4.zip` thực tế có **100 bài Python**, không phải 120: 5 bài gốc và 95 bài chép (Mức 1: 8, Mức 2: 21, Mức 3: 26, Mức 4: 40). Tổng cộng 4.950 cặp, trong đó 120 cặp được gửi AI.

## Thời gian

| Số cặp AI chấm xong | Thời điểm |
|---|---|
| 30 | 77 giây |
| 60 | 161 giây |
| 80 | 215 giây |
| 100 | 281 giây |
| 120 | 360 giây |

Mỗi cặp mất trung bình 22,6 giây, lâu nhất 43,5 giây. Có 18 cặp phải chấm hơn một lần.

Trang web chỉ chờ AI khoảng 5 phút. Với 120 cặp, web có thể hiện "Hoàn tất" khi AI vẫn còn chấm.

## Số cặp đúng

| Nhóm gửi AI | Số cặp | Cao (đúng) | Trung bình | Thấp |
|---|---|---|---|---|
| Giống từ 50% trở lên | 80 | 80 | 0 | 0 |
| Giống dưới 50% | 40 | 35 | 2 | 3 |
| **Tổng** | **120** | **115** | **2** | **3** |

Nếu tính cả mức trung bình là "có báo nghi ngờ" thì đạt 117/120.

Năm cặp chưa đạt mức cao đều là bài Mức 4 so với bài gốc:

| Cặp | Độ giống | AI kết luận | Lý do AI nêu |
|---|---|---|---|
| SV019 – SV028 | 15,74% | Trung bình | Đoạn trùng có ở 13% số bài trong lớp |
| SV075 – SV028 | 16,63% | Trung bình | Đoạn trùng có ở 13% số bài trong lớp |
| SV068 – SV088 | 13,64% | Thấp | Cho là cách viết thông dụng |
| SV012 – SV088 | 12,98% | Thấp | Cho là cách viết thông dụng |
| SV033 – SV088 | 14,06% | Thấp | Cho là cách viết thông dụng |

## Bài chép được báo đúng cặp với bài gốc

| Mức | Số bài | Không có AI | Có AI |
|---|---|---|---|
| 1 | 8 | 7 | 7 |
| 2 | 21 | 1 | 1 |
| 3 | 26 | 1 | 1 |
| 4 | 40 | 0 | **29** |

Trong 40 bài Mức 4, 32 bài được gửi AI kèm bài gốc: 29 bài được báo, 3 bài bị chấm thấp. 8 bài còn lại không được gửi.

Phần lớn bài Mức 2 và Mức 3 cũng không được gửi kèm bài gốc. Các bài này không bị bỏ sót hẳn: cả 95 bài chép đều bị báo ở ít nhất một cặp, thường là với một bài chép khác, kể cả khi không có AI.

## Đề xuất

Giảm số cặp nhóm từ 50% trở lên và dành chỗ cho nhóm dưới 50%, nhất là các cặp Mức 2, 3, 4 với bài gốc. Có thể thử `MaxTier1Pairs = 20`, `MaxTier2Pairs = 60`: chỉ còn 80 cặp, nên có khả năng nằm trong 5 phút chờ của web. Cấu hình này **chưa được đo**.

## Giới hạn của lần đo

- Cả 120 cặp gửi AI đều là cặp chép thật, nên lần đo này **không cho biết AI có báo oan hay không**. 3.990 cặp khác bài gốc đều được điểm so khớp xếp mức thấp (cao nhất 26,57%) và không gửi AI.
- Mới chạy 1 lần; kết quả AI có thể lệch vài cặp giữa các lần chạy.
- Chạy thẳng phần so khớp và AI, không qua web và không lưu database.
- Chỉ có một đề, bằng Python.

Dữ liệu gốc của lần đo (trên máy người đo): `D:\ai-report\seacow-120-80-40\`.
