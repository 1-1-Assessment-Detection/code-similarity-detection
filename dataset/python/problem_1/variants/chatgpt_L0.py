from typing import Dict, List, Optional


# Lịch sử duyệt web lưu từng lần mở trang, kể cả các URL trùng nhau.
class BrowserHistory:
    def __init__(self) -> None:
        self.pages: List[str] = []
        # Vị trí trang hiện tại tính từ 1. Giá trị 0 biểu thị lịch sử rỗng.
        self.current: int = 0

    def visit(self, url: str) -> None:
        self.pages = self.pages[: self.current]
        self.pages.append(url)
        self.current = len(self.pages)

    # Nếu không thể lùi hoặc tiến, trả về None và giữ nguyên vị trí.
    def back(self) -> Optional[str]:
        if self.current <= 1:
            return None
        self.current -= 1
        return self.pages[self.current - 1]

    def forward(self) -> Optional[str]:
        if self.current == len(self.pages):
            return None
        self.current += 1
        return self.pages[self.current - 1]

    def list_pages(self) -> None:
        for page in reversed(self.pages):
            print(page)

    def clear_history(self) -> None:
        self.pages.clear()
        self.current = 0

    def clear_site(self, site: str) -> None:
        target_host = self._get_host(site)
        kept = 0
        kept_through_current = 0

        for index in range(len(self.pages)):
            if self._get_host(self.pages[index]) == target_host:
                continue

            if kept != index:
                self.pages[kept] = self.pages[index]
            kept += 1

            if index < self.current:
                kept_through_current = kept

        del self.pages[kept:]
        # Nếu trang hiện tại bị xóa, ưu tiên trang trước gần nhất.
        # Nếu không còn trang nào phía trước, chọn trang sau gần nhất.
        self.current = kept_through_current
        if self.current == 0 and self.pages:
            self.current = 1

    def count_visits(self) -> None:
        for site, count in sorted(self._visit_counts().items()):
            print(f"{site}: {count}")

    def top_sites(self) -> None:
        counts = self._visit_counts()
        ranking = list(counts.items())

        # Khi bằng số lượt, xếp theo thứ tự tên website.
        ranking.sort(key=lambda item: (-item[1], item[0]))

        for site, count in ranking[:3]:
            print(f"{site}: {count}")

    def search_pages(self, keyword: str) -> None:
        # Tìm chuỗi con có phân biệt chữ hoa và chữ thường.
        for page in reversed(self.pages):
            if keyword in page:
                print(page)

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

    def _visit_counts(self) -> Dict[str, int]:
        counts: Dict[str, int] = {}
        for page in self.pages:
            host = self._get_host(page)
            counts[host] = counts.get(host, 0) + 1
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
