# Lịch sử duyệt web: lưu các địa chỉ website đã vào
# Gia dinh hop ly cho cac truong hop chua ro trong de:
# 1. Dung list ket hop chi so current_idx de quan ly lich su theo thu tu thoi gian.
# 2. Khi dang o trang dau/cuoi ma bam Back/Forward, giu nguyen trang hien tai va tra ve None.
# 3. Ten website (domain) duoc tach tu URL bang cach bo giao thuc, "www.", port va duong dan phia sau.
# 4. Thong ke va Top 3 duoc tinh tren cac trang dang con ton tai trong lich su hien tai.
class BrowserHistory:
    def __init__(self):
        self.history = []
        self.current_idx = -1

    # Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)
    def visit(self, url):
        if not url:
            return
        # Neu dang o giua lich su, cat bo toan bo cac trang phia sau current_idx
        if self.current_idx + 1 < len(self.history):
            del self.history[self.current_idx + 1 :]
        self.history.append(url)
        self.current_idx = len(self.history) - 1

    # Nút Back: quay lại trang trước, trả về None nếu không còn trang
    def back(self):
        if self.current_idx <= 0:
            return None
        self.current_idx -= 1
        return self.history[self.current_idx]

    # Nút Forward: tiến tới trang sau, trả về None nếu không còn trang
    def forward(self):
        if not self.history or self.current_idx >= len(self.history) - 1:
            return None
        self.current_idx += 1
        return self.history[self.current_idx]

    # Liệt kê các trang đã mở, từ mới nhất đến cũ nhất
    def list_pages(self):
        if not self.history:
            print("Lich su duyet web trong.")
            return
        print("Danh sach trang da mo (moi nhat -> cu nhat):")
        order = 1
        for index in range(len(self.history) - 1, -1, -1):
            marker = " [trang hien tai]" if index == self.current_idx else ""
            print(f"{order}. {self.history[index]}{marker}")
            order += 1

    # Xóa toàn bộ lịch sử
    def clear_history(self):
        self.history.clear()
        self.current_idx = -1
        print("Da xoa toan bo lich su.")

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

    # Thống kê số lần vào của từng website
    def count_visits(self):
        if not self.history:
            print("Lich su trong, chua co du lieu thong ke.")
            return

        counts = self._build_site_counts()
        print("Thong ke so lan truy cap theo website:")
        for site in sorted(counts):
            print(f"- {site}: {counts[site]} lan")

    # In ra 3 website được vào nhiều nhất
    def top_sites(self):
        if not self.history:
            print("Lich su trong, chua co du lieu thong ke.")
            return

        counts = self._build_site_counts()
        ranked = sorted(counts.items(), key=lambda item: (-item[1], item[0]))
        limit = min(3, len(ranked))

        print(f"Top {limit} website duoc truy cap nhieu nhat:")
        for index in range(limit):
            site, count = ranked[index]
            print(f"{index + 1}. {site} ({count} lan)")

    # Tìm các trang trong lịch sử có chứa từ khóa
    def search_pages(self, keyword):
        if not self.history:
            print("Lich su duyet web trong.")
            return

        lower_keyword = self._to_lower_str(keyword)
        found_count = 0

        print(f'Ket qua tim kiem voi tu khoa "{keyword}":')
        for index in range(len(self.history) - 1, -1, -1):
            if lower_keyword in self._to_lower_str(self.history[index]):
                found_count += 1
                print(f"{found_count}. {self.history[index]}")

        if found_count == 0:
            print("Khong tim thay trang nao phu hop.")

    # Chuyen chuoi ve chu thuong de tim kiem va so sanh ten mien khong phan biet hoa thuong
    @staticmethod
    def _to_lower_str(text):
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

    # Dem so lan xuat hien cua tung website trong lich su hien tai
    def _build_site_counts(self):
        counts = {}
        for url in self.history:
            domain = self._extract_domain(url)
            if domain:
                counts[domain] = counts.get(domain, 0) + 1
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
