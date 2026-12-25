"""
Cấu trúc dữ liệu: danh sách liên kết đôi, head là trang cũ nhất, tail là trang
mới nhất, current là trang đang xem. Back/Forward chỉ cần dời con trỏ current.

Các giả định:
- Website là phần tên miền của url, không phân biệt hoa thường, bỏ "www." và cổng.
  Tên miền con (vd: mail.example.com) được coi là một website khác.
- Thống kê tính trên các trang còn trong lịch sử.
- Tìm kiếm không phân biệt hoa thường.
"""


class _Node:
    __slots__ = ("url", "prev", "next")

    def __init__(self, url, prev=None, next=None):
        self.url = url
        self.prev = prev
        self.next = next


# Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory:
    def __init__(self):
        self.head = None
        self.tail = None
        self.current = None

    # Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    def visit(self, url):
        while self.tail is not self.current:
            self._remove_node(self.tail)

        node = _Node(url)
        if self.tail is None:
            self.head = self.tail = node
        else:
            node.prev = self.tail
            self.tail.next = node
            self.tail = node
        self.current = node

    # Nút Back: quay lại trang trước, trả về None nếu không còn trang
    def back(self):
        if self.current is None or self.current.prev is None:
            return None
        self.current = self.current.prev
        return self.current.url

    # Nút Forward: tiến tới trang sau, trả về None nếu không còn trang
    def forward(self):
        if self.current is None or self.current.next is None:
            return None
        self.current = self.current.next
        return self.current.url

    # Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    def list_pages(self):
        if self.head is None:
            print("Lich su rong.")
            return

        index = 1
        node = self.tail
        while node is not None:
            suffix = "  <- dang xem" if node is self.current else ""
            print(f"{index}. {node.url}{suffix}")
            index += 1
            node = node.prev

    # Xóa toàn bộ lịch sử
    def clear_history(self):
        while self.head is not None:
            self._remove_node(self.head)
        print("Da xoa toan bo lich su.")

    # Xóa các trang thuộc một website (vd: "example.com")
    def clear_site(self, site):
        target = self._get_site(site)
        removed = 0

        node = self.head
        while node is not None:
            next_node = node.next
            if self._get_site(node.url) == target:
                self._remove_node(node)
                removed += 1
            node = next_node

        print(f"Da xoa {removed} trang cua {target}.")

    # Thống kê số lần vào của từng website
    def count_visits(self):
        counts = self._build_counts()
        if not counts:
            print("Lich su rong.")
            return

        for site in sorted(counts):
            print(f"{site}: {counts[site]} lan")

    # In ra 3 website được vào nhiều nhất
    def top_sites(self):
        counts = self._build_counts()
        if not counts:
            print("Lich su rong.")
            return

        # Nhiều lượt vào đứng trước, bằng nhau thì xếp theo tên
        sites = sorted(counts.items(), key=lambda item: (-item[1], item[0]))
        for rank, (site, count) in enumerate(sites[:3], start=1):
            print(f"{rank}. {site} ({count} lan)")

    # Tìm các trang trong lịch sử có chứa từ khóa
    def search_pages(self, keyword):
        key = self._to_lower(keyword)
        found = False

        # Duyệt từ mới đến cũ, giống thứ tự khi liệt kê
        node = self.tail
        while node is not None:
            if key in self._to_lower(node.url):
                print(f"- {node.url}")
                found = True
            node = node.prev

        if not found:
            print("Khong tim thay trang nao.")

    def _remove_node(self, node):
        # Nếu xóa trang đang xem thì lùi về trang trước, không có thì lấy trang sau
        if node is self.current:
            self.current = node.prev if node.prev is not None else node.next

        if node.prev is not None:
            node.prev.next = node.next
        else:
            self.head = node.next

        if node.next is not None:
            node.next.prev = node.prev
        else:
            self.tail = node.prev

        node.prev = None
        node.next = None

    # Đếm số lần xuất hiện của từng website trong lịch sử
    def _build_counts(self):
        counts = {}
        node = self.head
        while node is not None:
            site = self._get_site(node.url)
            counts[site] = counts.get(site, 0) + 1
            node = node.next
        return counts

    @staticmethod
    def _to_lower(text):
        return text.lower()

    # Lấy tên website từ url, vd: "https://www.Example.com:80/a?x=1" -> "example.com"
    @classmethod
    def _get_site(cls, url):
        start = 0
        scheme = url.find("://")
        slash = url.find("/")
        # "://" phải nằm trước dấu '/' đầu tiên, tránh nhầm với url nằm trong tham số
        if scheme != -1 and (slash == -1 or scheme < slash):
            start = scheme + 3

        end = len(url)
        for separator in "/?#":
            position = url.find(separator, start)
            if position != -1 and position < end:
                end = position
        host = url[start:end]

        port = host.find(":")
        if port != -1:
            host = host[:port]

        host = cls._to_lower(host)
        if host.startswith("www."):
            host = host[4:]
        return host


def main():
    history = BrowserHistory()
    while True:
        print("\n1. Vao website\n2. Back\n3. Forward\n4. Liet ke\n5. Xoa lich su\n6. Xoa theo website\n7. Thong ke\n8. Top 3 website\n9. Tim kiem\n0. Thoat")
        choice = input("Chon: ").strip()
        if choice == "1":
            history.visit(input("Nhap url: ").strip())
        elif choice == "2":
            print("Back:", history.back())
        elif choice == "3":
            print("Forward:", history.forward())
        elif choice == "4":
            history.list_pages()
        elif choice == "5":
            history.clear_history()
        elif choice == "6":
            history.clear_site(input("Nhap website: ").strip())
        elif choice == "7":
            history.count_visits()
        elif choice == "8":
            history.top_sites()
        elif choice == "9":
            history.search_pages(input("Nhap tu khoa: ").strip())
        elif choice == "0":
            break


if __name__ == "__main__":
    main()
