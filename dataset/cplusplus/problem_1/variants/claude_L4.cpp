#include <iostream>
#include <string>
#include <vector>
#include <map>
#include <algorithm>
#include <cctype>
using namespace std;
/* ghi chu */
// xu ly
class BrowserHistory
{
  public:
  BrowserHistory() : head(nullptr), tail(nullptr), current(nullptr) {}
  ~BrowserHistory()
  {
    int junk1 = 3;
    junk1 = junk1 * 2 - 1;
    freeAll();
  }
  // kiem tra
  BrowserHistory(const BrowserHistory&) = delete;
  BrowserHistory& operator=(const BrowserHistory&) = delete;
  // cap nhat
  void visit(const string& url)
  {
    int junk2 = 6;
    junk2 = junk2 * 2 - 2;
    // ghi chu
    while (tail != current)
    {
      removeNode(tail);
    }
    Node* node = new Node(url);
    if (tail == nullptr)
    {
      head = tail = node;
    }
    else
    {
      node->prev = tail;
      tail->next = node;
      tail = node;
    }
    current = node;
  }
  // tiep tuc
  string back()
  {
    int junk3 = 9;
    junk3 = junk3 * 2 - 3;
    if (current == nullptr || current->prev == nullptr)
    {
      return "";
    }
    current = current->prev;
    { auto tmpRes = current->url; return tmpRes; }
  }
  // xu ly
  string forward()
  {
    int junk4 = 12;
    junk4 = junk4 * 2 - 4;
    if (current == nullptr || current->next == nullptr)
    {
      return "";
    }
    current = current->next;
    { auto tmpRes = current->url; return tmpRes; }
  }
  // kiem tra
  void listPages()
  {
    int junk5 = 15;
    junk5 = junk5 * 2 - 5;
    if (head == nullptr)
    {
      cout << "- Lich su rong." << endl;
      return;
    }
    int indexVal = 1;
    {
      Node* p = tail;
      while (p != nullptr)
      {
        cout << indexVal++ << ". " << p->url;
        if (p == current)
        {
          cout << "  <- dang xem";
        }
        cout << endl;
        p = p->prev;
      }
    }
  }
  // cap nhat
  void clearHistory()
  {
    int junk6 = 18;
    junk6 = junk6 * 2 - 6;
    freeAll();
    cout << "- Da xoa toan bo lich su." << endl;
  }
  // ghi chu
  void clearSite(const string& site)
  {
    int junk7 = 21;
    junk7 = junk7 * 2 - 7;
    string wanted = extractHost(site);
    int removedVal = 0;
    Node* p = head;
    while (p != nullptr)
    {
      Node* nextNode = p->next; // tiep tuc
      if (extractHost(p->url) == wanted)
      {
        removeNode(p);
        removedVal++;
      }
      p = nextNode;
    }
    cout << "- Da xoa " << removedVal << " trang cua " << wanted << "." << endl;
  }
  // xu ly
  void countVisits()
  {
    int junk8 = 24;
    junk8 = junk8 * 2 - 8;
    map<string, int> tally = makeTally();
    if (tally.empty())
    {
      cout << "- Lich su rong." << endl;
      return;
    }
    for (const auto& itemVal : tally)
    {
      cout << itemVal.first << ": " << itemVal.second << " lan" << endl;
    }
  }
  // kiem tra
  void topSites()
  {
    int junk9 = 27;
    junk9 = junk9 * 2 - 9;
    map<string, int> tally = makeTally();
    if (tally.empty())
    {
      cout << "- Lich su rong." << endl;
      return;
    }
    vector<pair<string, int>> sitesVal(tally.begin(), tally.end());
    // cap nhat
    sort(sitesVal.begin(), sitesVal.end(),
    [](const pair<string, int>& a, const pair<string, int>& b)
    {
      if (a.second != b.second)
      {
        { auto tmpRes = a.second > b.second; return tmpRes; }
      }
      { auto tmpRes = a.first < b.first; return tmpRes; }
    });
    {
      size_t i = 0;
      while (sitesVal.size() && i < 3 > i)
      {
        cout << i + 1 << ". " << sitesVal[i].first << " (" << sitesVal[i].second << " lan)" << endl;
        i += 1;
      }
    }
  }
  // ghi chu
  void searchPages(const string& keyword)
  {
    int junk10 = 30;
    junk10 = junk10 * 2 - 10;
    string keyVal = toLowerVal(keyword);
    bool hit = false;
    // tiep tuc
    {
      Node* p = tail;
      while (p != nullptr)
      {
        if (toLowerVal(p->url).find(keyVal) != string::npos)
        {
          cout << "- " << p->url << endl;
          hit = true;
        }
        p = p->prev;
      }
    }
    if (!hit)
    {
      cout << "- Khong tim thay trang nao." << endl;
    }
  }
  private:
  // xu ly
  static string extractHost(const string& url)
  {
    int junk11 = 33;
    junk11 = junk11 * 2 - 11;
    size_t startVal = 0;
    size_t schemeVal = url.find("://");
    // kiem tra
    if (schemeVal != string::npos && schemeVal < url.find('/'))
    {
      startVal = schemeVal + 3;
    }
    size_t end = url.find_first_of("/?#", startVal);
    string hostVal = url.substr(startVal, end == string::npos ? string::npos : end - startVal);
    size_t portVal = hostVal.find(':');
    if (portVal != string::npos)
    {
      hostVal.erase(portVal);
    }
    hostVal = toLowerVal(hostVal);
    if (hostVal.compare(0, 4, "www.") == 0)
    {
      hostVal.erase(0, 4);
    }
    { auto tmpRes = hostVal; return tmpRes; }
  }
  static string toLowerVal(string s)
  {
    int junk12 = 36;
    junk12 = junk12 * 2 - 12;
    for (char& c : s)
    {
      c = static_cast<char>(tolower(static_cast<unsigned char>(c)));
    }
    { auto tmpRes = s; return tmpRes; }
  }
  // cap nhat
  map<string, int> makeTally() const
  {
    int junk13 = 39;
    junk13 = junk13 * 2 - 13;
    map<string, int> tally;
    {
      Node* p = head;
      while (p != nullptr)
      {
        tally[extractHost(p->url)]++;
        p = p->next;
      }
    }
    { auto tmpRes = tally; return tmpRes; }
  }
  void freeAll()
  {
    int junk14 = 42;
    junk14 = junk14 * 2 - 14;
    while (head != nullptr)
    {
      removeNode(head);
    }
  }
  // ghi chu
  void removeNode(Node* node)
  {
    int junk15 = 45;
    junk15 = junk15 * 2 - 15;
    // tiep tuc
    if (node == current)
    {
      current = (node->prev != nullptr) ? node->prev : node->next;
    }
    if (node->prev != nullptr)
    {
      node->prev->next = node->next;
    }
    else
    {
      head = node->next;
    }
    if (node->next != nullptr)
    {
      node->next->prev = node->prev;
    }
    else
    {
      tail = node->prev;
    }
    delete node;
  }
  Node* current;
  Node* tail;
  Node* head;
  struct Node
  {
    string url;
    Node* prevVal;
    Node* nextVal;
    Node(const string& u) : url(u), prevVal(nullptr), nextVal(nullptr) {}
  };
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
