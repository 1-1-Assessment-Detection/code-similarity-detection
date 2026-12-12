# Thời gian dùng chuỗi dạng "yyyy-MM-dd HH:mm" (so sánh chuỗi = so sánh thời gian)


# Một nút của cây AVL, khóa là biển số xe (8 ký tự)
class Node:
    def __init__(self, plate):
        self.plate = plate
        self.visits = []      # danh sách (time_in, time_out) của xe
        self.left = None
        self.right = None
        self.height = 1


class ParkingAVL:
    def __init__(self):
        self.root = None

    def add_vehicle(self, plate, time_in, time_out):
        """a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào/ra."""
        # TODO
        pass

    def remove_vehicle(self, plate):
        """b) Xóa thông tin xe khỏi cấu trúc dữ liệu."""
        # TODO
        pass

    def list_in_range(self, time_from, time_to):
        """c) Liệt kê các xe vào bãi trong khoảng thời gian [time_from, time_to]."""
        # TODO
        pass

    def count_entries_by_day(self, day):
        """d) Thống kê số lượt xe vào trong 1 ngày (day dạng 'yyyy-MM-dd')."""
        # TODO
        return 0

    def _height(self, node):
        return node.height if node else 0

    # TODO: các hàm hỗ trợ (xoay trái/phải, cân bằng, tìm kiếm, duyệt cây...)


def main():
    parking = ParkingAVL()
    while True:
        print("\n1. Them xe\n2. Xoa xe\n3. Liet ke xe trong khoang thoi gian\n4. Thong ke luot vao trong ngay\n0. Thoat")
        choice = input("Chon: ").strip()
        if choice == "1":
            plate = input("Bien so: ").strip()
            time_in = input("Gio vao (yyyy-MM-dd HH:mm): ").strip()
            time_out = input("Gio ra (yyyy-MM-dd HH:mm): ").strip()
            parking.add_vehicle(plate, time_in, time_out)
        elif choice == "2":
            parking.remove_vehicle(input("Bien so: ").strip())
        elif choice == "3":
            time_from = input("Tu (yyyy-MM-dd HH:mm): ").strip()
            time_to = input("Den (yyyy-MM-dd HH:mm): ").strip()
            parking.list_in_range(time_from, time_to)
        elif choice == "4":
            day = input("Ngay (yyyy-MM-dd): ").strip()
            print("So luot vao:", parking.count_entries_by_day(day))
        elif choice == "0":
            break


if __name__ == "__main__":
    main()
