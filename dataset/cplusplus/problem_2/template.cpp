#include <iostream>
#include <string>
#include <vector>
using namespace std;

// Thời gian dùng chuỗi dạng "yyyy-MM-dd HH:mm"
// Biển số xe gồm 8 ký tự, dùng làm khóa định danh xe
class ParkingLot {
public:
    // a) Xe vào bãi. Nếu xe chưa có thì thêm mới, nếu đã có thì chỉ thêm lượt vào mới
    void vehicleIn(const string& plate, const string& timeIn) {
        // TODO
    }

    // a) Xe ra khỏi bãi: ghi nhận giờ ra cho lượt vào gần nhất của xe
    void vehicleOut(const string& plate, const string& timeOut) {
        // TODO
    }

    // b) Xóa toàn bộ thông tin của xe khỏi hệ thống
    void removeVehicle(const string& plate) {
        // TODO
    }

    // c) Liệt kê các xe vào bãi trong khoảng [from, to], sắp theo thời gian vào
    void listInRange(const string& from, const string& to) {
        // TODO
    }

    // d) Số lượt xe vào trong một ngày (day dạng "yyyy-MM-dd")
    int countEntriesByDay(const string& day) {
        // TODO
        return 0;
    }

    // e) Liệt kê các xe hiện còn trong bãi (đã vào, chưa ra)
    void listParkedVehicles() {
        // TODO
    }

    // f) In ra xe có lượt ở lại bãi lâu nhất trong một ngày (biển số và số phút)
    void longestStay(const string& day) {
        // TODO
    }

private:
    // TODO: tự chọn cấu trúc dữ liệu để lưu thông tin xe, đảm bảo tra cứu nhanh
};

int main() {
    ParkingLot parking;
    int choice;
    string plate, time1, time2;

    do {
        cout << "\n1. Xe vao\n2. Xe ra\n3. Xoa xe\n4. Liet ke xe vao trong khoang thoi gian\n5. Thong ke luot vao trong ngay\n6. Xe dang trong bai\n7. Xe o lau nhat trong ngay\n0. Thoat\nChon: ";
        cin >> choice;
        cin.ignore();
        switch (choice) {
            case 1:
                cout << "Bien so: ";
                getline(cin, plate);
                cout << "Gio vao (yyyy-MM-dd HH:mm): ";
                getline(cin, time1);
                parking.vehicleIn(plate, time1);
                break;
            case 2:
                cout << "Bien so: ";
                getline(cin, plate);
                cout << "Gio ra (yyyy-MM-dd HH:mm): ";
                getline(cin, time1);
                parking.vehicleOut(plate, time1);
                break;
            case 3:
                cout << "Bien so: ";
                getline(cin, plate);
                parking.removeVehicle(plate);
                break;
            case 4:
                cout << "Tu (yyyy-MM-dd HH:mm): ";
                getline(cin, time1);
                cout << "Den (yyyy-MM-dd HH:mm): ";
                getline(cin, time2);
                parking.listInRange(time1, time2);
                break;
            case 5:
                cout << "Ngay (yyyy-MM-dd): ";
                getline(cin, time1);
                cout << "So luot vao: " << parking.countEntriesByDay(time1) << endl;
                break;
            case 6:
                parking.listParkedVehicles();
                break;
            case 7:
                cout << "Ngay (yyyy-MM-dd): ";
                getline(cin, time1);
                parking.longestStay(time1);
                break;
        }
    } while (choice != 0);

    return 0;
}
