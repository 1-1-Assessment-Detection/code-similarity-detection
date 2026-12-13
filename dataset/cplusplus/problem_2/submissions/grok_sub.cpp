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
        root = insert(root, plate, timeIn, timeOut);
    }

    // b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    void removeVehicle(const string& plate) {
        root = remove(root, plate);
    }

    // c) Liệt kê các xe vào bãi trong khoảng thời gian [from, to]
    void listInRange(const string& from, const string& to) {
        // Giả định: in ra biển số và các lượt có timeIn nằm trong [from, to]
        inOrderList(root, from, to);
    }

    // d) Thống kê số lượt xe vào trong 1 ngày (day dạng "yyyy-MM-dd")
    int countEntriesByDay(const string& day) {
        return countDay(root, day);
    }

private:
    Node* root = nullptr;

    int height(Node* n) { return n ? n->height : 0; }

    int getBalance(Node* n) {
        return n ? height(n->left) - height(n->right) : 0;
    }

    void updateHeight(Node* n) {
        if (n) n->height = 1 + max(height(n->left), height(n->right));
    }

    Node* rotateRight(Node* y) {
        Node* x = y->left;
        Node* T2 = x->right;
        x->right = y;
        y->left = T2;
        updateHeight(y);
        updateHeight(x);
        return x;
    }

    Node* rotateLeft(Node* x) {
        Node* y = x->right;
        Node* T2 = y->left;
        y->left = x;
        x->right = T2;
        updateHeight(x);
        updateHeight(y);
        return y;
    }

    Node* balance(Node* n) {
        if (!n) return n;
        updateHeight(n);
        int bal = getBalance(n);

        // Left Left
        if (bal > 1 && getBalance(n->left) >= 0)
            return rotateRight(n);

        // Left Right
        if (bal > 1 && getBalance(n->left) < 0) {
            n->left = rotateLeft(n->left);
            return rotateRight(n);
        }

        // Right Right
        if (bal < -1 && getBalance(n->right) <= 0)
            return rotateLeft(n);

        // Right Left
        if (bal < -1 && getBalance(n->right) > 0) {
            n->right = rotateRight(n->right);
            return rotateLeft(n);
        }

        return n;
    }

    Node* insert(Node* node, const string& plate, const string& timeIn, const string& timeOut) {
        if (!node) {
            Node* newNode = new Node(plate);
            newNode->visits.push_back({timeIn, timeOut});
            return newNode;
        }

        if (plate < node->plate)
            node->left = insert(node->left, plate, timeIn, timeOut);
        else if (plate > node->plate)
            node->right = insert(node->right, plate, timeIn, timeOut);
        else {
            // Xe đã tồn tại: chỉ thêm lượt mới
            node->visits.push_back({timeIn, timeOut});
            return node; // không cần cân bằng lại vì cấu trúc cây không đổi
        }

        return balance(node);
    }

    Node* minValueNode(Node* node) {
        Node* current = node;
        while (current && current->left)
            current = current->left;
        return current;
    }

    Node* remove(Node* node, const string& plate) {
        if (!node) return node;

        if (plate < node->plate)
            node->left = remove(node->left, plate);
        else if (plate > node->plate)
            node->right = remove(node->right, plate);
        else {
            // Tìm thấy node cần xóa
            if (!node->left || !node->right) {
                Node* temp = node->left ? node->left : node->right;
                if (!temp) {
                    // không có con
                    temp = node;
                    node = nullptr;
                } else {
                    // một con
                    *node = *temp;
                }
                delete temp;
            } else {
                // hai con: lấy successor
                Node* temp = minValueNode(node->right);
                node->plate = temp->plate;
                node->visits = temp->visits;
                node->right = remove(node->right, temp->plate);
            }
        }

        if (!node) return node;
        return balance(node);
    }

    void inOrderList(Node* node, const string& from, const string& to) {
        if (!node) return;
        inOrderList(node->left, from, to);

        bool hasMatch = false;
        for (const auto& v : node->visits) {
            if (v.timeIn >= from && v.timeIn <= to) {
                if (!hasMatch) {
                    cout << "Bien so: " << node->plate << endl;
                    hasMatch = true;
                }
                cout << "  Vao: " << v.timeIn << " - Ra: " << v.timeOut << endl;
            }
        }

        inOrderList(node->right, from, to);
    }

    int countDay(Node* node, const string& day) {
        if (!node) return 0;
        int cnt = 0;
        for (const auto& v : node->visits) {
            // timeIn dạng "yyyy-MM-dd HH:mm" -> lấy 10 ký tự đầu so với day
            if (v.timeIn.size() >= 10 && v.timeIn.substr(0, 10) == day)
                ++cnt;
        }
        return cnt + countDay(node->left, day) + countDay(node->right, day);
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
