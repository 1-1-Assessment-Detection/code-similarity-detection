# Lịch sử duyệt web: lưu danh sách địa chỉ website đã vào
class BrowserHistory:
    def __init__(self):
        # TODO: tự chọn cấu trúc dữ liệu để lưu lịch sử
        pass

    def visit(self, url):
        """Vào một website mới."""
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
        """Liệt kê danh sách các trang website đã mở."""
        # TODO
        pass

    def clear_history(self):
        """Xóa lịch sử các website đã vào."""
        # TODO
        pass

    def count_visits(self):
        """Thống kê số lần vào của từng website."""
        # TODO
        pass


def main():
    history = BrowserHistory()
    while True:
        print("\n1. Vao website\n2. Back\n3. Forward\n4. Liet ke\n5. Xoa lich su\n6. Thong ke\n0. Thoat")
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
            history.count_visits()
        elif choice == "0":
            break


if __name__ == "__main__":
    main()
