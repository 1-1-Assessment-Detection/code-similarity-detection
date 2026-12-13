#include <iostream>
#include <string>
#include <vector>
#include <map>
#include <algorithm>
using namespace std;

// Lich su duyet web: luu cac dia chi website da vao
class BrowserHistory {
public:
    // Vao mot website moi (neu dang o giua lich su thi bo cac trang phia truoc)
    void visit(const string& url) {
        // Neu dang o giua, xoa het phan forward
        if (current + 1 < (int)history.size()) {
            history.erase(history.begin() + current + 1, history.end());
        }
        history.push_back(url);
        current = (int)history.size() - 1;

        // Cap nhat so lan vao theo domain
        string domain = getDomain(url);
        visitCount[domain]++;
    }

    // Nut Back: quay lai trang truoc, tra ve url (rong neu khong con trang)
    string back() {
        if (current <= 0) {
            return "";
        }
        current--;
        return history[current];
    }

    // Nut Forward: tien toi trang sau, tra ve url (rong neu khong con trang)
    string forward() {
        if (current < 0 || current + 1 >= (int)history.size()) {
            return "";
        }
        current++;
        return history[current];
    }

    // Liet ke cac trang da mo, tu moi nhat den cu nhat
    void listPages() {
        if (history.empty()) {
            cout << "Lich su rong\n";
            return;
        }
        for (int i = (int)history.size() - 1; i >= 0; i--) {
            cout << history[i];
            if (i == current) cout << "  <-- hien tai";
            cout << endl;
        }
    }

    // Xoa toan bo lich su
    void clearHistory() {
        history.clear();
        current = -1;
        visitCount.clear();
    }

    // Xoa cac trang thuoc mot website (vd: "example.com")
    void clearSite(const string& site) {
        if (history.empty()) return;

        // Luu lai url hien tai de tim lai sau khi xoa
        string curUrl = (current >= 0) ? history[current] : "";

        // Xoa cac url co domain trung voi site
        vector<string> newHistory;
        for (const string& url : history) {
            if (getDomain(url) != site) {
                newHistory.push_back(url);
            } else {
                // Giam so lan vao
                visitCount[site]--;
                if (visitCount[site] <= 0) {
                    visitCount.erase(site);
                }
            }
        }

        history = newHistory;

        // Tim lai vi tri current
        current = -1;
        if (!curUrl.empty()) {
            for (int i = 0; i < (int)history.size(); i++) {
                if (history[i] == curUrl) {
                    current = i;
                    break;
                }
            }
        }
        // Neu khong tim thay (bi xoa), ve trang cuoi cung neu con
        if (current < 0 && !history.empty()) {
            current = (int)history.size() - 1;
        }
    }

    // Thong ke so lan vao cua tung website
    void countVisits() {
        if (visitCount.empty()) {
            cout << "Chua co du lieu\n";
            return;
        }
        for (const auto& p : visitCount) {
            cout << p.first << ": " << p.second << " lan\n";
        }
    }

    // In ra 3 website duoc vao nhieu nhat
    void topSites() {
        if (visitCount.empty()) {
            cout << "Chua co du lieu\n";
            return;
        }
        // Chuyen sang vector de sap xep
        vector<pair<string, int>> arr;
        for (const auto& p : visitCount) {
            arr.push_back(p);
        }
        // Sap xep giam dan theo so lan, neu bang thi theo ten
        sort(arr.begin(), arr.end(), [](const pair<string, int>& a, const pair<string, int>& b) {
            if (a.second != b.second) return a.second > b.second;
            return a.first < b.first;
        });

        int n = min(3, (int)arr.size());
        for (int i = 0; i < n; i++) {
            cout << (i + 1) << ". " << arr[i].first << " (" << arr[i].second << " lan)\n";
        }
    }

    // Tim cac trang trong lich su co chua tu khoa
    void searchPages(const string& keyword) {
        bool found = false;
        for (const string& url : history) {
            if (url.find(keyword) != string::npos) {
                cout << url << endl;
                found = true;
            }
        }
        if (!found) {
            cout << "Khong tim thay\n";
        }
    }

private:
    vector<string> history;          // danh sach cac url theo thu tu truy cap
    int current = -1;                // chi so trang dang dung
    map<string, int> visitCount;     // dem so lan vao theo domain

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
