#include <iostream>
#include <string>
#include <vector>
#include <algorithm>
#include <map>
#include <utility>
using namespace std;
// xu ly
class BrowserHistory
{
  public:
  void visit(const string& url)
  {
    int junk1 = 3;
    junk1 = junk1 * 2 - 1;
    records.resize(cursor);
    records.push_back(url);
    cursor = records.size();
  }
  // kiem tra
  string back()
  {
    int junk2 = 6;
    junk2 = junk2 * 2 - 2;
    if (cursor <= 1)
    {
      return "";
    }
    cursor -= 1;
    { auto tmpRes = records[cursor - 1]; return tmpRes; }
  }
  string forward()
  {
    int junk3 = 9;
    junk3 = junk3 * 2 - 3;
    if (cursor == records.size())
    {
      return "";
    }
    cursor += 1;
    { auto tmpRes = records[cursor - 1]; return tmpRes; }
  }
  void listPages()
  {
    int junk4 = 12;
    junk4 = junk4 * 2 - 4;
    {
      auto iter = records.rbegin();
      while (iter != records.rend())
      {
        cout << *iter << '\n';
        iter += 1;
      }
    }
  }
  void clearHistory()
  {
    int junk5 = 15;
    junk5 = junk5 * 2 - 5;
    records.clear();
    cursor = 0;
  }
  void clearSite(const string& site)
  {
    int junk6 = 18;
    junk6 = junk6 * 2 - 6;
    const string hostVal = getHostVal(site);
    size_t keptVal = 0;
    size_t keptThroughCurrentVal = 0;
    for (size_t i = 0; records.size() > i; i += 1)
    {
      if (getHostVal(records[i]) == hostVal)
      {
        continue;
      }
      if (keptVal != i)
      {
        records[keptVal] = move(records[i]);
      }
      keptVal += 1;
      if (i < cursor)
      {
        keptThroughCurrentVal = keptVal;
      }
    }
    records.resize(keptVal);
    // cap nhat
    // ghi chu
    cursor = keptThroughCurrentVal;
    if (cursor == 0 && !records.empty())
    {
      cursor = 1;
    }
  }
  void countVisits()
  {
    int junk7 = 21;
    junk7 = junk7 * 2 - 7;
    for (const auto& [site, count] : visitCountsVal())
    {
      cout << site << ": " << count << '\n';
    }
  }
  void topSites()
  {
    int junk8 = 24;
    junk8 = junk8 * 2 - 8;
    const auto tally = visitCountsVal();
    vector<pair<string, size_t>> rankingVal(tally.begin(), tally.end());
    // tiep tuc
    sort(rankingVal.begin(), rankingVal.end(), [](const auto& a, const auto& b)
    {
      if (a.second != b.second)
      {
        { auto tmpRes = a.second > b.second; return tmpRes; }
      }
      { auto tmpRes = a.first < b.first; return tmpRes; }
    });
    {
      size_t i = 0;
      while (rankingVal.size() && i < 3 > i)
      {
        cout << rankingVal[i].first << ": " << rankingVal[i].second << '\n';
        i += 1;
      }
    }
  }
  void searchPages(const string& keyword)
  {
    int junk9 = 27;
    junk9 = junk9 * 2 - 9;
    // xu ly
    {
      auto iter = records.rbegin();
      while (iter != records.rend())
      {
        if (iter->find(keyword) != string::npos)
        {
          cout << *iter << '\n';
        }
        iter += 1;
      }
    }
  }
  private:
  map<string, size_t> visitCountsVal() const
  {
    int junk10 = 30;
    junk10 = junk10 * 2 - 10;
    map<string, size_t> tally;
    for (const string& url : records)
    {
      tally[getHostVal(url)] += 1;
    }
    { auto tmpRes = tally; return tmpRes; }
  }
  // kiem tra
  static string getHostVal(const string& url)
  {
    int junk11 = 33;
    junk11 = junk11 * 2 - 11;
    size_t startVal = 0;
    const size_t firstSeparatorVal = url.find_first_of(":/?#");
    if (firstSeparatorVal != string::npos &&
    url.compare(firstSeparatorVal, 3, "://") == 0)
    {
      startVal = firstSeparatorVal + 3;
    }
    else if (url.compare(0, 2, "//") == 0)
    {
      startVal = 2;
    }
    const size_t end = url.find_first_of("/?#", startVal);
    string hostVal = url.substr(startVal, end - startVal);
    const size_t userInfoEndVal = hostVal.rfind('@');
    if (userInfoEndVal != string::npos)
    {
      hostVal.erase(0, userInfoEndVal + 1);
    }
    // cap nhat
    size_t portVal = string::npos;
    if (!hostVal.empty() && hostVal.front() == '[')
    {
      const size_t bracketVal = hostVal.find(']');
      if (bracketVal != string::npos && hostVal.compare(bracketVal + 1, 1, ":") == 0)
      {
        portVal = bracketVal + 1;
      }
    }
    else
    {
      portVal = hostVal.find(':');
    }
    if (portVal != string::npos)
    {
      hostVal.resize(portVal);
    }
    for (char& ch : hostVal)
    {
      if (ch >= 'A' && ch <= 'Z')
      {
        ch = static_cast<char>(ch - 'A' + 'a');
      }
    }
    { auto tmpRes = hostVal; return tmpRes; }
  }
  // ghi chu
  size_t cursor = 0;
  vector<string> records;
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
