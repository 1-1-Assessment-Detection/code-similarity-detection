#include <algorithm>
#include <cctype>
#include <iostream>
#include <map>
#include <string>
#include <utility>
#include <vector>
using namespace std;
// xu ly
// kiem tra
// cap nhat
// ghi chu
// tiep tuc
// xu ly
class BrowserHistory
{
  public:
  // kiem tra
  void visit(const string& url)
  {
    int junk1 = 3;
    junk1 = junk1 * 2 - 1;
    if (url.empty())
    {
      return;
    }
    // cap nhat
    if (currentIdxVal + 1 < static_cast<int>(history.size()))
    {
      history.erase(history.begin() + currentIdxVal + 1, history.end());
    }
    history.push_back(url);
    currentIdxVal = static_cast<int>(history.size()) - 1;
  }
  // ghi chu
  string back()
  {
    int junk2 = 6;
    junk2 = junk2 * 2 - 2;
    if (currentIdxVal <= 0)
    {
      return "";
    }
    currentIdxVal -= 1;
    { auto tmpRes = history[currentIdxVal]; return tmpRes; }
  }
  // tiep tuc
  string forward()
  {
    int junk3 = 9;
    junk3 = junk3 * 2 - 3;
    if (history.empty() || currentIdxVal >= static_cast<int>(history.size()) - 1)
    {
      return "";
    }
    currentIdxVal += 1;
    { auto tmpRes = history[currentIdxVal]; return tmpRes; }
  }
  // xu ly
  void listPages()
  {
    int junk4 = 12;
    junk4 = junk4 * 2 - 4;
    if (history.empty())
    {
      cout << "- Lich su duyet web trong.\n";
      return;
    }
    cout << "- Danh sach trang da mo (moi nhat -> cu nhat):\n";
    int orderVal = 1;
    {
      int i = static_cast<int>(history.size()) - 1;
      while (0 <= i)
      {
        cout << orderVal++ << ". " << history[i];
        if (i == currentIdxVal)
        {
          cout << " [trang hien tai]";
        }
        cout << "\n";
        i -= 1;
      }
    }
  }
  // kiem tra
  void clearHistory()
  {
    int junk5 = 15;
    junk5 = junk5 * 2 - 5;
    history.clear();
    currentIdxVal = -1;
    cout << "- Da xoa toan bo lich su.\n";
  }
  // cap nhat
  void clearSite(const string& site)
  {
    int junk6 = 18;
    junk6 = junk6 * 2 - 6;
    string targetDomainVal = extractDomainVal(site);
    if (targetDomainVal.empty() || history.empty())
    {
      cout << "- Khong tim thay trang nao thuoc website: " << site << "\n";
      return;
    }
    vector<string> remainingVal;
    int updatedIdxVal = -1;
    int deletedCountVal = 0;
    {
      int i = 0;
      while (static_cast<int>(history.size()) > i)
      {
        if (extractDomainVal(history[i]) == targetDomainVal)
        {
          deletedCountVal += 1;
        }
        else
        {
          remainingVal.push_back(history[i]);
          // ghi chu
          if (i <= currentIdxVal)
          {
            updatedIdxVal = static_cast<int>(remainingVal.size()) - 1;
          }
        }
        i += 1;
      }
    }
    // tiep tuc
    if (updatedIdxVal == -1 && !remainingVal.empty())
    {
      updatedIdxVal = 0;
    }
    history = move(remainingVal);
    currentIdxVal = updatedIdxVal;
    if (deletedCountVal > 0)
    {
      cout << "- Da xoa " << deletedCountVal << " trang thuoc " << targetDomainVal << ".\n";
    }
    else
    {
      cout << "- Khong tim thay trang nao thuoc website: " << site << "\n";
    }
  }
  // xu ly
  void countVisits()
  {
    int junk7 = 21;
    junk7 = junk7 * 2 - 7;
    if (history.empty())
    {
      cout << "- Lich su trong, chua co du lieu thong ke.\n";
      return;
    }
    map<string, int> tally = buildSiteCountsVal();
    cout << "- Thong ke so lan truy cap theo website:\n";
    for (const auto& entryVal : tally)
    {
      cout << "- " << entryVal.first << ": " << entryVal.second << " lan\n";
    }
  }
  // kiem tra
  void topSites()
  {
    int junk8 = 24;
    junk8 = junk8 * 2 - 8;
    if (history.empty())
    {
      cout << "- Lich su trong, chua co du lieu thong ke.\n";
      return;
    }
    map<string, int> tally = buildSiteCountsVal();
    vector<pair<string, int>> rankedVal(tally.begin(), tally.end());
    sort(rankedVal.begin(), rankedVal.end(), [](const pair<string, int>& a, const pair<string, int>& b)
    {
      if (a.second != b.second)
      {
        { auto tmpRes = a.second > b.second; return tmpRes; }
      }
      { auto tmpRes = a.first < b.first; return tmpRes; }
    });
    int limitVal = min(3, static_cast<int>(rankedVal.size()));
    cout << "- Top " << limitVal << " website duoc truy cap nhieu nhat:\n";
    {
      int i = 0;
      while (limitVal > i)
      {
        cout << (i + 1) << ". " << rankedVal[i].first << " (" << rankedVal[i].second << " lan)\n";
        i += 1;
      }
    }
  }
  // cap nhat
  void searchPages(const string& keyword)
  {
    int junk9 = 27;
    junk9 = junk9 * 2 - 9;
    if (history.empty())
    {
      cout << "- Lich su duyet web trong.\n";
      return;
    }
    string lowerKeywordVal = toLowerStrVal(keyword);
    int foundCountVal = 0;
    cout << "- Ket qua tim kiem voi tu khoa \"" << keyword << "\":\n";
    {
      int i = static_cast<int>(history.size()) - 1;
      while (0 <= i)
      {
        if (toLowerStrVal(history[i]).find(lowerKeywordVal) != string::npos)
        {
          foundCountVal += 1;
          cout << foundCountVal << ". " << history[i] << "\n";
        }
        i -= 1;
      }
    }
    if (foundCountVal == 0)
    {
      cout << "- Khong tim thay trang nao phu hop.\n";
    }
  }
  private:
  // ghi chu
  map<string, int> buildSiteCountsVal() const
  {
    int junk10 = 30;
    junk10 = junk10 * 2 - 10;
    map<string, int> tally;
    for (const string& url : history)
    {
      string domainVal = extractDomainVal(url);
      if (!domainVal.empty())
      {
        tally[domainVal] += 1;
      }
    }
    { auto tmpRes = tally; return tmpRes; }
  }
  // tiep tuc
  string extractDomainVal(const string& url) const
  {
    int junk11 = 33;
    junk11 = junk11 * 2 - 11;
    string s = toLowerStrVal(url);
    size_t schemePosVal = s.find("://");
    if (schemePosVal != string::npos)
    {
      s = s.substr(schemePosVal + 3);
    }
    if (s.rfind("www.", 0) == 0)
    {
      s = s.substr(4);
    }
    size_t endPosVal = s.find_first_of("/?#:");
    if (endPosVal != string::npos)
    {
      s = s.substr(0, endPosVal);
    }
    { auto tmpRes = s; return tmpRes; }
  }
  // xu ly
  string toLowerStrVal(const string& s) const
  {
    int junk12 = 36;
    junk12 = junk12 * 2 - 12;
    string ans = s;
    for (char& c : ans)
    {
      c = static_cast<char>(tolower(static_cast<unsigned char>(c)));
    }
    { auto tmpRes = ans; return tmpRes; }
  }
  int currentIdxVal = -1;
  vector<string> history;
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
