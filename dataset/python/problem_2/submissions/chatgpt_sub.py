from datetime import datetime


class _Visit:
    __slots__ = ("time_in", "time_out")

    def __init__(self, time_in, time_out=None):
        self.time_in = time_in
        self.time_out = time_out


# Một nút của cây AVL, khóa là biển số xe (8 ký tự).
class _Node:
    __slots__ = ("plate", "visits", "open_visit", "left", "right", "height")

    def __init__(self, plate):
        self.plate = plate
        self.visits = []
        self.open_visit = None
        self.left = None
        self.right = None
        self.height = 1


class ParkingLot:
    def __init__(self):
        self._root = None

    # a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào mới
    def vehicle_in(self, plate, time_in):
        if len(plate) != 8:
            print("Bien so phai co dung 8 ky tu!")
            return

        node = self._find(self._root, plate)
        if node is None:
            self._root = self._insert(self._root, plate)
            node = self._find(self._root, plate)

        node.visits.append(_Visit(time_in))
        node.open_visit = len(node.visits) - 1

    # a) Ghi nhận giờ ra cho lượt vào đang mở
    def vehicle_out(self, plate, time_out):
        node = self._find(self._root, plate)
        if node is None or node.open_visit is None:
            print("Khong tim thay luot xe dang mo.")
            return

        node.visits[node.open_visit].time_out = time_out
        node.open_visit = None

    # b) Xóa toàn bộ thông tin của xe khỏi hệ thống
    def remove_vehicle(self, plate):
        self._root = self._erase(self._root, plate)

    # c) Liệt kê các xe vào bãi trong khoảng [time_from, time_to]
    def list_in_range(self, time_from, time_to):
        if time_from > time_to:
            return

        matches = []
        self._fill_range(self._root, time_from, time_to, matches)
        matches.sort(key=lambda item: (item[0], item[1]))

        for time_in, plate, time_out in matches:
            status = "Chua ra" if time_out is None else time_out
            print(f"{plate} | {time_in} | {status}")

    # d) Số lượt xe vào trong một ngày
    def count_entries_by_day(self, day):
        return self._count_day(self._root, day)

    # e) Liệt kê các xe hiện còn trong bãi
    def list_parked_vehicles(self):
        parked = []
        self._fill_parked(self._root, parked)
        if not parked:
            print("Khong co xe nao dang trong bai.")
            return

        parked.sort()
        for plate, time_in in parked:
            print(f"{plate} | vao: {time_in} | chua ra")

    # f) Xe có lượt ở lại bãi lâu nhất trong một ngày
    def longest_stay(self, day):
        candidates = []
        self._fill_day(self._root, day, candidates)

        best_plate = None
        best_minutes = -1

        for plate, time_in, time_out in candidates:
            if time_out is None:
                continue
            start = self._parse_time(time_in)
            end = self._parse_time(time_out)
            minutes = int((end - start).total_seconds() // 60)
            if minutes > best_minutes:
                best_minutes = minutes
                best_plate = plate

        if best_plate is None:
            print("Khong co luot xe nao trong ngay nay.")
        else:
            print(f"Bien so: {best_plate} - So phut: {best_minutes}")

    def _height(self, node):
        return node.height if node is not None else 0

    def _update_height(self, node):
        node.height = 1 + max(self._height(node.left), self._height(node.right))

    def _balance_factor(self, node):
        return self._height(node.left) - self._height(node.right)

    def _rotate_left(self, node):
        new_root = node.right
        node.right = new_root.left
        new_root.left = node
        self._update_height(node)
        self._update_height(new_root)
        return new_root

    def _rotate_right(self, node):
        new_root = node.left
        node.left = new_root.right
        new_root.right = node
        self._update_height(node)
        self._update_height(new_root)
        return new_root

    def _rebalance(self, node):
        if node is None:
            return None

        self._update_height(node)
        balance = self._balance_factor(node)

        if balance > 1:
            if self._balance_factor(node.left) < 0:
                node.left = self._rotate_left(node.left)
            return self._rotate_right(node)

        if balance < -1:
            if self._balance_factor(node.right) > 0:
                node.right = self._rotate_right(node.right)
            return self._rotate_left(node)

        return node

    def _find(self, node, plate):
        if node is None:
            return None
        if plate < node.plate:
            return self._find(node.left, plate)
        if plate > node.plate:
            return self._find(node.right, plate)
        return node

    def _insert(self, node, plate):
        if node is None:
            return _Node(plate)

        if plate < node.plate:
            node.left = self._insert(node.left, plate)
        elif plate > node.plate:
            node.right = self._insert(node.right, plate)
        else:
            return node

        return self._rebalance(node)

    def _detach_min(self, node):
        if node.left is None:
            return node.right, node

        node.left, smallest = self._detach_min(node.left)
        return self._rebalance(node), smallest

    def _erase(self, node, plate):
        if node is None:
            return None

        if plate < node.plate:
            node.left = self._erase(node.left, plate)
        elif plate > node.plate:
            node.right = self._erase(node.right, plate)
        else:
            if node.left is None or node.right is None:
                return node.left if node.left is not None else node.right

            right_subtree, successor = self._detach_min(node.right)
            successor.left = node.left
            successor.right = right_subtree
            node = successor

        return self._rebalance(node)

    def _fill_range(self, node, start, end, result):
        if node is None:
            return
        self._fill_range(node.left, start, end, result)
        for visit in node.visits:
            if start <= visit.time_in <= end:
                result.append((visit.time_in, node.plate, visit.time_out))
        self._fill_range(node.right, start, end, result)

    def _fill_parked(self, node, result):
        if node is None:
            return
        self._fill_parked(node.left, result)
        if node.open_visit is not None:
            visit = node.visits[node.open_visit]
            result.append((node.plate, visit.time_in))
        self._fill_parked(node.right, result)

    def _fill_day(self, node, day, result):
        if node is None:
            return
        self._fill_day(node.left, day, result)
        for visit in node.visits:
            if visit.time_in[:10] == day:
                result.append((node.plate, visit.time_in, visit.time_out))
        self._fill_day(node.right, day, result)

    def _count_day(self, node, day):
        if node is None:
            return 0
        count = 0
        for visit in node.visits:
            if visit.time_in[:10] == day:
                count += 1
        return (
            count
            + self._count_day(node.left, day)
            + self._count_day(node.right, day)
        )

    @staticmethod
    def _parse_time(text):
        return datetime.strptime(text, "%Y-%m-%d %H:%M")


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
