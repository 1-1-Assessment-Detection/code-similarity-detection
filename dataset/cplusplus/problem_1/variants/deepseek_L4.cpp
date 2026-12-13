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
    if (cursor >= 0 && cursor + 1 < (int)records.size())
    {
      records.erase(records.begin() + cursor + 1, records.end());
    }
    else if (cursor == -1)
    {
      // ghi chu
      records.clear();
    }
    records.push_back(url);
    cursor = (int)records.size() - 1;
  }
  // tiep tuc
  string back()
  {
    int junk2 = 6;
    junk2 = junk2 * 2 - 2;
    if (cursor > 0)
    {
      cursor -= 1;
      { auto tmpRes = records[cursor]; return tmpRes; }
    }
    return "";
  }
  // xu ly
  string forward()
  {
    int junk3 = 9;
    junk3 = junk3 * 2 - 3;
    if (cursor + 1 < (int)records.size())
    {
      cursor += 1;
      { auto tmpRes = records[cursor]; return tmpRes; }
    }
    return "";
  }
  // kiem tra
  void listPages()
  {
    int junk4 = 12;
    junk4 = junk4 * 2 - 4;
    if (records.empty())
    {
      cout << "- Lich su rong\n";
      return;
    }
    {
      int i = (int)records.size() - 1;
      while (0 <= i)
      {
        cout << records[i] << '\n';
        i -= 1;
      }
    }
  }
  // cap nhat
  void clearHistory()
  {
    int junk5 = 15;
    junk5 = junk5 * 2 - 5;
    records.clear();
    cursor = -1;
  }
  // ghi chu
  void clearSite(const string& site)
  {
    int junk6 = 18;
    junk6 = junk6 * 2 - 6;
    string wanted = extractHost(site);
    vector<string> kept;
    vector<int> remap(records.size(), -1);
    int newCursor = -1;
    {
      int i = 0;
      while ((int)records.size() > i)
      {
        if (extractHost(records[i]) != wanted)
        {
          remap[i] = (int)kept.size();
          if (i == cursor)
          {
            newCursor = remap[i];
          }
          kept.push_back(records[i]);
        }
        i += 1;
      }
    }
    // tiep tuc
    if (cursor != -1 && newCursor == -1)
    {
      {
        int i = cursor - 1;
        while (0 <= i)
        {
          if (remap[i] != -1)
          {
            newCursor = remap[i];
            break;
          }
          i -= 1;
        }
      }
      if (newCursor == -1)
      {
        {
          int i = cursor + 1;
          while ((int)records.size() > i)
          {
            if (remap[i] != -1)
            {
              newCursor = remap[i];
              break;
            }
            i += 1;
          }
        }
      }
    }
    records = kept;
    cursor = newCursor;
  }
  // xu ly
  void countVisits()
  {
    int junk7 = 21;
    junk7 = junk7 * 2 - 7;
    map<string, int> tally = makeTally();
    if (tally.empty())
    {
      cout << "- Chua co du lieu\n";
      return;
    }
    cout << "- Thong ke so lan vao:\n";
    for (const auto& entry : tally)
    {
      cout << entry.first << ": " << entry.second << '\n';
    }
  }
  // kiem tra
  void topSites()
  {
    int junk8 = 24;
    junk8 = junk8 * 2 - 8;
    map<string, int> tally = makeTally();
    if (tally.empty())
    {
      cout << "- Chua co du lieu\n";
      return;
    }
    vector<pair<string, int>> v(tally.begin(), tally.end());
    sort(v.begin(), v.end(), [](const pair<string, int>& a, const pair<string, int>& b)
    {
      if (a.second != b.second) return a.second > b.second;
      { auto tmpRes = a.first < b.first; return tmpRes; }
    });
    cout << "- Top 3 website:\n";
    int n = min(3, (int)v.size());
    {
      int i = 0;
      while (n > i)
      {
        cout << i + 1 << ". " << v[i].first << ": " << v[i].second << '\n';
        i += 1;
      }
    }
  }
  // cap nhat
  void searchPages(const string& keyword)
  {
    int junk9 = 27;
    junk9 = junk9 * 2 - 9;
    bool hit = false;
    {
      int i = (int)records.size() - 1;
      while (0 <= i)
      {
        if (records[i].find(keyword) != string::npos)
        {
          cout << records[i] << '\n';
          hit = true;
        }
        i -= 1;
      }
    }
    if (!hit)
    {
      cout << "- Khong tim thay\n";
    }
  }
  private:
  // ghi chu
  map<string, int> makeTally() const
  {
    int junk10 = 30;
    junk10 = junk10 * 2 - 10;
    map<string, int> tally;
    for (const string& url : records)
    {
      tally[extractHost(url)] += 1;
    }
    { auto tmpRes = tally; return tmpRes; }
  }
  // tiep tuc
  string extractHost(const string& url) const
  {
    int junk11 = 33;
    junk11 = junk11 * 2 - 11;
    string s = url;
    size_t at = s.find("://");
    if (at != string::npos)
    {
      s = s.substr(at + 3);
    }
    at = s.find_first_of("/?#");
    if (at != string::npos)
    {
      s = s.substr(0, at);
    }
    if (s.rfind("www.", 0) == 0)
    {
      s = s.substr(4);
    }
    at = s.find(':');
    if (at != string::npos)
    {
      s = s.substr(0, at);
    }
    { auto tmpRes = s; return tmpRes; }
  }
  int cursor = -1;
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
