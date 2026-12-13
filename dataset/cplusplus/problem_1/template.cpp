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
