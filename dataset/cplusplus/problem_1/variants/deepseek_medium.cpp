#include <iostream>
#include <string>
#include <vector>
#include <algorithm>
#include <map>
#include <utility>
using namespace std;

// Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory {
public:
    // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    void visit(const string& url) {
        if (url.empty()) {
            return;
        }
        future.clear();
        past.push_back(url);
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (past.size() < 2) {
            return "";
        }
        future.push_back(past.back());
        past.pop_back();
        return past.back();
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (past.empty() || future.empty()) {
            return "";
        }
        past.push_back(future.back());
        future.pop_back();
        return past.back();
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        if (past.empty() && future.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }
        for (const string& url : future) {
            cout << url << endl;
        }
        for (auto it = past.rbegin(); it != past.rend(); ++it) {
            cout << *it << endl;
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        past.clear();
        future.clear();
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
        vector<string> pages = allPages();
        int current = (int)past.size() - 1;

        string target = siteOf(site);
        vector<string> newPages;
        vector<int> oldToNew(pages.size(), -1);
        int newCurrent = -1;

        for (int i = 0; i < (int)pages.size(); ++i) {
            if (siteOf(pages[i]) != target) {
                oldToNew[i] = (int)newPages.size();
                if (i == current) {
                    newCurrent = oldToNew[i];
                }
                newPages.push_back(pages[i]);
            }
        }

        // Nếu trang hiện tại bị xóa, chọn trang gần nhất còn lại (ưu tiên phía trước)
        if (current != -1 && newCurrent == -1) {
            for (int i = current - 1; i >= 0; --i) {
                if (oldToNew[i] != -1) {
                    newCurrent = oldToNew[i];
                    break;
                }
            }
            if (newCurrent == -1) {
                for (int i = current + 1; i < (int)pages.size(); ++i) {
                    if (oldToNew[i] != -1) {
                        newCurrent = oldToNew[i];
                        break;
                    }
                }
            }
        }

        pages = newPages;
        current = newCurrent;
        replaceAll(pages, current);
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        map<string, size_t> counts = siteCounts();
        if (counts.empty()) {
            cout << "Chua co du lieu thong ke." << endl;
            return;
        }
        for (const auto& [site, times] : counts) {
            cout << site << ": " << times << endl;
        }
    }

    // In ra 3 website được vào nhiều nhất
    void topSites() {
        map<string, size_t> counts = siteCounts();
        if (counts.empty()) {
            cout << "Chua co du lieu thong ke." << endl;
            return;
        }
        vector<pair<size_t, string>> ranked;
        for (const auto& entry : counts) {
            ranked.push_back({entry.second, entry.first});
        }
        sort(ranked.begin(), ranked.end(), [](const auto& a, const auto& b) {
            if (a.first != b.first) {
                return a.first > b.first;
            }
            return a.second < b.second;
        });
        size_t show = min<size_t>(ranked.size(), 3);
        for (size_t i = 0; i < show; ++i) {
            cout << ranked[i].second << ": " << ranked[i].first << endl;
        }
    }

    // Tìm các trang trong lịch sử có chứa từ khóa
    void searchPages(const string& keyword) {
        int matched = 0;
        auto test = [&](const string& url) {
            if (url.find(keyword) == string::npos) {
                return;
            }
            cout << url << endl;
            ++matched;
        };
        for (const string& url : future) {
            test(url);
        }
        for (auto it = past.rbegin(); it != past.rend(); ++it) {
            test(*it);
        }
        if (matched == 0) {
            cout << "Khong tim thay." << endl;
        }
    }

private:
    // past: các trang đã đi qua, trang hiện tại nằm ở back().
    // future: các trang phía trước, trang kế tiếp nằm ở back().
    vector<string> past;
    vector<string> future;

    static string siteOf(const string& url) {
        size_t begin = url.find("://");
        begin = (begin == string::npos) ? 0 : begin + 3;

        size_t end = url.find_first_of("/?#", begin);
        string host = url.substr(begin, end == string::npos ? string::npos : end - begin);

        if (host.rfind("www.", 0) == 0) {
            host.erase(0, 4);
        }
        size_t colon = host.find(':');
        if (colon != string::npos) {
            host.resize(colon);
        }
        return host;
    }

    map<string, size_t> siteCounts() const {
        map<string, size_t> counts;
        auto add = [&](const string& url) {
            ++counts[siteOf(url)];
        };
        for (const string& url : past) {
            add(url);
        }
        for (const string& url : future) {
            add(url);
        }
        return counts;
    }

    vector<string> allPages() const {
        vector<string> pages(past.begin(), past.end());
        for (auto it = future.rbegin(); it != future.rend(); ++it) {
            pages.push_back(*it);
        }
        return pages;
    }

    void replaceAll(const vector<string>& pages, int current) {
        past.clear();
        future.clear();
        if (current < 0) {
            return;
        }
        for (int i = 0; i <= current; ++i) {
            past.push_back(pages[i]);
        }
        for (int i = (int)pages.size() - 1; i > current; --i) {
            future.push_back(pages[i]);
        }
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
