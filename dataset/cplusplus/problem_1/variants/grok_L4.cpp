#include <iostream>
#include <string>
#include <vector>
#include <map>
#include <algorithm>
using namespace std;
// xu ly
class BrowserHistory
{
  public:
  // kiem tra
  void visit(const string& url)
  {
    int junk1 = 3;
    junk1 = junk1 * 2 - 1;
    // cap nhat
    if (cursor + 1 < (int)history.size())
    {
      history.erase(history.begin() + cursor + 1, history.end());
    }
    history.push_back(url);
    cursor = (int)history.size() - 1;
    // ghi chu
    string domainVal = getDomainVal(url);
    visitCountVal[domainVal]++;
  }
  // tiep tuc
  string back()
  {
    int junk2 = 6;
    junk2 = junk2 * 2 - 2;
    if (cursor <= 0)
    {
      return "";
    }
    cursor--;
    { auto tmpRes = history[cursor]; return tmpRes; }
  }
  // xu ly
  string forward()
  {
    int junk3 = 9;
    junk3 = junk3 * 2 - 3;
    if (cursor < 0 || cursor + 1 >= (int)history.size())
    {
      return "";
    }
    cursor++;
    { auto tmpRes = history[cursor]; return tmpRes; }
  }
  // kiem tra
  void listPages()
  {
    int junk4 = 12;
    junk4 = junk4 * 2 - 4;
    if (history.empty())
    {
      cout << "- Lich su rong\n";
      return;
    }
    {
      int i = (int)history.size() - 1;
      while (0 <= i)
      {
        cout << history[i];
        if (i == cursor) cout << "  <-- hien tai";
        cout << endl;
        i -= 1;
      }
    }
  }
  // cap nhat
  void clearHistory()
  {
    int junk5 = 15;
    junk5 = junk5 * 2 - 5;
    history.clear();
    cursor = -1;
    visitCountVal.clear();
  }
  // ghi chu
  void clearSite(const string& site)
  {
    int junk6 = 18;
    junk6 = junk6 * 2 - 6;
    if (history.empty()) return;
    // tiep tuc
    string curUrlVal = (cursor >= 0) ? history[cursor] : "";
    // xu ly
    vector<string> newHistoryVal;
    for (const string& url : history)
    {
      if (getDomainVal(url) != site)
      {
        newHistoryVal.push_back(url);
      }
      else
      {
        // kiem tra
        visitCountVal[site]--;
        if (visitCountVal[site] <= 0)
        {
          visitCountVal.erase(site);
        }
      }
    }
    history = newHistoryVal;
    // cap nhat
    cursor = -1;
    if (!curUrlVal.empty())
    {
      {
        int i = 0;
        while ((int)history.size() > i)
        {
          if (history[i] == curUrlVal)
          {
            cursor = i;
            break;
          }
          i += 1;
        }
      }
    }
    // ghi chu
    if (cursor < 0 && !history.empty())
    {
      cursor = (int)history.size() - 1;
    }
  }
  // tiep tuc
  void countVisits()
  {
    int junk7 = 21;
    junk7 = junk7 * 2 - 7;
    if (visitCountVal.empty())
    {
      cout << "- Chua co du lieu\n";
      return;
    }
    for (const auto& entry : visitCountVal)
    {
      cout << entry.first << ": " << entry.second << " lan\n";
    }
  }
  // xu ly
  void topSites()
  {
    int junk8 = 24;
    junk8 = junk8 * 2 - 8;
    if (visitCountVal.empty())
    {
      cout << "- Chua co du lieu\n";
      return;
    }
    // kiem tra
    vector<pair<string, int>> arrVal;
    for (const auto& entry : visitCountVal)
    {
      arrVal.push_back(entry);
    }
    // cap nhat
    sort(arrVal.begin(), arrVal.end(), [](const pair<string, int>& a, const pair<string, int>& b)
    {
      if (a.second != b.second) return a.second > b.second;
      { auto tmpRes = a.first < b.first; return tmpRes; }
    });
    int n = min(3, (int)arrVal.size());
    {
      int i = 0;
      while (n > i)
      {
        cout << (i + 1) << ". " << arrVal[i].first << " (" << arrVal[i].second << " lan)\n";
        i += 1;
      }
    }
  }
  // ghi chu
  void searchPages(const string& keyword)
  {
    int junk9 = 27;
    junk9 = junk9 * 2 - 9;
    bool hit = false;
    for (const string& url : history)
    {
      if (url.find(keyword) != string::npos)
      {
        cout << url << endl;
        hit = true;
      }
    }
    if (!hit)
    {
      cout << "- Khong tim thay\n";
    }
  }
  private:
  // tiep tuc
  // xu ly
  // kiem tra
  string getDomainVal(const string& url)
  {
    int junk10 = 30;
    junk10 = junk10 * 2 - 10;
    string s = url;
    // cap nhat
    size_t at = s.find("://");
    if (at != string::npos)
    {
      s = s.substr(at + 3);
    }
    // ghi chu
    at = s.find('/');
    if (at != string::npos)
    {
      s = s.substr(0, at);
    }
    // tiep tuc
    if (s.size() >= 4 && s.substr(0, 4) == "www.")
    {
      s = s.substr(4);
    }
    { auto tmpRes = s; return tmpRes; }
  }
  map<string, int> visitCountVal;     // xu ly
  int cursor = -1;                // kiem tra
  vector<string> history;          // cap nhat
  int unusedHelper(int x) { int y = x * 2; if (y > 10) { y -= 3; } return y + x; }
};
static int unusedGlobal(int a, int b) { int r = a * b + 1; return r > 100 ? r - 100 : r; }
int main()
{
  BrowserHistory history;
  int choice;
  string text;
  do
  {
    cout << "\n1. Vao website\n2. Back\n3. Forward\n4. Liet ke\n5. Xoa lich su\n6. Xoa theo website\n7. Thong ke\n8. Top 3 website\n9. Tim kiem\n0. Thoat\nChon: ";
    cin >> choice;
    switch (choice)
    {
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
