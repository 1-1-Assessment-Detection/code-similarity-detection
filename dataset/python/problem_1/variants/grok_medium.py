class _Entry:
    __slots__ = ("addr", "next_node")

    def __init__(self, addr, next_node=None):
        self.addr = addr
        self.next_node = next_node


class BrowserHistory:
    def __init__(self):
        self.head = None
        self.tail = None
        self.current_entry = None
        self.length = 0
        self.visit_count = {}

    @property
    def history(self):
        pages = []
        node = self.head
        while node is not None:
            pages.append(node.addr)
            node = node.next_node
        return pages

    @history.setter
    def history(self, pages):
        self.head = None
        self.tail = None
        self.current_entry = None
        self.length = 0
        for addr in pages:
            entry = _Entry(addr, None)
            if self.tail is None:
                self.head = entry
            else:
                self.tail.next_node = entry
            self.tail = entry
            self.length += 1

    @property
    def current(self):
        node = self.head
        index = 0
        while node is not None:
            if node is self.current_entry:
                return index
            node = node.next_node
            index += 1
        return -1

    @current.setter
    def current(self, index):
        if index < 0:
            self.current_entry = None
            return
        node = self.head
        position = 0
        while node is not None:
            if position == index:
                self.current_entry = node
                return
            node = node.next_node
            position += 1
        self.current_entry = None

    def visit(self, url):
        if self.current_entry is None:
            self.head = None
            self.tail = None
            self.length = 0
        else:
            self.current_entry.next_node = None
            self.tail = self.current_entry
            self.length = self.current + 1

        entry = _Entry(url, None)
        if self.tail is None:
            self.head = entry
        else:
            self.tail.next_node = entry
        self.tail = entry
        self.current_entry = entry
        self.length += 1

        domain = self._get_domain(url)
        self.visit_count[domain] = self.visit_count.get(domain, 0) + 1

    def back(self):
        if self.current_entry is None or self.current_entry is self.head:
            return None
        node = self.head
        while node.next_node is not self.current_entry:
            node = node.next_node
        self.current_entry = node
        return node.addr

    def forward(self):
        if self.current_entry is None or self.current_entry.next_node is None:
            return None
        self.current_entry = self.current_entry.next_node
        return self.current_entry.addr

    def list_pages(self):
        pages = self.history
        if not pages:
            print("Lich su rong")
            return
        active_index = self.current
        order = 1
        for index in range(len(pages) - 1, -1, -1):
            marker = "  <-- hien tai" if index == active_index else ""
            print(f"{order}. {pages[index]}{marker}")
            order += 1

    def clear_history(self):
        self.head = None
        self.tail = None
        self.current_entry = None
        self.length = 0
        self.visit_count.clear()

    # Xoa cac trang thuoc mot website (vd: "example.com")
    def clear_site(self, site):
        if not self.history:
            return

        # Luu lai url hien tai de tim lai sau khi xoa
        cur_url = self.history[self.current] if self.current >= 0 else ""

        # Xoa cac url co domain trung voi site
        new_history = []
        for url in self.history:
            if self._get_domain(url) != site:
                new_history.append(url)
            else:
                # Giam so lan vao
                self.visit_count[site] = self.visit_count.get(site, 0) - 1
                if self.visit_count[site] <= 0:
                    self.visit_count.pop(site, None)

        self.history = new_history

        # Tim lai vi tri current
        self.current = -1
        if cur_url:
            for index, url in enumerate(self.history):
                if url == cur_url:
                    self.current = index
                    break
        # Neu khong tim thay (bi xoa), ve trang cuoi cung neu con
        if self.current < 0 and self.history:
            self.current = len(self.history) - 1

    def count_visits(self):
        if not self.visit_count:
            print("Chua co du lieu")
            return
        for site, count in sorted(self.visit_count.items()):
            print(f"{site}: {count} lan")

    def top_sites(self):
        if not self.visit_count:
            print("Chua co du lieu")
            return
        items = sorted(
            self.visit_count.items(), key=lambda item: (-item[1], item[0])
        )
        for rank, (site, count) in enumerate(items[:3], start=1):
            print(f"{rank}. {site} ({count} lan)")

    def search_pages(self, keyword):
        pages = self.history
        matches = [url for url in reversed(pages) if keyword in url]
        if not matches:
            print("Khong tim thay")
            return
        for url in matches:
            print(url)

    # Lay domain tu url (bo protocol va path)
    # Vi du: "https://example.com/page" -> "example.com"
    #        "example.com" -> "example.com"
    def _get_domain(self, url):
        text = url
        # Bo protocol neu co
        position = text.find("://")
        if position != -1:
            text = text[position + 3 :]
        # Lay phan truoc dau /
        position = text.find("/")
        if position != -1:
            text = text[:position]
        # Bo www. neu co
        if text.startswith("www."):
            text = text[4:]
        return text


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
