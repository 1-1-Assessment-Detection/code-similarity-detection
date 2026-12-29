# Thời gian AI chấm `variants.zip` — trước và sau khi thêm worker

- **Ngày đo:** 2026-12-28 | **Dữ liệu:** `variants.zip`, 30 bài C++ và 1 code mẫu | **Số cặp AI phải chấm:** 30
- **Cách đo:** tải file lên qua API như giảng viên dùng web, tính từ lúc gửi file đến khi AI chấm xong cặp cuối. Mỗi bên chạy 1 lượt trên cùng máy, không chồng lên nhau, cùng prompt v4 và cùng cấu hình AI `cds-combo` (9router).

## 1. Kết luận

**Thời gian giảm từ 17 phút xuống 3 phút 26 giây, nhanh hơn khoảng 5 lần. Kết quả chấm không đổi.**

| | Trước (chấm từng cặp) | Sau (6 worker) |
| :--- | :---: | :---: |
| **Tổng thời gian** | **1.019,1 giây (16 phút 59 giây)** | **205,9 giây (3 phút 26 giây)** |
| Trong đó: so khớp thuật toán, trả kết quả đầu | 4,7 giây | 4,0 giây |
| Trong đó: AI chấm | 1.014,5 giây | 201,9 giây |
| Chấm xong 10 cặp | 381,2 giây | 82,5 giây |
| Chấm xong 20 cặp | 710,8 giây | 139,9 giây |
| Thời gian AI trung bình cho một cặp | 33,6 giây | 37,1 giây |
| Cặp chấm lỗi | 0/30 | 0/30 |
| Số lần gọi AI | 202 | 199 |
| Tổng token | 2.429.522 | 2.387.278 |

Từng cặp không nhanh hơn. Hệ thống nhanh hơn vì 6 cặp được chấm cùng lúc. Chi phí token gần như không đổi.

> **Cập nhật cùng ngày:** với 8 worker và luật "chỉ trả lại khi cần", thời gian còn **90,8 giây**, nhanh hơn ban đầu khoảng 11 lần, vẫn đúng 30/30. Xem [mục 6](#6-cập-nhật-8-worker).

## 2. Kết quả chấm có thay đổi không

| | Trước | Sau |
| :--- | :---: | :---: |
| Mức nghi vấn giống nhau giữa hai lượt | 30/30 | 30/30 |
| Đúng với đáp án (cả 30 cặp đều là bài chép cùng một gốc, phải là `high`) | 30/30 | 30/30 |

File này **không có cặp tự làm nào** trong 30 cặp gửi AI, nên lượt đo này không kiểm tra được việc báo nhầm. Prompt và cách chấm từng cặp không bị sửa. Số liệu báo nhầm của v4 nằm ở [v2-vs-v4-fp-reduction.md](v2-vs-v4-fp-reduction.md).

## 3. Đã thay đổi gì

- **Chấm nhiều cặp cùng lúc:** các cặp của một lượt quét được chia cho 6 worker, worker nào rảnh thì lấy cặp tiếp theo. Áp dụng cho cả file ZIP và lượt quét của Nhóm 1.2.
- **Lưu dần (file ZIP):** cặp nào xong thì lưu và hiện ngay, một cặp chấm lâu không chặn các cặp khác.
- **AI báo bận:** hệ thống chờ 2, 5 rồi 10 giây và gửi lại, trước đây cặp đó bị tính là lỗi luôn. Trong lượt đo này AI không báo lỗi lần nào, nên phần này mới được kiểm tra bằng test tự động.
- **Chỉnh số worker:** đổi `AIProvider:Workers` trong cấu hình. Lúc đo ở trên mặc định là 6, nay là 8 (mục 6).

## 4. Hạn chế

- Mỗi bên chỉ đo 1 lượt. Tốc độ của dịch vụ AI thay đổi theo thời điểm, nên con số "5 lần" có thể xê dịch.
- Trong lúc đo lượt "trước", máy có chạy thêm test tự động. Ảnh hưởng dự kiến nhỏ vì gần như toàn bộ thời gian là chờ AI trả lời.
- Các lượt quét vẫn xếp hàng: hai file tải lên cùng lúc thì file sau chờ file trước chấm xong.

## 5. Cách kiểm tra lại

1. Chạy backend, tải `variants.zip` lên và tính giờ đến khi không còn cặp nào chờ AI.
2. Để đo lại kiểu cũ, đặt `AIProvider:Workers` = `1`, khởi động lại backend rồi tải lại file.

Hai lượt đo trên lưu trong database local: `scan_8d42e524c52a` (trước) và `scan_d4a38b738685` (sau).

## 6. Cập nhật: 8 worker

So với lượt 6 worker ở mục 1, bản này có thêm ba thay đổi:

- **Mặc định 8 worker** thay vì 6.
- **Chỉ trả lại khi cần:** AI chấm `high` và bằng chứng phủ từ nửa bài trở lên thì nhận luôn, không bắt AI đếm tần suất rồi chấm lại.
- **Tự giảm khi AI bận:** AI báo bận thì số lượt gọi cùng lúc giảm một nửa, chạy ổn thì tăng dần lại tới 8.

### Lượt 8 worker mới nhất

| | Ban đầu (từng cặp) | 6 worker (mục 1) | 8 worker |
| :--- | :---: | :---: | :---: |
| **Tổng thời gian** | 1.019,1 giây | 205,9 giây | **90,8 giây** |
| Trong đó: so khớp thuật toán, trả kết quả đầu | 4,7 giây | 4,0 giây | 4,1 giây |
| Trong đó: AI chấm | 1.014,5 giây | 201,9 giây | 86,7 giây |
| Chấm xong 10 cặp | 381,2 giây | 82,5 giây | 33,8 giây |
| Chấm xong 20 cặp | 710,8 giây | 139,9 giây | 51,8 giây |
| Thời gian AI trung bình cho một cặp | 33,6 giây | 37,1 giây | 18,1 giây |
| Đúng với đáp án (`high`) | 30/30 | 30/30 | 30/30 |
| Cặp chấm lỗi | 0/30 | 0/30 | 0/30 |
| Số lần gọi AI | 202 | 199 | 121 |
| Tổng token | 2.429.522 | 2.387.278 | 1.358.698 |

### Riêng việc tăng từ 6 lên 8 worker giúp được bao nhiêu

Các lượt dưới đây đều đã có luật "chỉ trả lại khi cần", xếp theo thứ tự đo. Tất cả đều đúng 30/30, không cặp nào lỗi.

| Số worker | Tổng thời gian (giây) | Số lần gọi AI | Tổng token | Mã lượt quét |
| :---: | :---: | :---: | :---: | :--- |
| 6 | 117,0 | 126 | 1.417.771 | `scan_336fabbf6f2b` |
| 8 | 82,2 | 105 | 1.138.073 | `scan_4fc3be5aca6e` |
| 6 | 110,4 | 108 | 1.180.967 | `scan_7e89fe4460cd` |
| 8 | 88,4 | 119 | 1.306.587 | `scan_68a9b19636b6` |
| 8 | 95,3 | 119 | 1.305.067 | `scan_72d61992a3cd` |
| 12 | 74,0 | 130 | 1.455.912 | `scan_ab5ea55f120b` |
| 8 | 81,3 | 112 | 1.244.559 | `scan_960dc3c437c3` |
| 12 | 74,4 | 125 | 1.396.484 | `scan_26425389fc33` |
| 8 (mới nhất) | 90,8 | 121 | 1.358.698 | `scan_d54e03c2ea7f` |

- **6 lên 8 worker:** trung bình từ 113,7 xuống 87,6 giây, nhanh hơn khoảng 23%.
- **8 lên 12 worker:** đo liền nhau chỉ nhanh hơn khoảng 7 giây, nên giữ mặc định 8.
- **Token giảm** chủ yếu nhờ luật "chỉ trả lại khi cần", không phải nhờ thêm worker.
- AI chưa báo bận trong các lượt đo này, nên phần tự giảm mới được kiểm tra bằng test tự động.
