# Thời gian dùng chuỗi dạng "yyyy-MM-dd HH:mm" (so sánh chuỗi = so sánh thời gian)
class _TreeNode:
    def __init__(self, plate):
        self.plate = plate
        self.visits = []
        self.left = None
        self.right = None


class ParkingLot:
    def __init__(self):
        self.root = None

    # a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào/ra
    def vehicle_in(self, plate, time_in):
        node = self._lookup(self.root, plate)
        if node is None:
            self.root = self._add_node(self.root, plate, [time_in, ""])
        else:
            node.visits.append([time_in, ""])

    # a) Ghi nhận giờ ra cho lượt vào đang mở
    def vehicle_out(self, plate, time_out):
        node = self._lookup(self.root, plate)
        if node is None:
            print("Khong tim thay xe")
            return

        for index in range(len(node.visits) - 1, -1, -1):
            if node.visits[index][1] == "":
                node.visits[index][1] = time_out
                return
        print("Xe khong co trong bai")

    # b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    def remove_vehicle(self, plate):
        self.root = self._delete_node(self.root, plate)

    # c) Liệt kê các xe vào bãi trong khoảng thời gian [time_from, time_to]
    def list_in_range(self, time_from, time_to):
        entries = []
        self._gather_range(self.root, time_from, time_to, entries)
        entries.sort(key=lambda item: (item[0], item[1]))

        for time_in, plate, time_out in entries:
            out_text = "Chua ra" if time_out == "" else time_out
            print(f"Bien so: {plate} - Vao: {time_in} - Ra: {out_text}")

    # d) Thống kê số lượt xe vào trong một ngày
    def count_entries_by_day(self, day):
        return self._count_day_entries(self.root, day)

    # e) Liệt kê các xe hiện còn trong bãi
    def list_parked_vehicles(self):
        parked = []
        self._gather_open(self.root, parked)
        if not parked:
            print("Khong co xe nao dang trong bai")
            return

        for plate, time_in in parked:
            print(f"Bien so: {plate} - Vao: {time_in} - Chua ra")

    # f) Xe có lượt ở lại bãi lâu nhất trong một ngày
    def longest_stay(self, day):
        candidates = []
        self._gather_day(self.root, day, candidates)

        best_plate = None
        best_minutes = -1

        for plate, time_in, time_out in candidates:
            if time_out == "":
                continue
            minutes = self._minutes_of(time_out) - self._minutes_of(time_in)
            if minutes > best_minutes:
                best_minutes = minutes
                best_plate = plate

        if best_plate is None:
            print("Khong co luot xe nao trong ngay nay")
        else:
            print(f"Bien so: {best_plate} - Thoi gian: {best_minutes} phut")

    def _lookup(self, node, plate):
        if node is None:
            return None
        if plate < node.plate:
            return self._lookup(node.left, plate)
        if plate > node.plate:
            return self._lookup(node.right, plate)
        return node

    def _add_node(self, node, plate, visit):
        if node is None:
            node = _TreeNode(plate)
            node.visits.append(visit)
            return node

        if plate < node.plate:
            node.left = self._add_node(node.left, plate, visit)
        elif plate > node.plate:
            node.right = self._add_node(node.right, plate, visit)
        else:
            node.visits.append(visit)
        return node

    def _min_value(self, node):
        current = node
        while current is not None and current.left is not None:
            current = current.left
        return current

    def _delete_node(self, node, plate):
        if node is None:
            return None

        if plate < node.plate:
            node.left = self._delete_node(node.left, plate)
        elif plate > node.plate:
            node.right = self._delete_node(node.right, plate)
        else:
            if node.left is None or node.right is None:
                return node.left if node.left is not None else node.right

            successor = self._min_value(node.right)
            node.plate = successor.plate
            node.visits = successor.visits
            node.right = self._delete_node(node.right, successor.plate)
        return node

    def _gather_range(self, node, start, end, result):
        if node is None:
            return
        self._gather_range(node.left, start, end, result)
        for visit in node.visits:
            if start <= visit[0] <= end:
                result.append((visit[0], node.plate, visit[1]))
        self._gather_range(node.right, start, end, result)

    def _gather_open(self, node, result):
        if node is None:
            return
        self._gather_open(node.left, result)
        for visit in node.visits:
            if visit[1] == "":
                result.append((node.plate, visit[0]))
        self._gather_open(node.right, result)

    def _gather_day(self, node, day, result):
        if node is None:
            return
        self._gather_day(node.left, day, result)
        for visit in node.visits:
            if visit[0][:10] == day:
                result.append((node.plate, visit[0], visit[1]))
        self._gather_day(node.right, day, result)

    def _count_day_entries(self, node, day):
        if node is None:
            return 0
        count = 0
        for visit in node.visits:
            if visit[0][:10] == day:
                count += 1
        return (
            count
            + self._count_day_entries(node.left, day)
            + self._count_day_entries(node.right, day)
        )

    # Tự tách chuỗi "yyyy-MM-dd HH:mm" thành tổng số phút để tính thời gian gửi
    def _minutes_of(self, text):
        date_part, time_part = text.split()
        year, month, day = (int(part) for part in date_part.split("-"))
        hour, minute = (int(part) for part in time_part.split(":"))

        days_before_year = (
            365 * (year - 1)
            + (year - 1) // 4
            - (year - 1) // 100
            + (year - 1) // 400
        )
        month_lengths = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
        total_days = days_before_year + sum(month_lengths[: month - 1]) + day
        if month > 2 and (
            (year % 4 == 0 and year % 100 != 0) or year % 400 == 0
        ):
            total_days += 1

        return total_days * 24 * 60 + hour * 60 + minute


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
