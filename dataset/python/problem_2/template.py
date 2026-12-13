# Thời gian dùng chuỗi dạng "yyyy-MM-dd HH:mm"
# Biển số xe gồm 8 ký tự, dùng làm khóa định danh xe
class ParkingLot:
    def __init__(self):
        # TODO: tự chọn cấu trúc dữ liệu để lưu thông tin xe, đảm bảo tra cứu nhanh
        pass

    def vehicle_in(self, plate, time_in):
        """a) Xe vào bãi. Nếu xe chưa có thì thêm mới, nếu đã có thì chỉ thêm lượt vào mới."""
        # TODO
        pass

    def vehicle_out(self, plate, time_out):
        """a) Xe ra khỏi bãi: ghi nhận giờ ra cho lượt vào gần nhất của xe."""
        # TODO
        pass

    def remove_vehicle(self, plate):
        """b) Xóa toàn bộ thông tin của xe khỏi hệ thống."""
        # TODO
        pass

    def list_in_range(self, time_from, time_to):
        """c) Liệt kê các xe vào bãi trong khoảng [time_from, time_to], sắp theo thời gian vào."""
        # TODO
        pass

    def count_entries_by_day(self, day):
        """d) Số lượt xe vào trong một ngày (day dạng 'yyyy-MM-dd')."""
        # TODO
        return 0

    def list_parked_vehicles(self):
        """e) Liệt kê các xe hiện còn trong bãi (đã vào, chưa ra)."""
        # TODO
        pass

    def longest_stay(self, day):
        """f) In ra xe có lượt ở lại bãi lâu nhất trong một ngày (biển số và số phút)."""
        # TODO
        pass


def main():
    parking = ParkingLot()
    while True:
        print("\n1. Xe vao\n2. Xe ra\n3. Xoa xe\n4. Liet ke xe vao trong khoang thoi gian\n5. Thong ke luot vao trong ngay\n6. Xe dang trong bai\n7. Xe o lau nhat trong ngay\n0. Thoat")
        choice = input("Chon: ").strip()
        if choice == "1":
            plate = input("Bien so: ").strip()
            parking.vehicle_in(plate, input("Gio vao (yyyy-MM-dd HH:mm): ").strip())
        elif choice == "2":
            plate = input("Bien so: ").strip()
            parking.vehicle_out(plate, input("Gio ra (yyyy-MM-dd HH:mm): ").strip())
        elif choice == "3":
            parking.remove_vehicle(input("Bien so: ").strip())
        elif choice == "4":
            time_from = input("Tu (yyyy-MM-dd HH:mm): ").strip()
            time_to = input("Den (yyyy-MM-dd HH:mm): ").strip()
            parking.list_in_range(time_from, time_to)
        elif choice == "5":
            print("So luot vao:", parking.count_entries_by_day(input("Ngay (yyyy-MM-dd): ").strip()))
        elif choice == "6":
            parking.list_parked_vehicles()
        elif choice == "7":
            parking.longest_stay(input("Ngay (yyyy-MM-dd): ").strip())
        elif choice == "0":
            break


if __name__ == "__main__":
    main()
