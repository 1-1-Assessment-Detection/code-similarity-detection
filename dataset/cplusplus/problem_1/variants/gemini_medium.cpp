#include <iostream>
#include <string>
#include <vector>
#include <algorithm>
#include <map>
#include <stack>
#include <cctype>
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
        forwardStack = stack<string>();
        if (!activePage.empty()) {
            backStack.push(activePage);
        }
        activePage = url;
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (activePage.empty() || backStack.empty()) {
            return "";
        }
        forwardStack.push(activePage);
        activePage = backStack.top();
        backStack.pop();
        return activePage;
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (activePage.empty() || forwardStack.empty()) {
            return "";
        }
        backStack.push(activePage);
        activePage = forwardStack.top();
        forwardStack.pop();
        return activePage;
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        vector<string> pages = newestFirst();
        if (pages.empty()) {
            cout << "Lich su rong." << endl;
            return;
        }
        for (const string& url : pages) {
            cout << url << endl;
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        backStack = stack<string>();
        forwardStack = stack<string>();
        activePage.clear();
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
        vector<string> history = allPages();
        int currentIdx = activeIndex();

        string targetDomain = extractDomain(site);
        if (targetDomain.empty() || history.empty()) {
            cout << "Khong tim thay trang nao thuoc website: " << site << "\n";
            return;
        }

        vector<string> remaining;
        int updatedIdx = -1;
        int deletedCount = 0;

        for (int i = 0; i < static_cast<int>(history.size()); ++i) {
            if (extractDomain(history[i]) == targetDomain) {
                ++deletedCount;
            } else {
                remaining.push_back(history[i]);
                // Giu vi tri trang hien tai tro toi trang hop le gan nhat phia truoc hoac chinh no
                if (i <= currentIdx) {
                    updatedIdx = static_cast<int>(remaining.size()) - 1;
                }
            }
        }

        // Truong hop cac trang tu currentIdx tro ve truoc deu bi xoa nhung van con trang phia sau
        if (updatedIdx == -1 && !remaining.empty()) {
            updatedIdx = 0;
        }

        history = move(remaining);
        currentIdx = updatedIdx;

        if (deletedCount > 0) {
            cout << "Da xoa " << deletedCount << " trang thuoc " << targetDomain << ".\n";
        } else {
            cout << "Khong tim thay trang nao thuoc website: " << site << "\n";
        }

        replaceAll(history, currentIdx);
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        map<string, int> counts = siteCounts();
        if (counts.empty()) {
            cout << "Lich su trong." << endl;
            return;
        }
        for (const auto& entry : counts) {
            cout << entry.first << ": " << entry.second << " lan" << endl;
        }
    }

    // In ra 3 website được vào nhiều nhất
    void topSites() {
        map<string, int> counts = siteCounts();
        if (counts.empty()) {
            cout << "Lich su trong." << endl;
            return;
        }
        vector<pair<int, string>> ranked;
        for (const auto& entry : counts) {
            ranked.push_back({entry.second, entry.first});
        }
        size_t show = ranked.size() < 3 ? ranked.size() : 3;
        partial_sort(ranked.begin(), ranked.begin() + show, ranked.end(),
                     [](const auto& a, const auto& b) {
                         if (a.first != b.first) {
                             return a.first > b.first;
                         }
                         return a.second < b.second;
                     });
        for (size_t i = 0; i < show; ++i) {
            cout << i + 1 << ". " << ranked[i].second << " (" << ranked[i].first << " lan)" << endl;
        }
    }

    // Tìm các trang trong lịch sử có chứa từ khóa
    void searchPages(const string& keyword) {
        string key = lowered(keyword);
        int found = 0;
        for (const string& url : newestFirst()) {
            if (lowered(url).find(key) == string::npos) {
                continue;
            }
            cout << "- " << url << endl;
            ++found;
        }
        if (found == 0) {
            cout << "Khong tim thay trang nao phu hop." << endl;
        }
    }

private:
    stack<string> backStack;
    stack<string> forwardStack;
    string activePage;

    vector<string> newestFirst() const {
        vector<string> order;
        stack<string> forwardCopy = forwardStack;
        while (!forwardCopy.empty()) {
            order.push_back(forwardCopy.top());
            forwardCopy.pop();
        }
        if (!activePage.empty()) {
            order.push_back(activePage);
        }
        stack<string> backCopy = backStack;
        while (!backCopy.empty()) {
            order.push_back(backCopy.top());
            backCopy.pop();
        }
        return order;
    }

    vector<string> allPages() const {
        vector<string> pages = newestFirst();
        reverse(pages.begin(), pages.end());
        return pages;
    }

    int activeIndex() const {
        return activePage.empty() ? -1 : static_cast<int>(backStack.size());
    }

    void replaceAll(const vector<string>& pages, int currentIdx) {
        backStack = stack<string>();
        forwardStack = stack<string>();
        activePage.clear();
        if (currentIdx < 0) {
            return;
        }
        for (int i = 0; i < currentIdx; ++i) {
            backStack.push(pages[i]);
        }
        activePage = pages[currentIdx];
        for (int i = static_cast<int>(pages.size()) - 1; i > currentIdx; --i) {
            forwardStack.push(pages[i]);
        }
    }

    map<string, int> siteCounts() const {
        map<string, int> counts;
        for (const string& url : newestFirst()) {
            string domain = extractDomain(url);
            if (!domain.empty()) {
                counts[domain]++;
            }
        }
        return counts;
    }

    static string lowered(string text) {
        transform(text.begin(), text.end(), text.begin(),
                  [](unsigned char ch) { return static_cast<char>(tolower(ch)); });
        return text;
    }

    // Trich xuat ten website (domain) tu mot dia chi URL bat ky
    string extractDomain(const string& url) const {
        string s = lowered(url);

        size_t schemePos = s.find("://");
        if (schemePos != string::npos) {
            s = s.substr(schemePos + 3);
        }

        if (s.rfind("www.", 0) == 0) {
            s = s.substr(4);
        }

        size_t endPos = s.find_first_of("/?#:");
        if (endPos != string::npos) {
            s = s.substr(0, endPos);
        }

        return s;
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
