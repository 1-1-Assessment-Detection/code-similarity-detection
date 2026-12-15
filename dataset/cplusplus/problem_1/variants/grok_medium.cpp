#include <iostream>
#include <string>
#include <vector>
#include <map>
#include <algorithm>
#include <utility>
using namespace std;

// Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory {
public:
    ~BrowserHistory() {
        releaseAll();
    }

    // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    void visit(const string& url) {
        if (url.empty()) {
            return;
        }
        Entry* node = (current != nullptr) ? current->next : head;
        while (node != nullptr) {
            Entry* nextNode = node->next;
            delete node;
            node = nextNode;
        }
        if (current != nullptr) {
            current->next = nullptr;
            tail = current;
        } else {
            head = nullptr;
            tail = nullptr;
        }
        Entry* added = new Entry(url);
        if (tail != nullptr) {
            tail->next = added;
        } else {
            head = added;
        }
        tail = added;
        current = added;
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (current == nullptr || current == head) {
            return "";
        }
        Entry* node = head;
        while (node->next != current) {
            node = node->next;
        }
        current = node;
        return current->addr;
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (current == nullptr || current->next == nullptr) {
            return "";
        }
        current = current->next;
        return current->addr;
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        vector<string> urls = newestFirst();
        if (urls.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }
        for (const string& url : urls) {
            cout << url << endl;
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        releaseAll();
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
        vector<string> history = allEntries();
        int currentPos = currentIndex();
        if (head == nullptr) {
            return;
        }

        // Luu lai url hien tai de tim lai sau khi xoa
        string curUrl = (currentPos >= 0) ? history[currentPos] : "";

        // Xoa cac url co domain trung voi site
        vector<string> newHistory;
        for (const string& url : history) {
            if (getDomain(url) != site) {
                newHistory.push_back(url);
            }
        }

        history = newHistory;

        // Tim lai vi tri current
        currentPos = -1;
        if (!curUrl.empty()) {
            for (int i = 0; i < (int)history.size(); i++) {
                if (history[i] == curUrl) {
                    currentPos = i;
                    break;
                }
            }
        }
        // Neu khong tim thay (bi xoa), ve trang cuoi cung neu con
        if (currentPos < 0 && !history.empty()) {
            currentPos = (int)history.size() - 1;
        }

        rebuild(history, currentPos);
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        map<string, int> counts = collectCounts();
        if (counts.empty()) {
            cout << "Chua co du lieu thong ke." << endl;
            return;
        }
        for (const auto& entry : counts) {
            cout << entry.first << ": " << entry.second << " lan" << endl;
        }
    }

    // In ra 3 website được vào nhiều nhất
    void topSites() {
        map<string, int> counts = collectCounts();
        if (counts.empty()) {
            cout << "Chua co du lieu thong ke." << endl;
            return;
        }
        vector<pair<string, int>> items(counts.begin(), counts.end());
        sort(items.begin(), items.end(), [](const auto& a, const auto& b) {
            if (a.second != b.second) {
                return a.second > b.second;
            }
            return a.first < b.first;
        });
        for (size_t i = 0; i < items.size() && i < 3; ++i) {
            cout << items[i].first << " (" << items[i].second << " lan)" << endl;
        }
    }

    // Tìm các trang trong lịch sử có chứa từ khóa
    void searchPages(const string& keyword) {
        int found = 0;
        for (const string& url : newestFirst()) {
            if (url.find(keyword) == string::npos) {
                continue;
            }
            cout << url << endl;
            ++found;
        }
        if (found == 0) {
            cout << "Khong tim thay." << endl;
        }
    }

private:
    struct Entry {
        string addr;
        Entry* next;

        explicit Entry(const string& value) : addr(value), next(nullptr) {}
    };

    Entry* head = nullptr;
    Entry* current = nullptr;
    Entry* tail = nullptr;

    // Lay domain tu url (bo protocol va path)
    // Vi du: "https://example.com/page" -> "example.com"
    //        "example.com" -> "example.com"
    string getDomain(const string& url) {
        string s = url;
        // Bo protocol neu co
        size_t pos = s.find("://");
        if (pos != string::npos) {
            s = s.substr(pos + 3);
        }
        // Lay phan truoc dau /
        pos = s.find('/');
        if (pos != string::npos) {
            s = s.substr(0, pos);
        }
        // Bo www. neu co
        if (s.size() >= 4 && s.substr(0, 4) == "www.") {
            s = s.substr(4);
        }
        return s;
    }

    map<string, int> collectCounts() {
        map<string, int> counts;
        for (Entry* node = head; node != nullptr; node = node->next) {
            counts[getDomain(node->addr)]++;
        }
        return counts;
    }

    vector<string> newestFirst() const {
        vector<string> urls = allEntries();
        reverse(urls.begin(), urls.end());
        return urls;
    }

    vector<string> allEntries() const {
        vector<string> urls;
        for (Entry* node = head; node != nullptr; node = node->next) {
            urls.push_back(node->addr);
        }
        return urls;
    }

    int currentIndex() const {
        int index = 0;
        for (Entry* node = head; node != nullptr; node = node->next, ++index) {
            if (node == current) {
                return index;
            }
        }
        return -1;
    }

    void rebuild(const vector<string>& history, int currentPos) {
        releaseAll();
        Entry* last = nullptr;
        for (int i = 0; i < (int)history.size(); ++i) {
            Entry* node = new Entry(history[i]);
            if (last == nullptr) {
                head = node;
            } else {
                last->next = node;
            }
            last = node;
            if (i == currentPos) {
                current = node;
            }
        }
        tail = last;
    }

    void releaseAll() {
        Entry* node = head;
        while (node != nullptr) {
            Entry* nextNode = node->next;
            delete node;
            node = nextNode;
        }
        head = nullptr;
        current = nullptr;
        tail = nullptr;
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
