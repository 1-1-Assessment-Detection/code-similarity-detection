#include <iostream>
#include <string>
#include <vector>
#include <algorithm>
using namespace std;

// Thời gian dùng chuỗi dạng "yyyy-MM-dd HH:mm" (so sánh chuỗi = so sánh thời gian)
struct Visit {
    string timeIn;
    string timeOut;
};

// Một nút của cây AVL, khóa là biển số xe (8 ký tự)
struct Node {
    string plate;
    vector<Visit> visits;   // các lượt ra vào của xe
    Node* left = nullptr;
    Node* right = nullptr;
    int height = 1;

    Node(const string& p) : plate(p) {}
};

class ParkingAVL {
public:
    // a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào/ra
    void addVehicle(const string& plate, const string& timeIn, const string& timeOut) {
        // TODO
    }

    // b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    void removeVehicle(const string& plate) {
        // TODO
    }

    // c) Liệt kê các xe vào bãi trong khoảng thời gian [from, to]
    void listInRange(const string& from, const string& to) {
        // TODO
    }

    // d) Thống kê số lượt xe vào trong 1 ngày (day dạng "yyyy-MM-dd")
    int countEntriesByDay(const string& day) {
        // TODO
        return 0;
    }

private:
    Node* root = nullptr;

    int height(Node* n) { return n ? n->height : 0; }

    // TODO: các hàm hỗ trợ (xoay trái/phải, cân bằng, tìm kiếm, duyệt cây...)
};

int main() {
    ParkingAVL parking;
    int choice;
    string plate, timeIn, timeOut, from, to, day;

    do {
        cout << "\n1. Them xe\n2. Xoa xe\n3. Liet ke xe trong khoang thoi gian\n4. Thong ke luot vao trong ngay\n0. Thoat\nChon: ";
        cin >> choice;
        cin.ignore();
        switch (choice) {
            case 1:
                cout << "Bien so: ";
                getline(cin, plate);
                cout << "Gio vao (yyyy-MM-dd HH:mm): ";
                getline(cin, timeIn);
                cout << "Gio ra (yyyy-MM-dd HH:mm): ";
                getline(cin, timeOut);
                parking.addVehicle(plate, timeIn, timeOut);
                break;
            case 2:
                cout << "Bien so: ";
                getline(cin, plate);
                parking.removeVehicle(plate);
                break;
            case 3:
                cout << "Tu (yyyy-MM-dd HH:mm): ";
                getline(cin, from);
                cout << "Den (yyyy-MM-dd HH:mm): ";
                getline(cin, to);
                parking.listInRange(from, to);
                break;
            case 4:
                cout << "Ngay (yyyy-MM-dd): ";
                getline(cin, day);
                cout << "So luot vao: " << parking.countEntriesByDay(day) << endl;
                break;
        }
    } while (choice != 0);

    return 0;
}
