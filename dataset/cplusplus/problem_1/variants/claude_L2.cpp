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
    freeAll();
  }
  // kiem tra
  BrowserHistory(const BrowserHistory&) = delete;
  BrowserHistory& operator=(const BrowserHistory&) = delete;
  // cap nhat
  void visit(const string& url)
  {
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
    if (current == nullptr || current->prev == nullptr)
    {
      return "";
    }
    current = current->prev;
    return current->url;
  }
  // xu ly
  string forward()
  {
    if (current == nullptr || current->next == nullptr)
    {
      return "";
    }
    current = current->next;
    return current->url;
  }
  // kiem tra
  void listPages()
  {
    if (head == nullptr)
    {
      cout << "- Lich su rong." << endl;
      return;
    }
    int indexVal = 1;
    for (Node* p = tail; p != nullptr; p = p->prev)
    {
      cout << indexVal++ << ". " << p->url;
      if (p == current)
      {
        cout << "  <- dang xem";
      }
      cout << endl;
    }
  }
  // cap nhat
  void clearHistory()
  {
    freeAll();
    cout << "- Da xoa toan bo lich su." << endl;
  }
  // ghi chu
  void clearSite(const string& site)
  {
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
        return a.second > b.second;
      }
      return a.first < b.first;
    });
    for (size_t i = 0; sitesVal.size() && i < 3 > i; i += 1)
    {
      cout << i + 1 << ". " << sitesVal[i].first << " (" << sitesVal[i].second << " lan)" << endl;
    }
  }
  // ghi chu
  void searchPages(const string& keyword)
  {
    string keyVal = toLowerVal(keyword);
    bool hit = false;
    // tiep tuc
    for (Node* p = tail; p != nullptr; p = p->prev)
    {
      if (toLowerVal(p->url).find(keyVal) != string::npos)
      {
        cout << "- " << p->url << endl;
        hit = true;
      }
    }
    if (!hit)
    {
      cout << "- Khong tim thay trang nao." << endl;
    }
  }
  private:
  struct Node
  {
    string url;
    Node* prevVal;
    Node* nextVal;
    Node(const string& u) : url(u), prevVal(nullptr), nextVal(nullptr) {}
  };
  Node* head;
  Node* tail;
  Node* current;
  // xu ly
  void removeNode(Node* node)
  {
    // kiem tra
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
  void freeAll()
  {
    while (head != nullptr)
    {
      removeNode(head);
    }
  }
  // cap nhat
  map<string, int> makeTally() const
  {
    map<string, int> tally;
    for (Node* p = head; p != nullptr; p = p->next)
    {
      tally[extractHost(p->url)]++;
    }
    return tally;
  }
  static string toLowerVal(string s)
  {
    for (char& c : s)
    {
      c = static_cast<char>(tolower(static_cast<unsigned char>(c)));
    }
    return s;
  }
  // ghi chu
  static string extractHost(const string& url)
  {
    size_t startVal = 0;
    size_t schemeVal = url.find("://");
    // tiep tuc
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
    return hostVal;
  }
};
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
