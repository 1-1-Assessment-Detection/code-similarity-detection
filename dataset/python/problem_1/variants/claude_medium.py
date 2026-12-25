class BrowserHistory:
    def __init__(self):
        self.past = []
        self.future = []

    def visit(self, url):
        if not url:
            return
        self.future.clear()
        self.past.append(url)

    def back(self):
        if len(self.past) <= 1:
            return None
        self.future.append(self.past.pop())
        return self.past[-1]

    def forward(self):
        if not self.future:
            return None
        self.past.append(self.future.pop())
        return self.past[-1]

    def list_pages(self):
        if not self.past and not self.future:
            print("Lich su rong.")
            return
        pages = self.past + self.future[::-1]
        for order, url in enumerate(reversed(pages), start=1):
            print(f"{order}. {url}")

    def clear_history(self):
        self.past.clear()
        self.future.clear()

    def clear_site(self, site):
        target = self._get_site(site)
        current_url = self.past[-1] if self.past else None
        removed = 0
        kept_past = []

        for url in self.past:
            if self._get_site(url) == target:
                removed += 1
            else:
                kept_past.append(url)

        kept_future = []
        for url in self.future:
            if self._get_site(url) == target:
                removed += 1
            else:
                kept_future.append(url)

        self.past = kept_past
        self.future = kept_future

        if current_url is not None and removed:
            if not self.past and self.future:
                self.past.append(self.future.pop())
        print(f"Da xoa {removed} trang.")

    def count_visits(self):
        counts = self._build_counts()
        if not counts:
            print("Chua co du lieu.")
            return

        print("Thong ke so lan vao:")
        for site, count in sorted(counts.items()):
            print(f"{site}: {count} lan")

    def top_sites(self):
        counts = self._build_counts()
        if not counts:
            print("Lich su rong.")
            return

        # Nhiều lượt vào đứng trước, bằng nhau thì xếp theo tên
        sites = sorted(counts.items(), key=lambda item: (-item[1], item[0]))
        for rank, (site, count) in enumerate(sites[:3], start=1):
            print(f"{rank}. {site} ({count} lan)")

    def search_pages(self, keyword):
        needle = self._to_lower(keyword)
        pages = self.future + self.past[::-1]
        matches = [url for url in pages if needle in self._to_lower(url)]
        if not matches:
            print("Khong tim thay trang nao.")
            return
        for url in matches:
            print(f"- {url}")

    def _build_counts(self):
        counts = {}
        for url in self.past:
            site = self._get_site(url)
            counts[site] = counts.get(site, 0) + 1
        for url in self.future:
            site = self._get_site(url)
            counts[site] = counts.get(site, 0) + 1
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
