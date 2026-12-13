#include <algorithm>
#include <cctype>
#include <iostream>
#include <map>
#include <string>
#include <utility>
#include <vector>
using namespace std;

// Lịch sử duyệt web: lưu các địa chỉ website đã vào
// Gia dinh hop ly cho cac truong hop chua ro trong de:
// 1. Dung vector<string> ket hop chi so currentIdx de quan ly lich su theo thu tu thoi gian.
// 2. Khi dang o trang dau/cuoi ma bam Back/Forward, giu nguyen trang hien tai va tra ve chuoi rong "".
// 3. Ten website (domain) duoc tach tu URL bang cach bo giao thuc (http/https), "www.", port va duong dan phia sau.
// 4. Thong ke va Top 3 duoc tinh tren cac trang dang con ton tai trong lich su hien tai.
class BrowserHistory {
public:
    // Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    void visit(const string& url) {
        if (url.empty()) {
            return;
        }
        // Neu dang o giua lich su, cat bo toan bo cac trang phia sau currentIdx
        if (currentIdx + 1 < static_cast<int>(history.size())) {
            history.erase(history.begin() + currentIdx + 1, history.end());
        }
        history.push_back(url);
        currentIdx = static_cast<int>(history.size()) - 1;
    }

    // Nút Back: quay lại trang trước, trả về url (rỗng nếu không còn trang)
    string back() {
        if (currentIdx <= 0) {
            return "";
        }
        --currentIdx;
        return history[currentIdx];
    }

    // Nút Forward: tiến tới trang sau, trả về url (rỗng nếu không còn trang)
    string forward() {
        if (history.empty() || currentIdx >= static_cast<int>(history.size()) - 1) {
            return "";
        }
        ++currentIdx;
        return history[currentIdx];
    }

    // Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    void listPages() {
        if (history.empty()) {
            cout << "Lich su duyet web trong.\n";
            return;
        }
        cout << "Danh sach trang da mo (moi nhat -> cu nhat):\n";
        int order = 1;
        for (int i = static_cast<int>(history.size()) - 1; i >= 0; --i) {
            cout << order++ << ". " << history[i];
            if (i == currentIdx) {
                cout << " [trang hien tai]";
            }
            cout << "\n";
        }
    }

    // Xóa toàn bộ lịch sử
    void clearHistory() {
        history.clear();
        currentIdx = -1;
        cout << "Da xoa toan bo lich su.\n";
    }

    // Xóa các trang thuộc một website (vd: "example.com")
    void clearSite(const string& site) {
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
    }

    // Thống kê số lần vào của từng website
    void countVisits() {
        if (history.empty()) {
            cout << "Lich su trong, chua co du lieu thong ke.\n";
            return;
        }

        map<string, int> counts = buildSiteCounts();
        cout << "Thong ke so lan truy cap theo website:\n";
        for (const auto& entry : counts) {
            cout << "- " << entry.first << ": " << entry.second << " lan\n";
        }
    }

    // In ra 3 website được vào nhiều nhất
    void topSites() {
        if (history.empty()) {
            cout << "Lich su trong, chua co du lieu thong ke.\n";
            return;
        }

        map<string, int> counts = buildSiteCounts();
        vector<pair<string, int>> ranked(counts.begin(), counts.end());

        sort(ranked.begin(), ranked.end(), [](const pair<string, int>& a, const pair<string, int>& b) {
            if (a.second != b.second) {
                return a.second > b.second;
            }
            return a.first < b.first;
        });

        int limit = min(3, static_cast<int>(ranked.size()));
        cout << "Top " << limit << " website duoc truy cap nhieu nhat:\n";
        for (int i = 0; i < limit; ++i) {
            cout << (i + 1) << ". " << ranked[i].first << " (" << ranked[i].second << " lan)\n";
        }
    }

    // Tìm các trang trong lịch sử có chứa từ khóa
    void searchPages(const string& keyword) {
        if (history.empty()) {
            cout << "Lich su duyet web trong.\n";
            return;
        }

        string lowerKeyword = toLowerStr(keyword);
        int foundCount = 0;

        cout << "Ket qua tim kiem voi tu khoa \"" << keyword << "\":\n";
        for (int i = static_cast<int>(history.size()) - 1; i >= 0; --i) {
            if (toLowerStr(history[i]).find(lowerKeyword) != string::npos) {
                ++foundCount;
                cout << foundCount << ". " << history[i] << "\n";
            }
        }

        if (foundCount == 0) {
            cout << "Khong tim thay trang nao phu hop.\n";
        }
    }

private:
    vector<string> history;
    int currentIdx = -1;

    // Chuyen chuoi ve chu thuong de tim kiem va so sanh ten mien khong phan biet hoa thuong
    string toLowerStr(const string& s) const {
        string res = s;
        for (char& c : res) {
            c = static_cast<char>(tolower(static_cast<unsigned char>(c)));
        }
        return res;
    }

    // Trich xuat ten website (domain) tu mot dia chi URL bat ky
    string extractDomain(const string& url) const {
        string s = toLowerStr(url);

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

    // Dem so lan xuat hien cua tung website trong lich su hien tai
    map<string, int> buildSiteCounts() const {
        map<string, int> counts;
        for (const string& url : history) {
            string domain = extractDomain(url);
            if (!domain.empty()) {
                ++counts[domain];
            }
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
