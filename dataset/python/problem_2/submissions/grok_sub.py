from bisect import bisect_left
from datetime import datetime


class ParkingLot:
    def __init__(self):
        self._plates = []
        self._visits = {}

    # a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào mới
    def vehicle_in(self, plate, time_in):
        index = bisect_left(self._plates, plate)
        if index == len(self._plates) or self._plates[index] != plate:
            self._plates.insert(index, plate)
            self._visits[plate] = []

        visits = self._visits[plate]
        position = len(visits)
        for current_index, (existing_in, _) in enumerate(visits):
            if time_in < existing_in:
                position = current_index
                break
        visits.insert(position, (time_in, None))

    # a) Ghi nhận giờ ra cho lượt vào gần nhất của xe
    def vehicle_out(self, plate, time_out):
        index = self._find_index(plate)
        if index == -1:
            print(f"Khong tim thay xe {plate}.")
            return

        visits = self._visits[plate]
        for position in range(len(visits) - 1, -1, -1):
            time_in, current_out = visits[position]
            if current_out is None:
                visits[position] = (time_in, time_out)
                return
        print(f"Xe {plate} khong co luot dang mo.")

    # b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    def remove_vehicle(self, plate):
        index = self._find_index(plate)
        if index == -1:
            print(f"Khong tim thay xe {plate}.")
            return

        del self._plates[index]
        del self._visits[plate]

    # c) Liệt kê các xe vào bãi trong khoảng thời gian [time_from, time_to]
    def list_in_range(self, time_from, time_to):
        for plate in self._plates:
            rows = []
            for time_in, time_out in self._visits[plate]:
                if time_from <= time_in <= time_to:
                    rows.append((time_in, time_out))
            if not rows:
                continue

            rows.sort(key=lambda item: item[0])
            print(f"Bien so: {plate}")
            for time_in, time_out in rows:
                out_text = "Chua ra" if time_out is None else time_out
                print(f"  Vao: {time_in} - Ra: {out_text}")

    # d) Thống kê số lượt xe vào trong một ngày
    def count_entries_by_day(self, day):
        total = 0
        for visits in self._visits.values():
            for time_in, _ in visits:
                if len(time_in) >= 10 and time_in[:10] == day:
                    total += 1
        return total

    # e) Liệt kê các xe hiện còn trong bãi
    def list_parked_vehicles(self):
        found = False
        for plate in self._plates:
            for time_in, time_out in self._visits[plate]:
                if time_out is None:
                    print(f"Bien so: {plate} - Vao: {time_in}")
                    found = True
        if not found:
            print("Khong co xe nao dang trong bai.")

    # f) Xe có lượt ở lại bãi lâu nhất trong một ngày
    def longest_stay(self, day):
        best_plate = None
        best_minutes = -1

        for plate in self._plates:
            for time_in, time_out in self._visits[plate]:
                if time_out is None:
                    continue
                if len(time_in) < 10 or time_in[:10] != day:
                    continue

                minutes = self._duration_minutes(time_in, time_out)
                if minutes > best_minutes:
                    best_minutes = minutes
                    best_plate = plate

        if best_plate is None:
            print(f"Khong co luot xe nao trong ngay {day}.")
        else:
            print(f"Xe o lau nhat: {best_plate} ({best_minutes} phut)")

    def _find_index(self, plate):
        index = bisect_left(self._plates, plate)
        if index < len(self._plates) and self._plates[index] == plate:
            return index
        return -1

    @staticmethod
    def _duration_minutes(start_text, end_text):
        start = datetime.strptime(start_text, "%Y-%m-%d %H:%M")
        end = datetime.strptime(end_text, "%Y-%m-%d %H:%M")
        return int((end - start).total_seconds() // 60)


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
