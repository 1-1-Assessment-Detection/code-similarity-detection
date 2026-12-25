"""
Các giả định:
- Biển số gồm đúng 8 ký tự, không phân biệt chữ hoa/thường.
- Giờ ra để trống nghĩa là xe vẫn đang ở trong bãi.
- Các lượt gửi của cùng một xe không được chồng lên nhau về thời gian.
- Danh sách lượt của mỗi xe luôn được giữ theo thứ tự tăng dần của time_in.
"""

from datetime import datetime


class _Visit:
    __slots__ = ("time_in", "time_out")

    def __init__(self, time_in, time_out=None):
        self.time_in = time_in
        self.time_out = time_out


class ParkingLot:
    def __init__(self):
        self._vehicles = {}

    def normalize(self, plate):
        return plate.upper()

    # a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào/ra
    def vehicle_in(self, plate, time_in):
        key = self.normalize(plate)
        if len(key) != 8:
            print("Bien so phai co dung 8 ky tu!")
            return
        if not self._is_valid_time(time_in):
            print("Thoi gian khong dung dinh dang yyyy-MM-dd HH:mm!")
            return

        visits = self._vehicles.get(key)
        is_new = visits is None
        if is_new:
            visits = []

        if self._has_overlap(visits, time_in):
            print("Thoi gian bi trung voi mot luot gui khac cua xe!")
            return

        position = 0
        while position < len(visits) and visits[position].time_in < time_in:
            position += 1
        visits.insert(position, _Visit(time_in))

        if is_new:
            self._vehicles[key] = visits
        print("Da them xe moi." if is_new else "Da them luot gui cho xe.")

    # a) Ghi nhận giờ ra cho lượt vào gần nhất của xe
    def vehicle_out(self, plate, time_out):
        key = self.normalize(plate)
        if not self._is_valid_time(time_out):
            print("Thoi gian khong dung dinh dang yyyy-MM-dd HH:mm!")
            return

        visits = self._vehicles.get(key)
        if not visits:
            print("Xe khong co trong bai, khong the ghi gio ra!")
            return

        target = None
        for visit in reversed(visits):
            if visit.time_out is None:
                target = visit
                break

        if target is None:
            print("Xe khong co trong bai, khong the ghi gio ra!")
            return
        if time_out < target.time_in:
            print("Gio ra phai sau gio vao!")
            return

        target.time_out = time_out
        print("Da ghi nhan gio ra.")

    # b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    def remove_vehicle(self, plate):
        key = self.normalize(plate)
        if key in self._vehicles:
            del self._vehicles[key]
            print("Da xoa xe.")
        else:
            print("Khong tim thay xe!")

    # c) Liệt kê các xe vào bãi trong khoảng thời gian [time_from, time_to]
    def list_in_range(self, time_from, time_to):
        if (
            not self._is_valid_time(time_from)
            or not self._is_valid_time(time_to)
            or time_from > time_to
        ):
            print("Khoang thoi gian khong hop le!")
            return

        entries = []
        for plate, visits in self._vehicles.items():
            for visit in visits:
                if time_from <= visit.time_in <= time_to:
                    entries.append((visit.time_in, plate, visit))

        entries.sort(key=lambda item: (item[0], item[1]))
        if not entries:
            print("Khong co xe nao vao trong khoang thoi gian nay.")
            return

        for _, plate, visit in entries:
            out_text = "(chua ra)" if visit.time_out is None else visit.time_out
            print(f"{plate} | vao: {visit.time_in} | ra: {out_text}")
        print(f"Tong so luot vao: {len(entries)}")

    # d) Thống kê số lượt xe vào trong một ngày
    def count_entries_by_day(self, day):
        start = day + " 00:00"
        end = day + " 23:59"
        if not self._is_valid_time(start) or not self._is_valid_time(end):
            print("Ngay khong hop le!")
            return 0

        count = 0
        for visits in self._vehicles.values():
            for visit in visits:
                if start <= visit.time_in <= end:
                    count += 1
        return count

    # e) Liệt kê các xe hiện còn trong bãi
    def list_parked_vehicles(self):
        found = False
        for plate in sorted(self._vehicles):
            for visit in self._vehicles[plate]:
                if visit.time_out is None:
                    print(f"{plate} | vao: {visit.time_in} | chua ra")
                    found = True
        if not found:
            print("Khong co xe nao dang trong bai.")

    # f) Xe có lượt ở lại bãi lâu nhất trong một ngày
    def longest_stay(self, day):
        start_day = day + " 00:00"
        end_day = day + " 23:59"
        if not self._is_valid_time(start_day):
            print("Ngay khong hop le!")
            return

        best_plate = None
        best_minutes = -1

        for plate in sorted(self._vehicles):
            for visit in self._vehicles[plate]:
                if visit.time_out is None:
                    continue
                if not (start_day <= visit.time_in <= end_day):
                    continue

                start = datetime.strptime(visit.time_in, "%Y-%m-%d %H:%M")
                end = datetime.strptime(visit.time_out, "%Y-%m-%d %H:%M")
                minutes = int((end - start).total_seconds() // 60)
                if minutes > best_minutes:
                    best_minutes = minutes
                    best_plate = plate

        if best_plate is None:
            print("Khong co luot xe nao trong ngay nay.")
        else:
            print(f"Xe o lau nhat: {best_plate} ({best_minutes} phut)")

    def _is_valid_time(self, text):
        if not isinstance(text, str) or len(text) != 16:
            return False
        try:
            parsed = datetime.strptime(text, "%Y-%m-%d %H:%M")
        except ValueError:
            return False
        return parsed.strftime("%Y-%m-%d %H:%M") == text

    def _has_overlap(self, visits, time_in):
        for visit in visits:
            if (
                visit.time_out is None
                or time_in < visit.time_out
                or time_in == visit.time_in
            ):
                return True
        return False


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
