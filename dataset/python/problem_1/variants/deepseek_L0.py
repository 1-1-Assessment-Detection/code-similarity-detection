# Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory:
    def __init__(self):
        self.pages = []
        self.current = -1

    # Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    def visit(self, url):
        # Nếu đang không ở cuối lịch sử thì bỏ các trang phía sau
        if self.current >= 0 and self.current + 1 < len(self.pages):
            del self.pages[self.current + 1 :]
        elif self.current == -1:
            # Không có trang hiện tại: bắt đầu lại lịch sử
            self.pages.clear()

        self.pages.append(url)
        self.current = len(self.pages) - 1

    # Nút Back: quay lại trang trước, trả về None nếu không còn trang
    def back(self):
        if self.current > 0:
            self.current -= 1
            return self.pages[self.current]
        return None

    # Nút Forward: tiến tới trang sau, trả về None nếu không còn trang
    def forward(self):
        if self.current + 1 < len(self.pages):
            self.current += 1
            return self.pages[self.current]
        return None

    # Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    def list_pages(self):
        if not self.pages:
            print("Lich su rong")
            return

        for index in range(len(self.pages) - 1, -1, -1):
            print(self.pages[index])

    # Xóa toàn bộ lịch sử
    def clear_history(self):
        self.pages.clear()
        self.current = -1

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

    # Thống kê số lần vào của từng website
    def count_visits(self):
        counts = self._count_sites()

        if not counts:
            print("Chua co du lieu")
            return

        print("Thong ke so lan vao:")
        for site in sorted(counts):
            print(f"{site}: {counts[site]}")

    # In ra 3 website được vào nhiều nhất
    def top_sites(self):
        counts = self._count_sites()

        if not counts:
            print("Chua co du lieu")
            return

        ranked = list(counts.items())
        ranked.sort(key=lambda item: (-item[1], item[0]))

        print("Top 3 website:")
        for index, (site, count) in enumerate(ranked[:3], start=1):
            print(f"{index}. {site}: {count}")

    # Tìm các trang trong lịch sử có chứa từ khóa
    def search_pages(self, keyword):
        found = False
        for index in range(len(self.pages) - 1, -1, -1):
            if keyword in self.pages[index]:
                print(self.pages[index])
                found = True

        if not found:
            print("Khong tim thay")

    # Lấy tên website từ URL
    def _extract_site(self, url):
        text = url

        position = text.find("://")
        if position != -1:
            text = text[position + 3 :]

        end = len(text)
        for separator in "/?#":
            position = text.find(separator)
            if position != -1 and position < end:
                end = position
        text = text[:end]

        if text.startswith("www."):
            text = text[4:]

        position = text.find(":")
        if position != -1:
            text = text[:position]

        return text

    # Đếm số lần vào của từng website trong lịch sử hiện tại
    def _count_sites(self):
        counts = {}
        for url in self.pages:
            site = self._extract_site(url)
            counts[site] = counts.get(site, 0) + 1
        return counts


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
