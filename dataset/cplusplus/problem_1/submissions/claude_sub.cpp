#include <iostream>
#include <string>
#include <vector>
#include <map>
#include <algorithm>
#include <cctype>
using namespace std;

/*
 * Cấu trúc dữ liệu: danh sách liên kết đôi, head là trang cũ nhất, tail là trang
 * mới nhất, current là trang đang xem. Back/Forward chỉ cần dời con trỏ current.
 *
 * Các giả định:
 * - Website là phần tên miền của url, không phân biệt hoa thường, bỏ "www." và cổng.
 *   Tên miền con (vd: mail.example.com) được coi là một website khác.
 * - Thống kê tính trên các trang còn trong lịch sử, nên trang đã bị xóa hoặc
 *   bị bỏ khi mở trang mới thì không được đếm.
 * - Tìm kiếm không phân biệt hoa thường.
 */

// Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory {
public:
    BrowserHistory() : head(nullptr), tail(nullptr), current(nullptr) {}

    ~BrowserHistory() {
        freeAll();
    }

    // Không cho sao chép để tránh giải phóng một node hai lần
    BrowserHistory(const BrowserHistory&) = delete;
    BrowserHistory& operator=(const BrowserHistory&) = delete;

    // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    void visit(const string& url) {
        // current luôn khác null khi danh sách không rỗng
        while (tail != current) {
            removeNode(tail);
        }

        Node* node = new Node(url);
        if (tail == nullptr) {
            head = tail = node;
        } else {
            node->prev = tail;
            tail->next = node;
            tail = node;
        }
        current = node;
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (current == nullptr || current->prev == nullptr) {
            return "";
        }
        current = current->prev;
        return current->url;
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (current == nullptr || current->next == nullptr) {
            return "";
        }
        current = current->next;
        return current->url;
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        if (head == nullptr) {
            cout << "Lich su rong." << endl;
            return;
        }

        int index = 1;
        for (Node* p = tail; p != nullptr; p = p->prev) {
            cout << index++ << ". " << p->url;
            if (p == current) {
                cout << "  <- dang xem";
            }
            cout << endl;
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        freeAll();
        cout << "Da xoa toan bo lich su." << endl;
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
        string target = getSite(site);
        int removed = 0;

        Node* p = head;
        while (p != nullptr) {
            Node* nextNode = p->next; // lưu lại trước khi xóa p
            if (getSite(p->url) == target) {
                removeNode(p);
                removed++;
            }
            p = nextNode;
        }

        cout << "Da xoa " << removed << " trang cua " << target << "." << endl;
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        map<string, int> counts = buildCounts();
        if (counts.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }

        for (const auto& item : counts) {
            cout << item.first << ": " << item.second << " lan" << endl;
        }
    }

    // In ra 3 website được vào nhiều nhất
    void topSites() {
        map<string, int> counts = buildCounts();
        if (counts.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }

        vector<pair<string, int>> sites(counts.begin(), counts.end());

        // Nhiều lượt vào đứng trước, bằng nhau thì xếp theo tên
        sort(sites.begin(), sites.end(),
             [](const pair<string, int>& a, const pair<string, int>& b) {
                 if (a.second != b.second) {
                     return a.second > b.second;
                 }
                 return a.first < b.first;
             });

        for (size_t i = 0; i < sites.size() && i < 3; i++) {
            cout << i + 1 << ". " << sites[i].first << " (" << sites[i].second << " lan)" << endl;
        }
    }

    // Tìm các trang trong lịch sử có chứa từ khóa
    void searchPages(const string& keyword) {
        string key = toLower(keyword);
        bool found = false;

        // Duyệt từ mới đến cũ, giống thứ tự khi liệt kê
        for (Node* p = tail; p != nullptr; p = p->prev) {
            if (toLower(p->url).find(key) != string::npos) {
                cout << "- " << p->url << endl;
                found = true;
            }
        }

        if (!found) {
            cout << "Khong tim thay trang nao." << endl;
        }
    }

private:
    struct Node {
        string url;
        Node* prev;
        Node* next;

        Node(const string& u) : url(u), prev(nullptr), next(nullptr) {}
    };

    Node* head;
    Node* tail;
    Node* current;

    // Gỡ một node khỏi danh sách và giải phóng nó
    void removeNode(Node* node) {
        // Nếu xóa trang đang xem thì lùi về trang trước, không có thì lấy trang sau
        if (node == current) {
            current = (node->prev != nullptr) ? node->prev : node->next;
        }

        if (node->prev != nullptr) {
            node->prev->next = node->next;
        } else {
            head = node->next;
        }

        if (node->next != nullptr) {
            node->next->prev = node->prev;
        } else {
            tail = node->prev;
        }

        delete node;
    }

    void freeAll() {
        while (head != nullptr) {
            removeNode(head);
        }
    }

    // Đếm số lần xuất hiện của từng website trong lịch sử
    map<string, int> buildCounts() const {
        map<string, int> counts;
        for (Node* p = head; p != nullptr; p = p->next) {
            counts[getSite(p->url)]++;
        }
        return counts;
    }

    static string toLower(string s) {
        for (char& c : s) {
            c = static_cast<char>(tolower(static_cast<unsigned char>(c)));
        }
        return s;
    }

    // Lấy tên website từ url, vd: "https://www.Example.com:80/a?x=1" -> "example.com"
    static string getSite(const string& url) {
        size_t start = 0;
        size_t scheme = url.find("://");
        // "://" phải nằm trước dấu '/' đầu tiên, tránh nhầm với url nằm trong tham số
        if (scheme != string::npos && scheme < url.find('/')) {
            start = scheme + 3;
        }

        size_t end = url.find_first_of("/?#", start);
        string host = url.substr(start, end == string::npos ? string::npos : end - start);

        size_t port = host.find(':');
        if (port != string::npos) {
            host.erase(port);
        }

        host = toLower(host);
        if (host.compare(0, 4, "www.") == 0) {
            host.erase(0, 4);
        }
        return host;
    }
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
