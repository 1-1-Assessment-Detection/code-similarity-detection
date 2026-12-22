from collections import Counter


class BrowserHistory:
    def __init__(self):
        self.back_stack = []
        self.fwd_stack = []
        self.active_page = None

    @property
    def history(self):
        pages = list(self.back_stack)
        if self.active_page is not None:
            pages.append(self.active_page)
        pages.extend(reversed(self.fwd_stack))
        return pages

    @history.setter
    def history(self, pages):
        old_idx = self.current_idx
        if old_idx < 0 or old_idx >= len(pages):
            old_idx = len(pages) - 1
        self._replace_stacks(pages, old_idx)

    @property
    def current_idx(self):
        if self.active_page is None:
            return -1
        return len(self.back_stack)

    @current_idx.setter
    def current_idx(self, index):
        self._replace_stacks(self.history, index)

    def _replace_stacks(self, pages, index):
        if not pages:
            self.back_stack = []
            self.fwd_stack = []
            self.active_page = None
            return
        if index < 0:
            index = 0
        elif index >= len(pages):
            index = len(pages) - 1
        self.back_stack = list(pages[:index])
        self.active_page = pages[index]
        self.fwd_stack = list(reversed(pages[index + 1 :]))

    def visit(self, url):
        if not url:
            return
        self.fwd_stack.clear()
        if self.active_page is not None:
            self.back_stack.append(self.active_page)
        self.active_page = url

    def back(self):
        if self.active_page is None or not self.back_stack:
            return None
        self.fwd_stack.append(self.active_page)
        self.active_page = self.back_stack.pop()
        return self.active_page

    def forward(self):
        if self.active_page is None or not self.fwd_stack:
            return None
        self.back_stack.append(self.active_page)
        self.active_page = self.fwd_stack.pop()
        return self.active_page

    def list_pages(self):
        pages = self.history
        if not pages:
            print("Lich su rong.")
            return
        for order, url in enumerate(reversed(pages), start=1):
            print(f"{order}. {url}")

    def clear_history(self):
        self.back_stack = []
        self.fwd_stack = []
        self.active_page = None
        print("Da xoa lich su.")

    # Xóa các trang thuộc một website (vd: "example.com")
    def clear_site(self, site):
        target_domain = self._extract_domain(site)
        if not target_domain or not self.history:
            print(f"Khong tim thay trang nao thuoc website: {site}")
            return

        remaining = []
        updated_idx = -1
        deleted_count = 0

        for index in range(len(self.history)):
            if self._extract_domain(self.history[index]) == target_domain:
                deleted_count += 1
            else:
                remaining.append(self.history[index])
                # Giu vi tri trang hien tai tro toi trang hop le gan nhat phia truoc hoac chinh no
                if index <= self.current_idx:
                    updated_idx = len(remaining) - 1

        # Truong hop cac trang tu current_idx tro ve truoc deu bi xoa nhung van con trang phia sau
        if updated_idx == -1 and remaining:
            updated_idx = 0

        self.history = remaining
        self.current_idx = updated_idx

        if deleted_count > 0:
            print(f"Da xoa {deleted_count} trang thuoc {target_domain}.")
        else:
            print(f"Khong tim thay trang nao thuoc website: {site}")

    def count_visits(self):
        pages = self.history
        if not pages:
            print("Lich su rong.")
            return
        counts = Counter(
            domain
            for domain in (self._extract_domain(url) for url in pages)
            if domain
        )
        for site, count in sorted(counts.items()):
            print(f"{site}: {count} lan")

    def top_sites(self):
        pages = self.history
        if not pages:
            print("Lich su rong.")
            return
        counts = Counter(
            domain
            for domain in (self._extract_domain(url) for url in pages)
            if domain
        )
        ranked = sorted(counts.items(), key=lambda item: (-item[1], item[0]))
        for rank, (site, count) in enumerate(ranked[:3], start=1):
            print(f"{rank}. {site} ({count} lan)")

    def search_pages(self, keyword):
        pages = self.history
        if not pages:
            print("Lich su rong.")
            return
        needle = self._to_lower_str(keyword)
        matches = [
            url for url in reversed(pages) if needle in self._to_lower_str(url)
        ]
        if not matches:
            print("Khong tim thay trang nao phu hop.")
            return
        for rank, url in enumerate(matches, start=1):
            print(f"{rank}. {url}")

    def _to_lower_str(self, text):
        return text.lower()

    # Trich xuat ten website (domain) tu mot dia chi URL bat ky
    def _extract_domain(self, url):
        text = self._to_lower_str(url)

        scheme_pos = text.find("://")
        if scheme_pos != -1:
            text = text[scheme_pos + 3 :]

        if text.startswith("www."):
            text = text[4:]

        end_pos = len(text)
        for separator in "/?#:":
            position = text.find(separator)
            if position != -1 and position < end_pos:
                end_pos = position
        return text[:end_pos]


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
