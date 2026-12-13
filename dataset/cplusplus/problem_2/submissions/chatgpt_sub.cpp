#include <iostream>
#include <string>
#include <vector>
#include <algorithm>
#include <memory>
#include <optional>

using namespace std;

// Thời gian có dạng "yyyy-MM-dd HH:mm" nên có thể so sánh trực tiếp hai chuỗi.
struct Visit {
    string timeIn;
    string timeOut;
};

// Một nút của cây AVL, khóa là biển số xe (8 ký tự).
struct Node {
    string plate;
    vector<Visit> visits;
    optional<vector<Visit>::size_type> openVisit;
    Node* left = nullptr;
    Node* right = nullptr;
    int height = 1;

    Node(const string& p) : plate(p) {}
};

class ParkingAVL {
public:
    ParkingAVL() = default;

    ~ParkingAVL() {
        clear(root);
    }

    void addVehicle(const string& plate, const string& timeIn, const string& timeOut) {
        if (plate.size() == 8) {
            root = insert(root, plate, {timeIn, timeOut});
        }
    }

    void removeVehicle(const string& plate) {
        root = erase(root, plate);
    }

    void listInRange(const string& from, const string& to) {
        if (from <= to) {
            printVisitsInRange(root, from, to);
        }
    }

    int countEntriesByDay(const string& day) {
        return countVisitsOnDay(root, day);
    }

private:
    ParkingAVL(const ParkingAVL&) = delete;
    ParkingAVL& operator=(const ParkingAVL&) = delete;

    Node* root = nullptr;

    int height(Node* n) {
        return n ? n->height : 0;
    }

    void updateHeight(Node* n) {
        n->height = 1 + max(height(n->left), height(n->right));
    }

    int balanceFactor(Node* n) {
        return height(n->left) - height(n->right);
    }

    Node* rotateLeft(Node* n) {
        Node* newRoot = n->right;
        n->right = newRoot->left;
        newRoot->left = n;
        updateHeight(n);
        updateHeight(newRoot);
        return newRoot;
    }

    Node* rotateRight(Node* n) {
        Node* newRoot = n->left;
        n->left = newRoot->right;
        newRoot->right = n;
        updateHeight(n);
        updateHeight(newRoot);
        return newRoot;
    }

    Node* rebalance(Node* n) {
        updateHeight(n);
        int balance = balanceFactor(n);

        if (balance > 1) {
            if (balanceFactor(n->left) < 0) {
                n->left = rotateLeft(n->left);
            }
            return rotateRight(n);
        }

        if (balance < -1) {
            if (balanceFactor(n->right) > 0) {
                n->right = rotateRight(n->right);
            }
            return rotateLeft(n);
        }

        return n;
    }

    void recordVisit(Node* n, const Visit& visit) {
        // Mỗi xe có tối đa một lượt chưa ra. Để trống giờ ra khi xe vào,
        // rồi nhập lại cùng giờ vào kèm giờ ra để cập nhật lượt đó.
        if (n->openVisit) {
            Visit& current = n->visits[*n->openVisit];
            if (current.timeIn == visit.timeIn) {
                current.timeOut = visit.timeOut;
                if (!current.timeOut.empty()) {
                    n->openVisit.reset();
                }
                return;
            }
        }

        n->visits.push_back(visit);
        if (visit.timeOut.empty()) {
            n->openVisit = n->visits.size() - 1;
        }
    }

    Node* insert(Node* n, const string& plate, const Visit& visit) {
        if (n == nullptr) {
            auto newNode = make_unique<Node>(plate);
            recordVisit(newNode.get(), visit);
            return newNode.release();
        }

        if (plate < n->plate) {
            n->left = insert(n->left, plate, visit);
        } else if (plate > n->plate) {
            n->right = insert(n->right, plate, visit);
        } else {
            recordVisit(n, visit);
            return n;
        }

        return rebalance(n);
    }

    Node* detachMin(Node* n, Node*& smallest) {
        if (n->left == nullptr) {
            smallest = n;
            return n->right;
        }

        n->left = detachMin(n->left, smallest);
        return rebalance(n);
    }

    Node* erase(Node* n, const string& plate) {
        if (n == nullptr) {
            return nullptr;
        }

        if (plate < n->plate) {
            n->left = erase(n->left, plate);
        } else if (plate > n->plate) {
            n->right = erase(n->right, plate);
        } else {
            if (n->left == nullptr || n->right == nullptr) {
                Node* child = n->left ? n->left : n->right;
                delete n;
                return child;
            }

            Node* successor = nullptr;
            Node* rightSubtree = detachMin(n->right, successor);
            successor->left = n->left;
            successor->right = rightSubtree;
            delete n;
            n = successor;
        }

        return rebalance(n);
    }

    void printVisitsInRange(const Node* n, const string& from, const string& to) {
        if (n == nullptr) {
            return;
        }

        printVisitsInRange(n->left, from, to);
        for (const Visit& visit : n->visits) {
            if (from <= visit.timeIn && visit.timeIn <= to) {
                cout << n->plate << " | " << visit.timeIn << " | "
                     << (visit.timeOut.empty() ? "Chua ra" : visit.timeOut) << '\n';
            }
        }
        printVisitsInRange(n->right, from, to);
    }

    int countVisitsOnDay(const Node* n, const string& day) {
        if (n == nullptr) {
            return 0;
        }

        int count = 0;
        for (const Visit& visit : n->visits) {
            if (visit.timeIn.compare(0, 10, day) == 0) {
                ++count;
            }
        }

        return count + countVisitsOnDay(n->left, day)
                     + countVisitsOnDay(n->right, day);
    }

    void clear(Node* n) {
        if (n == nullptr) {
            return;
        }

        clear(n->left);
        clear(n->right);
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
