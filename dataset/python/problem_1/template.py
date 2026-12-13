# Lịch sử duyệt web: lưu các địa chỉ website đã vào
class BrowserHistory:
    def __init__(self):
        # TODO: tự chọn cấu trúc dữ liệu để lưu lịch sử
        pass

    def visit(self, url):
        """Vào một website mới (nếu đang ở giữa lịch sử thì bỏ các trang phía trước)."""
        # TODO
        pass

    def back(self):
        """Nút Back: quay lại trang trước, trả về url (None nếu không còn trang)."""
        # TODO
        return None

    def forward(self):
        """Nút Forward: tiến tới trang sau, trả về url (None nếu không còn trang)."""
        # TODO
        return None

    def list_pages(self):
        """Liệt kê các trang đã mở, từ mới nhất đến cũ nhất."""
        # TODO
        pass

    def clear_history(self):
        """Xóa toàn bộ lịch sử."""
        # TODO
        pass

    def clear_site(self, site):
        """Xóa các trang thuộc một website (vd: 'example.com')."""
        # TODO
        pass

    def count_visits(self):
        """Thống kê số lần vào của từng website."""
        # TODO
        pass

    def top_sites(self):
        """In ra 3 website được vào nhiều nhất."""
        # TODO
        pass

    def search_pages(self, keyword):
        """Tìm các trang trong lịch sử có chứa từ khóa."""
        # TODO
        pass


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
