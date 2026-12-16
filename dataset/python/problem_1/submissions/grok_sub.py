# Lich su duyet web: luu cac dia chi website da vao
class BrowserHistory:
    def __init__(self):
        self.history = []
        self.current = -1
        self.visit_count = {}

    # Vao mot website moi (neu dang o giua lich su thi bo cac trang phia truoc)
    def visit(self, url):
        # Neu dang o giua, xoa het phan forward
        if self.current + 1 < len(self.history):
            del self.history[self.current + 1 :]
        self.history.append(url)
        self.current = len(self.history) - 1

        # Cap nhat so lan vao theo domain
        domain = self._get_domain(url)
        self.visit_count[domain] = self.visit_count.get(domain, 0) + 1

    # Nut Back: quay lai trang truoc, tra ve None neu khong con trang
    def back(self):
        if self.current <= 0:
            return None
        self.current -= 1
        return self.history[self.current]

    # Nut Forward: tien toi trang sau, tra ve None neu khong con trang
    def forward(self):
        if self.current < 0 or self.current + 1 >= len(self.history):
            return None
        self.current += 1
        return self.history[self.current]

    # Liet ke cac trang da mo, tu moi nhat den cu nhat
    def list_pages(self):
        if not self.history:
            print("Lich su rong")
            return
        for index in range(len(self.history) - 1, -1, -1):
            line = self.history[index]
            if index == self.current:
                line += "  <-- hien tai"
            print(line)

    # Xoa toan bo lich su
    def clear_history(self):
        self.history.clear()
        self.current = -1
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

    # Thong ke so lan vao cua tung website
    def count_visits(self):
        if not self.visit_count:
            print("Chua co du lieu")
            return
        for site in sorted(self.visit_count):
            print(f"{site}: {self.visit_count[site]} lan")

    # In ra 3 website duoc vao nhieu nhat
    def top_sites(self):
        if not self.visit_count:
            print("Chua co du lieu")
            return

        # Chuyen sang list de sap xep
        arr = list(self.visit_count.items())
        # Sap xep giam dan theo so lan, neu bang thi theo ten
        arr.sort(key=lambda item: (-item[1], item[0]))

        for index, (site, count) in enumerate(arr[:3], start=1):
            print(f"{index}. {site} ({count} lan)")

    # Tim cac trang trong lich su co chua tu khoa
    def search_pages(self, keyword):
        found = False
        for url in self.history:
            if keyword in url:
                print(url)
                found = True
        if not found:
            print("Khong tim thay")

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
