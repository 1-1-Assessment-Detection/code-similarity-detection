#include <iostream>
#include <string>
#include <vector>
#include <list>
#include <map>
#include <algorithm>
#include <iterator>
#include <utility>
using namespace std;

// Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory {
public:
    // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    void visit(const string& url) {
        if (current != history.end()) {
            history.erase(next(current), history.end());
        } else {
            history.clear();
        }
        history.push_back(url);
        current = prev(history.end());
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (history.empty() || current == history.end() || current == history.begin()) {
            return "";
        }
        --current;
        return *current;
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (history.empty() || current == history.end()) {
            return "";
        }
        auto nextIt = next(current);
        if (nextIt == history.end()) {
            return "";
        }
        current = nextIt;
        return *current;
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        if (history.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }
        int order = 1;
        for (auto it = history.rbegin(); it != history.rend(); ++it, ++order) {
            cout << order << ". " << *it << endl;
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        history.clear();
        current = history.end();
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
        const string host = getHost(site);
        bool currentWasRemoved = false;
        for (auto it = history.begin(); it != history.end();) {
            if (getHost(*it) != host) {
                ++it;
                continue;
            }
            if (it == current) {
                currentWasRemoved = true;
                current = history.end();
            }
            it = history.erase(it);
        }
        if (history.empty()) {
            current = history.end();
        } else if (currentWasRemoved || current == history.end()) {
            current = prev(history.end());
        }
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        map<string, size_t> counts = countByHost();
        if (counts.empty()) {
            cout << "Chua co du lieu." << endl;
            return;
        }
        for (const auto& [host, times] : counts) {
            cout << host << ": " << times << endl;
        }
    }

    // In ra 3 website được vào nhiều nhất
    void topSites() {
        const auto counts = countByHost();
        vector<pair<string, size_t>> ranking(counts.begin(), counts.end());

        // Khi bằng số lượt, xếp theo thứ tự tên website.
        sort(ranking.begin(), ranking.end(), [](const auto& a, const auto& b) {
            if (a.second != b.second) {
                return a.second > b.second;
            }
            return a.first < b.first;
        });

        for (size_t i = 0; i < ranking.size() && i < 3; ++i) {
            cout << ranking[i].first << ": " << ranking[i].second << '\n';
        }
    }

    // Tìm các trang trong lịch sử có chứa từ khóa
    void searchPages(const string& keyword) {
        vector<string> matches;
        for (const string& url : history) {
            if (url.find(keyword) != string::npos) {
                matches.push_back(url);
            }
        }
        if (matches.empty()) {
            cout << "Khong tim thay." << endl;
            return;
        }
        for (auto it = matches.rbegin(); it != matches.rend(); ++it) {
            cout << *it << endl;
        }
    }

private:
    list<string> history;
    list<string>::iterator current = history.end();

    // Website được xác định bằng tên máy chủ. Mỗi tên miền con được tính riêng.
    static string getHost(const string& url) {
        size_t start = 0;
        const size_t firstSeparator = url.find_first_of(":/?#");

        if (firstSeparator != string::npos &&
            url.compare(firstSeparator, 3, "://") == 0) {
            start = firstSeparator + 3;
        } else if (url.compare(0, 2, "//") == 0) {
            start = 2;
        }

        const size_t end = url.find_first_of("/?#", start);
        string host = url.substr(start, end - start);

        const size_t userInfoEnd = host.rfind('@');
        if (userInfoEnd != string::npos) {
            host.erase(0, userInfoEnd + 1);
        }

        // Địa chỉ IPv6 nằm trong ngoặc vuông và có thể chứa dấu hai chấm.
        size_t port = string::npos;
        if (!host.empty() && host.front() == '[') {
            const size_t bracket = host.find(']');
            if (bracket != string::npos && host.compare(bracket + 1, 1, ":") == 0) {
                port = bracket + 1;
            }
        } else {
            port = host.find(':');
        }
        if (port != string::npos) {
            host.resize(port);
        }

        for (char& ch : host) {
            if (ch >= 'A' && ch <= 'Z') {
                ch = static_cast<char>(ch - 'A' + 'a');
            }
        }
        return host;
    }

    map<string, size_t> countByHost() const {
        map<string, size_t> counts;
        for_each(history.begin(), history.end(), [&](const string& url) {
            ++counts[getHost(url)];
        });
        return counts;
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
