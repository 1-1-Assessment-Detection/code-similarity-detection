# Bằng chứng 1 (Tuần 4): Log AI gọi công cụ (Tools)

Trích nguyên văn 1 phiên chạy thật của AI Lớp 2 (Prompt v2) có gọi đầy đủ cả 3 công cụ tra cứu (`xem_doan_giong`, `xem_code_mau_giang_vien`, `dem_tan_suat_ca_lop`).

## Phiên chạy: `cpp/problem_1` — `chatgpt_sub` vs `chatgpt_L1` (Lớp 1: 100.0% -> AI: `high`)

- **Tool:** `xem_doan_giong` (Lần thử 1)
  - **Tham số AI gửi:** `{}`
  - **Kết quả trả về cho AI:**
    ```json
    {"bai_a":[],"bai_b":[]}
    ```

- **Tool:** `xem_code_mau_giang_vien` (Lần thử 1)
  - **Tham số AI gửi:** `{}`
  - **Kết quả trả về cho AI:**
    ```cpp
    #include <iostream>
    #include <string>
    #include <vector>
    using namespace std;

    // Lịch sử duyệt web: lưu các địa chỉ website đã vào
    class BrowserHistory {
    public:
        // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
        void visit(const string& url) {
            // TODO
        }

        // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
        string back() {
            // TODO
            return "";
        }

        // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
        string forward() {
            // TODO
            return "";
        }

        // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
        void listPages() {
            // TODO
        }

        // Xóa toàn bộ lịch sử
        void clearHistory() {
            // TODO
        }

        // Xóa các trang thuộc một website (vd: "example.com")
        void clearSite(const string& site) {
            // TODO
        }

        // Thống kê số lần vào của từng website
        void countVisits() {
            // TODO
        }

        // In ra 3 website được vào nhiều nhất
        void topSites() {
            // TODO
        }

        // Tìm các trang trong lịch sử có chứa từ khóa
        void searchPages(const string& keyword) {
            // TODO
        }

    private:
        // TODO: tự chọn cấu trúc dữ liệu để lưu lịch sử
    };

    int main() {
        BrowserHistory history;
        int choice;
        string text;

        do {
            cout << "\n1. Vao website\n2. Back\n3. Forward\n4. Liet ke\n5. Xoa lich su\n6. Xoa theo website\n7. Thong ke\n8. Top 3 website\n9. Tim kiem\n0. Thoat\nChon: ";
            cin >> choice;
            switch (choice) {
                case 1:
                    cout << "Nhap url: ";
                    cin >> text;
                    history.visit(text);
                    break;
                case 2:
                    cout << "Back: " << history.back() << endl;
                    break;
                case 3:
                    cout << "Forward: " << history.forward() << endl;
                    break;
                case 4:
                    history.listPages();
                    break;
                case 5:
                    history.clearHistory();
                    break;
                case 6:
                    cout << "Nhap website: ";
                    cin >> text;
                    history.clearSite(text);
                    break;
                case 7:
                    history.countVisits();
                    break;
                case 8:
                    history.topSites();
                    break;
                case 9:
                    cout << "Nhap tu khoa: ";
                    cin >> text;
                    history.searchPages(text);
                    break;
            }
        } while (choice != 0);

        return 0;
    }
    ```

- **Tool:** `dem_tan_suat_ca_lop` (Lần thử 1 — gọi lần 1)
  - **Tham số AI gửi:** `{"code_snippet": "        const size_t firstSeparator = url.find_first_of(\":/?#\");\n\n        if (firstSeparator != string::npos &&\n            url.compare(firstSeparator, 3, \"://\") == 0) {\n            start = firstSeparator + 3;\n        } else if (url.compare(0, 2, \"//\") == 0) {\n            start = 2;\n        }"}`
  - **Kết quả trả về cho AI:**
    ```json
    {"so_bai_chua_doan_nay":3,"tong_so_bai":35,"ty_le":0.086,"ghi_chu":"Số bài đã tính cả bài A và bài B nếu chúng chứa đoạn này."}
    ```

- **Tool:** `dem_tan_suat_ca_lop` (Lần thử 1 — gọi lần 2)
  - **Tham số AI gửi:** `{"code_snippet": "        size_t port = string::npos;\n        if (!host.empty() && host.front() == '[') {\n            const size_t bracket = host.find(']');\n            if (bracket != string::npos && host.compare(bracket + 1, 1, \":\") == 0) {\n                port = bracket + 1;\n            }\n        } else {\n            port = host.find(':');\n        }"}`
  - **Kết quả trả về cho AI:**
    ```json
    {"so_bai_chua_doan_nay":3,"tong_so_bai":35,"ty_le":0.086,"ghi_chu":"Số bài đã tính cả bài A và bài B nếu chúng chứa đoạn này."}
    ```

- **Tool:** `dem_tan_suat_ca_lop` (Lần thử 1 — gọi lần 3)
  - **Tham số AI gửi:** `{"code_snippet": "        size_t kept = 0;\n        size_t keptThroughCurrent = 0;\n\n        for (size_t i = 0; i < pages.size(); ++i) {\n            if (getHost(pages[i]) == host) {\n                continue;\n            }\n\n            if (kept != i) {\n                pages[kept] = move(pages[i]);\n            }\n            ++kept;\n\n            if (i < current) {\n                keptThroughCurrent = kept;\n            }\n        }"}`
  - **Kết quả trả về cho AI:**
    ```json
    {"so_bai_chua_doan_nay":2,"tong_so_bai":35,"ty_le":0.057,"ghi_chu":"Số bài đã tính cả bài A và bài B nếu chúng chứa đoạn này."}
    ```

- **Kết luận AI:** `high` — Bài A và Bài B trùng gần như nguyên văn toàn bộ phần xử lý riêng của đề, chỉ đổi tên biến (pages/records, current/cursor, getHost/getHostVal, kept/keptVal) và cách đặt dấu ngoặc; các chi tiết đặc thù như vòng nén mảng với keptThroughCurrent, cách tách host có xử lý '[' và '@', và lambda sắp xếp theo a.second rồi a.first đều giống hệt nhau. Các đoạn này chỉ xuất hiện ở 2-3/35 bài trong lớp nên không phải cách viết phổ biến, và code mẫu giảng viên chỉ có khung hàm rỗng. Vì phần lớn bài, kể cả phần xử lý riêng, chỉ khác tên biến nên mức là high.
