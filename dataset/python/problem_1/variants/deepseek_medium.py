from collections import Counter, deque


class BrowserHistory:
    def __init__(self):
        self._pages = deque()
        self.active_idx = -1

    @property
    def pages(self):
        return self._pages

    @pages.setter
    def pages(self, value):
        self._pages = deque(value)

    @property
    def current(self):
        return self.active_idx

    @current.setter
    def current(self, value):
        self.active_idx = value

    def visit(self, url):
        if self.active_idx >= 0 and self.active_idx + 1 < len(self._pages):
            while len(self._pages) > self.active_idx + 1:
                self._pages.pop()
        elif self.active_idx == -1:
            self._pages.clear()

        self._pages.append(url)
        self.active_idx = len(self._pages) - 1

    def back(self):
        if self.active_idx > 0:
            self.active_idx -= 1
            return self._pages[self.active_idx]
        return None

    def forward(self):
        if self.active_idx + 1 < len(self._pages):
            self.active_idx += 1
            return self._pages[self.active_idx]
        return None

    def list_pages(self):
        if not self._pages:
            print("Lich su rong.")
            return
        order = 1
        for index in range(len(self._pages) - 1, -1, -1):
            print(f"{order}. {self._pages[index]}")
            order += 1

    def clear_history(self):
        self._pages.clear()
        self.active_idx = -1

    # Xóa các trang thuộc một website (vd: "example.com")
    def clear_site(self, site):
        target = self._extract_site(site)
        new_pages = []
        old_to_new = [-1] * len(self.pages)
        new_current = -1

        for index in range(len(self.pages)):
            if self._extract_site(self.pages[index]) != target:
                old_to_new[index] = len(new_pages)
                if index == self.current:
                    new_current = old_to_new[index]
                new_pages.append(self.pages[index])

        # Nếu trang hiện tại bị xóa, chọn trang gần nhất còn lại (ưu tiên phía trước)
        if self.current != -1 and new_current == -1:
            for index in range(self.current - 1, -1, -1):
                if old_to_new[index] != -1:
                    new_current = old_to_new[index]
                    break
            if new_current == -1:
                for index in range(self.current + 1, len(self.pages)):
                    if old_to_new[index] != -1:
                        new_current = old_to_new[index]
                        break

        self.pages = new_pages
        self.current = new_current

    def count_visits(self):
        if not self._pages:
            print("Chua co du lieu")
            return
        tally = Counter(self._extract_site(url) for url in self._pages)
        for site in sorted(tally):
            print(f"{site}: {tally[site]}")

    def top_sites(self):
        if not self._pages:
            print("Chua co du lieu")
            return
        tally = Counter(self._extract_site(url) for url in self._pages)
        ranked = sorted(tally.items(), key=lambda item: (-item[1], item[0]))
        for position, (site, count) in enumerate(ranked[:3], start=1):
            print(f"{position}. {site} ({count})")

    def search_pages(self, keyword):
        if not self._pages:
            print("Lich su rong.")
            return
        found = False
        for url in reversed(self._pages):
            if keyword in url:
                print(url)
                found = True
        if not found:
            print("Khong tim thay")

    def _extract_site(self, url):
        body = url
        scheme_at = body.find("://")
        if scheme_at != -1:
            body = body[scheme_at + 3 :]

        cut = len(body)
        for mark in ("/", "?", "#"):
            at = body.find(mark)
            if at != -1 and at < cut:
                cut = at
        body = body[:cut]

        if body[:4] == "www.":
            body = body[4:]

        port_at = body.find(":")
        if port_at != -1:
            body = body[:port_at]
        return body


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
