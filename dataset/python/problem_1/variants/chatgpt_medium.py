from collections import Counter, deque


class BrowserHistory:
    def __init__(self):
        self.history = deque()
        self.cursor = -1

    def visit(self, url):
        while len(self.history) > self.cursor + 1:
            self.history.pop()
        self.history.append(url)
        self.cursor = len(self.history) - 1

    def back(self):
        if self.cursor <= 0:
            return None
        self.cursor -= 1
        return self.history[self.cursor]

    def forward(self):
        if self.cursor + 1 >= len(self.history):
            return None
        self.cursor += 1
        return self.history[self.cursor]

    def list_pages(self):
        if not self.history:
            print("Lich su rong.")
            return
        order = 1
        for index in range(len(self.history) - 1, -1, -1):
            print(f"{order}. {self.history[index]}")
            order += 1

    def clear_history(self):
        self.history.clear()
        self.cursor = -1

    def clear_site(self, site):
        target = self._get_host(site)
        removed_before_cursor = 0
        filtered = deque()

        for index, url in enumerate(self.history):
            if self._get_host(url) == target:
                if index <= self.cursor:
                    removed_before_cursor += 1
                continue
            filtered.append(url)

        self.history = filtered
        if self.cursor >= 0:
            self.cursor -= removed_before_cursor
        if self.cursor < 0 and self.history:
            self.cursor = 0
        elif self.cursor >= len(self.history):
            self.cursor = len(self.history) - 1

    def count_visits(self):
        if not self.history:
            print("Lich su rong.")
            return
        for site, count in sorted(self._visit_counts().items()):
            print(f"{site}: {count} lan")

    def top_sites(self) -> None:
        counts = self._visit_counts()
        ranking = list(counts.items())

        # Khi bằng số lượt, xếp theo thứ tự tên website.
        ranking.sort(key=lambda item: (-item[1], item[0]))

        for site, count in ranking[:3]:
            print(f"{site}: {count}")

    def search_pages(self, keyword):
        matches = [url for url in reversed(self.history) if keyword in url]
        if not matches:
            print("Khong tim thay.")
            return
        print("\n".join(matches))

    @staticmethod
    def _get_host(url: str) -> str:
        start = 0
        first_separator = len(url)
        for separator in ":/?#":
            position = url.find(separator)
            if position != -1 and position < first_separator:
                first_separator = position

        if first_separator != len(url) and url.startswith("://", first_separator):
            start = first_separator + 3
        elif url.startswith("//"):
            start = 2

        end = len(url)
        for separator in "/?#":
            position = url.find(separator, start)
            if position != -1 and position < end:
                end = position
        host = url[start:end]

        user_info_end = host.rfind("@")
        if user_info_end != -1:
            host = host[user_info_end + 1 :]

        # Địa chỉ IPv6 nằm trong ngoặc vuông và có thể chứa dấu hai chấm.
        port = -1
        if host.startswith("["):
            bracket = host.find("]")
            if bracket != -1 and host[bracket + 1 : bracket + 2] == ":":
                port = bracket + 1
        else:
            port = host.find(":")
        if port != -1:
            host = host[:port]

        return host.lower()

    def _visit_counts(self):
        return Counter(self._get_host(url) for url in self.history)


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
