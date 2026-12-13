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

/*
 * Giả định từ đề bài:
 * - Biển số xe đầu vào hợp lệ (chuỗi 8 ký tự định danh duy nhất cho mỗi xe).
 * - Mỗi lượt gửi xe lưu cặp (timeIn, timeOut); nếu xe mới vào chưa ra thì timeOut có thể để trống "".
 * - Khi thống kê lượt vào theo ngày hoặc khoảng thời gian, xét dựa trên thời điểm xe vào (timeIn).
 */
class ParkingAVL {
public:
    ~ParkingAVL() {
        clear(root);
    }

    // a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào/ra
    void addVehicle(const string& plate, const string& timeIn, const string& timeOut) {
        root = insertNode(root, plate, timeIn, timeOut);
    }

    // b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    void removeVehicle(const string& plate) {
        bool removed = false;
        root = deleteNode(root, plate, removed);
        if (removed) {
            cout << "Da xoa thong tin xe " << plate << ".\n";
        } else {
            cout << "Khong tim thay xe co bien so " << plate << ".\n";
        }
    }

    // c) Liệt kê các xe vào bãi trong khoảng thời gian [from, to]
    void listInRange(const string& from, const string& to) {
        if (from > to) {
            cout << "Khoang thoi gian khong hop le.\n";
            return;
        }
        bool found = false;
        inOrderListInRange(root, from, to, found);
        if (!found) {
            cout << "Khong co luot xe nao vao bai trong khoang thoi gian nay.\n";
        }
    }

    // d) Thống kê số lượt xe vào trong 1 ngày (day dạng "yyyy-MM-dd")
    int countEntriesByDay(const string& day) {
        if (day.empty()) return 0;
        return countEntriesHelper(root, day);
    }

private:
    Node* root = nullptr;

    int height(Node* n) { return n ? n->height : 0; }

    void updateHeight(Node* n) {
        if (n) {
            n->height = 1 + max(height(n->left), height(n->right));
        }
    }

    int getBalance(Node* n) {
        return n ? height(n->left) - height(n->right) : 0;
    }

    // Xoay phải tại nút y
    Node* rotateRight(Node* y) {
        Node* x = y->left;
        Node* T2 = x->right;

        x->right = y;
        y->left = T2;

        updateHeight(y);
        updateHeight(x);
        return x;
    }

    // Xoay trái tại nút x
    Node* rotateLeft(Node* x) {
        Node* y = x->right;
        Node* T2 = y->left;

        y->left = x;
        x->right = T2;

        updateHeight(x);
        updateHeight(y);
        return y;
    }

    // Cân bằng lại cây tại nút node nếu bị lệch
    Node* rebalance(Node* node) {
        updateHeight(node);
        int balance = getBalance(node);

        // Lệch trái
        if (balance > 1) {
            if (getBalance(node->left) < 0) {
                node->left = rotateLeft(node->left); // Trường hợp Left-Right
            }
            return rotateRight(node); // Trường hợp Left-Left
        }

        // Lệch phải
        if (balance < -1) {
            if (getBalance(node->right) > 0) {
                node->right = rotateRight(node->right); // Trường hợp Right-Left
            }
            return rotateLeft(node); // Trường hợp Right-Right
        }

        return node;
    }

    // Hàm đệ quy thêm xe hoặc cập nhật lượt ra/vào
    Node* insertNode(Node* node, const string& plate, const string& timeIn, const string& timeOut) {
        if (!node) {
            Node* newNode = new Node(plate);
            newNode->visits.push_back({timeIn, timeOut});
            return newNode;
        }

        if (plate < node->plate) {
            node->left = insertNode(node->left, plate, timeIn, timeOut);
        } else if (plate > node->plate) {
            node->right = insertNode(node->right, plate, timeIn, timeOut);
        } else {
            // Xe đã tồn tại: nếu có lượt vào chưa ghi nhận giờ ra và đang cập nhật giờ ra thì điền bổ sung,
            // ngược lại thêm một lượt vào/ra mới.
            bool updatedOpenVisit = false;
            if (!timeOut.empty()) {
                if (timeIn.empty() && !node->visits.empty() && node->visits.back().timeOut.empty()) {
                    node->visits.back().timeOut = timeOut;
                    updatedOpenVisit = true;
                } else {
                    for (auto& v : node->visits) {
                        if (v.timeIn == timeIn && v.timeOut.empty()) {
                            v.timeOut = timeOut;
                            updatedOpenVisit = true;
                            break;
                        }
                    }
                }
            }

            if (!updatedOpenVisit) {
                node->visits.push_back({timeIn, timeOut});
            }
            return node;
        }

        return rebalance(node);
    }

    // Tìm nút có khóa nhỏ nhất (trái nhất) của cây con
    Node* minValueNode(Node* node) {
        Node* current = node;
        while (current && current->left) {
            current = current->left;
        }
        return current;
    }

    // Hàm đệ quy xóa xe theo biển số
    Node* deleteNode(Node* node, const string& plate, bool& removed) {
        if (!node) return nullptr;

        if (plate < node->plate) {
            node->left = deleteNode(node->left, plate, removed);
        } else if (plate > node->plate) {
            node->right = deleteNode(node->right, plate, removed);
        } else {
            removed = true;
            // Nút có 0 hoặc 1 con
            if (!node->left || !node->right) {
                Node* child = node->left ? node->left : node->right;
                delete node;
                return child;
            }

            // Nút có 2 con: thay thế bằng nút nhỏ nhất bên cây con phải
            Node* successor = minValueNode(node->right);
            node->plate = successor->plate;
            node->visits = successor->visits;

            bool dummy = false;
            node->right = deleteNode(node->right, successor->plate, dummy);
        }

        return rebalance(node);
    }

    // Duyệt trung thứ tự để liệt kê các lượt xe vào trong khoảng [from, to]
    void inOrderListInRange(Node* node, const string& from, const string& to, bool& found) {
        if (!node) return;

        inOrderListInRange(node->left, from, to, found);

        for (const auto& v : node->visits) {
            if (v.timeIn >= from && v.timeIn <= to) {
                found = true;
                cout << "Bien so: " << node->plate
                     << " | Vao: " << v.timeIn
                     << " | Ra: " << (v.timeOut.empty() ? "Chua ra" : v.timeOut) << "\n";
            }
        }

        inOrderListInRange(node->right, from, to, found);
    }

    // Đếm tổng số lượt xe vào có ngày trùng với chuỗi day ("yyyy-MM-dd")
    int countEntriesHelper(Node* node, const string& day) {
        if (!node) return 0;

        int count = 0;
        for (const auto& v : node->visits) {
            if (v.timeIn.size() >= day.size() && v.timeIn.compare(0, day.size(), day) == 0) {
                ++count;
            }
        }

        return count + countEntriesHelper(node->left, day) + countEntriesHelper(node->right, day);
    }

    // Giải phóng bộ nhớ toàn bộ cây
    void clear(Node* node) {
        if (!node) return;
        clear(node->left);
        clear(node->right);
        delete node;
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
