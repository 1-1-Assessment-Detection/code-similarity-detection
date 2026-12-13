#include <iostream>
#include <string>
#include <vector>
#include <map>
#include <algorithm>
using namespace std;

// Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory {
public:
    // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    void visit(const string& url) {
        // Nếu đang không ở cuối lịch sử thì bỏ các trang phía sau
        if (current >= 0 && current + 1 < (int)pages.size()) {
            pages.erase(pages.begin() + current + 1, pages.end());
        } else if (current == -1) {
            // Không có trang hiện tại: bắt đầu lại lịch sử
            pages.clear();
        }

        pages.push_back(url);
        current = (int)pages.size() - 1;
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (current > 0) {
            --current;
            return pages[current];
        }
        return "";
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (current + 1 < (int)pages.size()) {
            ++current;
            return pages[current];
        }
        return "";
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        if (pages.empty()) {
            cout << "Lich su rong\n";
            return;
        }

        for (int i = (int)pages.size() - 1; i >= 0; --i) {
            cout << pages[i] << '\n';
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        pages.clear();
        current = -1;
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
        string target = getSite(site);
        vector<string> newPages;
        vector<int> oldToNew(pages.size(), -1);
        int newCurrent = -1;

        for (int i = 0; i < (int)pages.size(); ++i) {
            if (getSite(pages[i]) != target) {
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
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        map<string, int> counts = buildCounts();

        if (counts.empty()) {
            cout << "Chua co du lieu\n";
            return;
        }

        cout << "Thong ke so lan vao:\n";
        for (const auto& p : counts) {
            cout << p.first << ": " << p.second << '\n';
        }
    }

    // In ra 3 website được vào nhiều nhất
    void topSites() {
        map<string, int> counts = buildCounts();

        if (counts.empty()) {
            cout << "Chua co du lieu\n";
            return;
        }

        vector<pair<string, int>> v(counts.begin(), counts.end());
        sort(v.begin(), v.end(), [](const pair<string, int>& a, const pair<string, int>& b) {
            if (a.second != b.second) return a.second > b.second;
            return a.first < b.first;
        });

        cout << "Top 3 website:\n";
        int n = min(3, (int)v.size());
        for (int i = 0; i < n; ++i) {
            cout << i + 1 << ". " << v[i].first << ": " << v[i].second << '\n';
        }
    }

    // Tìm các trang trong lịch sử có chứa từ khóa
    void searchPages(const string& keyword) {
        bool found = false;
        for (int i = (int)pages.size() - 1; i >= 0; --i) {
            if (pages[i].find(keyword) != string::npos) {
                cout << pages[i] << '\n';
                found = true;
            }
        }

        if (!found) {
            cout << "Khong tim thay\n";
        }
    }

private:
    vector<string> pages;
    int current = -1;

    // Lấy tên website từ URL
    string getSite(const string& url) const {
        string s = url;

        size_t pos = s.find("://");
        if (pos != string::npos) {
            s = s.substr(pos + 3);
        }

        pos = s.find_first_of("/?#");
        if (pos != string::npos) {
            s = s.substr(0, pos);
        }

        if (s.rfind("www.", 0) == 0) {
            s = s.substr(4);
        }

        pos = s.find(':');
        if (pos != string::npos) {
            s = s.substr(0, pos);
        }

        return s;
    }

    // Đếm số lần vào của từng website trong lịch sử hiện tại
    map<string, int> buildCounts() const {
        map<string, int> counts;
        for (const string& url : pages) {
            ++counts[getSite(url)];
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
