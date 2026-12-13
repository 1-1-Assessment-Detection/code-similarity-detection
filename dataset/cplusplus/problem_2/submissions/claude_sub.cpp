#include <iostream>
#include <string>
#include <vector>
#include <algorithm>
#include <cctype>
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

/*
 * Các giả định:
 * - Biển số gồm đúng 8 ký tự, không phân biệt chữ hoa/thường.
 * - Giờ ra để trống nghĩa là xe vẫn đang ở trong bãi.
 * - Ghi nhận xe ra: nhập lại biển số, để trống giờ vào (hoặc nhập đúng giờ vào
 *   của lượt đang gửi) rồi nhập giờ ra.
 * - Các lượt gửi của cùng một xe không được chồng lên nhau về thời gian.
 * - visits luôn được giữ theo thứ tự tăng dần của timeIn để tìm nhị phân.
 */
class ParkingAVL {
public:
    ParkingAVL() = default;
    ParkingAVL(const ParkingAVL&) = delete;
    ParkingAVL& operator=(const ParkingAVL&) = delete;
    ~ParkingAVL() { destroy(root); }

    // a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào/ra
    void addVehicle(const string& plate, const string& timeIn, const string& timeOut) {
        string key = normalize(plate);
        if (key.size() != 8) {
            cout << "Bien so phai co dung 8 ky tu!\n";
            return;
        }
        if ((!timeIn.empty() && !isValidTime(timeIn)) ||
            (!timeOut.empty() && !isValidTime(timeOut))) {
            cout << "Thoi gian khong dung dinh dang yyyy-MM-dd HH:mm!\n";
            return;
        }

        Node* node = findNode(key);

        // Không nhập giờ vào: đây là thao tác ghi nhận xe ra
        if (timeIn.empty()) {
            Visit* open = node ? findOpenVisit(node) : nullptr;
            if (!open) {
                cout << "Xe khong co trong bai, khong the ghi gio ra!\n";
            } else if (timeOut.empty()) {
                cout << "Chua nhap gio ra!\n";
            } else {
                closeVisit(*open, timeOut);
            }
            return;
        }

        if (!timeOut.empty() && timeOut < timeIn) {
            cout << "Gio ra phai sau gio vao!\n";
            return;
        }

        bool isNew = (node == nullptr);
        if (isNew) {
            root = insert(root, key, node);   // node trỏ tới nút vừa tạo
        } else {
            // Trùng giờ vào với một lượt đã có
            for (Visit& v : node->visits) {
                if (v.timeIn != timeIn) continue;
                if (v.timeOut.empty() && !timeOut.empty())
                    closeVisit(v, timeOut);
                else
                    cout << "Luot vao nay da duoc ghi nhan!\n";
                return;
            }
            if (isOverlapped(node, timeIn, timeOut)) {
                cout << "Thoi gian bi trung voi mot luot gui khac cua xe!\n";
                return;
            }
        }

        auto pos = firstFrom(node->visits, timeIn);
        node->visits.insert(pos, Visit{timeIn, timeOut});
        cout << (isNew ? "Da them xe moi.\n" : "Da them luot gui cho xe.\n");
    }

    // b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    void removeVehicle(const string& plate) {
        bool removed = false;
        root = erase(root, normalize(plate), removed);
        cout << (removed ? "Da xoa xe.\n" : "Khong tim thay xe!\n");
    }

    // c) Liệt kê các xe vào bãi trong khoảng thời gian [from, to]
    void listInRange(const string& from, const string& to) {
        if (!isValidTime(from) || !isValidTime(to) || from > to) {
            cout << "Khoang thoi gian khong hop le!\n";
            return;
        }
        int total = 0;
        listRec(root, from, to, total);
        if (total == 0)
            cout << "Khong co xe nao vao trong khoang thoi gian nay.\n";
        else
            cout << "Tong so luot vao: " << total << endl;
    }

    // d) Thống kê số lượt xe vào trong 1 ngày (day dạng "yyyy-MM-dd")
    int countEntriesByDay(const string& day) {
        string from = day + " 00:00";
        string to = day + " 23:59";
        if (!isValidTime(from)) {
            cout << "Ngay khong hop le!\n";
            return 0;
        }
        return countRec(root, from, to);
    }

private:
    Node* root = nullptr;

    int height(Node* n) { return n ? n->height : 0; }

    // ---------- Xử lý dữ liệu nhập ----------

    string normalize(const string& plate) {
        string key = plate;
        for (char& c : key)
            c = toupper(static_cast<unsigned char>(c));
        return key;
    }

    bool isValidTime(const string& t) {
        const string pattern = "dddd-dd-dd dd:dd";   // d là vị trí chữ số
        if (t.size() != pattern.size()) return false;
        for (size_t i = 0; i < t.size(); i++) {
            if (pattern[i] == 'd') {
                if (!isdigit(static_cast<unsigned char>(t[i]))) return false;
            } else if (t[i] != pattern[i]) {
                return false;
            }
        }

        int year = stoi(t.substr(0, 4));
        int month = stoi(t.substr(5, 2));
        int day = stoi(t.substr(8, 2));
        int hour = stoi(t.substr(11, 2));
        int minute = stoi(t.substr(14, 2));
        if (month < 1 || month > 12 || hour > 23 || minute > 59) return false;

        int days[] = {31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31};
        if ((year % 4 == 0 && year % 100 != 0) || year % 400 == 0) days[1] = 29;
        return day >= 1 && day <= days[month - 1];
    }

    // ---------- Xử lý các lượt gửi ----------

    // Lượt đầu tiên có timeIn >= t (tìm nhị phân)
    vector<Visit>::iterator firstFrom(vector<Visit>& visits, const string& t) {
        return lower_bound(visits.begin(), visits.end(), t,
                           [](const Visit& v, const string& value) {
                               return v.timeIn < value;
                           });
    }

    Visit* findOpenVisit(Node* node) {
        for (Visit& v : node->visits)
            if (v.timeOut.empty()) return &v;
        return nullptr;
    }

    void closeVisit(Visit& v, const string& timeOut) {
        if (timeOut < v.timeIn) {
            cout << "Gio ra phai sau gio vao!\n";
            return;
        }
        v.timeOut = timeOut;
        cout << "Da ghi nhan gio ra.\n";
    }

    bool isOverlapped(Node* node, const string& timeIn, const string& timeOut) {
        const string INF = "9999-99-99 99:99";   // dùng cho lượt chưa ra
        string end = timeOut.empty() ? INF : timeOut;
        for (const Visit& v : node->visits) {
            string vEnd = v.timeOut.empty() ? INF : v.timeOut;
            if (timeIn < vEnd && v.timeIn < end) return true;
        }
        return false;
    }

    // ---------- Các thao tác trên cây AVL ----------

    void updateHeight(Node* n) {
        n->height = 1 + max(height(n->left), height(n->right));
    }

    Node* rotateRight(Node* y) {
        Node* x = y->left;
        y->left = x->right;
        x->right = y;
        updateHeight(y);
        updateHeight(x);
        return x;
    }

    Node* rotateLeft(Node* x) {
        Node* y = x->right;
        x->right = y->left;
        y->left = x;
        updateHeight(x);
        updateHeight(y);
        return y;
    }

    // Cập nhật chiều cao và cân bằng lại nút n, trả về gốc mới của cây con
    Node* rebalance(Node* n) {
        updateHeight(n);
        int diff = height(n->left) - height(n->right);
        if (diff > 1) {
            if (height(n->left->left) < height(n->left->right))
                n->left = rotateLeft(n->left);       // trường hợp Trái - Phải
            return rotateRight(n);
        }
        if (diff < -1) {
            if (height(n->right->right) < height(n->right->left))
                n->right = rotateRight(n->right);    // trường hợp Phải - Trái
            return rotateLeft(n);
        }
        return n;
    }

    Node* findNode(const string& key) {
        Node* cur = root;
        while (cur && cur->plate != key)
            cur = key < cur->plate ? cur->left : cur->right;
        return cur;
    }

    // Chỉ gọi khi key chưa có trong cây
    Node* insert(Node* n, const string& key, Node*& created) {
        if (!n) {
            created = new Node(key);
            return created;
        }
        if (key < n->plate)
            n->left = insert(n->left, key, created);
        else
            n->right = insert(n->right, key, created);
        return rebalance(n);
    }

    // Tách nút nhỏ nhất ra khỏi cây con
    Node* detachMin(Node* n, Node*& minNode) {
        if (!n->left) {
            minNode = n;
            return n->right;
        }
        n->left = detachMin(n->left, minNode);
        return rebalance(n);
    }

    Node* erase(Node* n, const string& key, bool& removed) {
        if (!n) return nullptr;

        if (key < n->plate) {
            n->left = erase(n->left, key, removed);
        } else if (key > n->plate) {
            n->right = erase(n->right, key, removed);
        } else {
            removed = true;
            Node* left = n->left;
            Node* right = n->right;
            delete n;
            if (!right) return left;

            // Đưa nút kế tiếp (nhỏ nhất bên phải) lên thay thế
            Node* successor = nullptr;
            right = detachMin(right, successor);
            successor->left = left;
            successor->right = right;
            return rebalance(successor);
        }
        return rebalance(n);
    }

    // ---------- Duyệt cây ----------

    // Duyệt giữa để kết quả được in theo thứ tự biển số
    void listRec(Node* n, const string& from, const string& to, int& total) {
        if (!n) return;
        listRec(n->left, from, to, total);
        for (auto it = firstFrom(n->visits, from);
             it != n->visits.end() && it->timeIn <= to; ++it) {
            cout << n->plate << " | vao: " << it->timeIn << " | ra: "
                 << (it->timeOut.empty() ? "(chua ra)" : it->timeOut) << endl;
            total++;
        }
        listRec(n->right, from, to, total);
    }

    int countRec(Node* n, const string& from, const string& to) {
        if (!n) return 0;
        int count = 0;
        for (auto it = firstFrom(n->visits, from);
             it != n->visits.end() && it->timeIn <= to; ++it)
            count++;
        return count + countRec(n->left, from, to) + countRec(n->right, from, to);
    }

    void destroy(Node* n) {
        if (!n) return;
        destroy(n->left);
        destroy(n->right);
        delete n;
    }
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
