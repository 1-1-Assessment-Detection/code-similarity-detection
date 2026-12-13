#include <iostream>
#include <string>
#include <vector>
#include <algorithm>
#include <map>
#include <utility>

using namespace std;

// Lịch sử duyệt web lưu từng lần mở trang, kể cả các URL trùng nhau.
class BrowserHistory {
public:
    void visit(const string& url) {
        pages.resize(current);
        pages.push_back(url);
        current = pages.size();
    }

    // Nếu không thể lùi hoặc tiến, trả về chuỗi rỗng và giữ nguyên vị trí.
    string back() {
        if (current <= 1) {
            return "";
        }
        --current;
        return pages[current - 1];
    }

    string forward() {
        if (current == pages.size()) {
            return "";
        }
        ++current;
        return pages[current - 1];
    }

    void listPages() {
        for (auto it = pages.rbegin(); it != pages.rend(); ++it) {
            cout << *it << '\n';
        }
    }

    void clearHistory() {
        pages.clear();
        current = 0;
    }

    void clearSite(const string& site) {
        const string host = getHost(site);
        size_t kept = 0;
        size_t keptThroughCurrent = 0;

        for (size_t i = 0; i < pages.size(); ++i) {
            if (getHost(pages[i]) == host) {
                continue;
            }

            if (kept != i) {
                pages[kept] = move(pages[i]);
            }
            ++kept;

            if (i < current) {
                keptThroughCurrent = kept;
            }
        }

        pages.resize(kept);
        // Nếu trang hiện tại bị xóa, ưu tiên trang trước gần nhất.
        // Nếu không còn trang nào phía trước, chọn trang sau gần nhất.
        current = keptThroughCurrent;
        if (current == 0 && !pages.empty()) {
            current = 1;
        }
    }

    void countVisits() {
        for (const auto& [site, count] : visitCounts()) {
            cout << site << ": " << count << '\n';
        }
    }

    void topSites() {
        const auto counts = visitCounts();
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

    void searchPages(const string& keyword) {
        // Tìm chuỗi con có phân biệt chữ hoa và chữ thường.
        for (auto it = pages.rbegin(); it != pages.rend(); ++it) {
            if (it->find(keyword) != string::npos) {
                cout << *it << '\n';
            }
        }
    }

private:
    vector<string> pages;
    // Vị trí trang hiện tại tính từ 1. Giá trị 0 biểu thị lịch sử rỗng.
    size_t current = 0;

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

    map<string, size_t> visitCounts() const {
        map<string, size_t> counts;
        for (const string& url : pages) {
            ++counts[getHost(url)];
        }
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
