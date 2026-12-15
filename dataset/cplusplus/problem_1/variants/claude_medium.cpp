#include <iostream>
#include <string>
#include <vector>
#include <deque>
#include <map>
#include <algorithm>
#include <cctype>
#include <utility>
using namespace std;

// Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory {
public:
    // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    void visit(const string& url) {
        history.resize(cursor + 1);
        history.push_back(url);
        cursor = (int)history.size() - 1;
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (cursor <= 0) {
            return "";
        }
        --cursor;
        return history[cursor];
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (cursor < 0 || cursor + 1 >= (int)history.size()) {
            return "";
        }
        ++cursor;
        return history[cursor];
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        if (history.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }
        for (int i = (int)history.size() - 1; i >= 0; --i) {
            cout << (history.size() - i) << ". " << history[i];
            if (i == cursor) {
                cout << "  [dang xem]";
            }
            cout << endl;
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        history.clear();
        cursor = -1;
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
        const string target = getSite(site);
        for (int i = (int)history.size() - 1; i >= 0; --i) {
            if (getSite(history[i]) != target) {
                continue;
            }
            history.erase(history.begin() + i);
            if (i < cursor) {
                --cursor;
            } else if (i == cursor) {
                cursor = (i < (int)history.size()) ? i : (int)history.size() - 1;
            }
        }
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        map<string, int> counts = buildCounts();
        if (counts.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }
        for (const auto& entry : counts) {
            cout << entry.first << ": " << entry.second << " lan" << endl;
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
        string needle = toLower(keyword);
        int matches = 0;
        for (int i = (int)history.size() - 1; i >= 0; --i) {
            if (toLower(history[i]).find(needle) == string::npos) {
                continue;
            }
            cout << history[i] << endl;
            ++matches;
        }
        if (matches == 0) {
            cout << "Khong tim thay." << endl;
        }
    }

private:
    deque<string> history;
    int cursor = -1;

    map<string, int> buildCounts() const {
        map<string, int> counts;
        for_each(history.begin(), history.end(), [&](const string& url) {
            counts[getSite(url)]++;
        });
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
