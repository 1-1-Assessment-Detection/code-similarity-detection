#include <iostream>
#include <string>
#include <vector>
using namespace std;

// Lịch sử duyệt web: lưu danh sách địa chỉ website đã vào
class BrowserHistory {
public:
    // Vào một website mới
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

    // Liệt kê danh sách các trang website đã mở
    void listPages() {
        // TODO
    }

    // Xóa lịch sử các website đã vào
    void clearHistory() {
        // TODO
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        // TODO
    }

private:
    // TODO: tự chọn cấu trúc dữ liệu để lưu lịch sử
};

int main() {
    BrowserHistory history;
    int choice;
    string url;

    do {
        cout << "\n1. Vao website\n2. Back\n3. Forward\n4. Liet ke\n5. Xoa lich su\n6. Thong ke\n0. Thoat\nChon: ";
        cin >> choice;
        switch (choice) {
            case 1:
                cout << "Nhap url: ";
                cin >> url;
                history.visit(url);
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
                history.countVisits();
                break;
        }
    } while (choice != 0);

    return 0;
}
