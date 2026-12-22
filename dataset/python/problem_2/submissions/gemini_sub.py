from dataclasses import dataclass
from datetime import datetime


@dataclass
class Visit:
    time_in: str
    time_out: str = None


class ParkingLot:
    def __init__(self):
        self._records = {}

    # a) Thêm xe vào lần đầu; nếu xe đã có thì chỉ thêm lượt vào mới
    def vehicle_in(self, plate, time_in):
        if plate in self._records:
            self._records[plate].append(Visit(time_in, None))
            print(f"Da them luot vao moi cho xe {plate} luc {time_in}.")
        else:
            self._records[plate] = [Visit(time_in, None)]
            print(f"Da them xe moi {plate} vao luc {time_in}.")

    # a) Ghi nhận giờ ra cho lượt vào gần nhất của xe
    def vehicle_out(self, plate, time_out):
        records = self._records.get(plate)
        if records is None:
            print(f"Khong tim thay xe co bien so {plate}.")
            return

        target = None
        for visit in reversed(records):
            if visit.time_out is None:
                target = visit
                break

        if target is None:
            print(f"Xe {plate} khong co luot nao dang mo trong bai.")
            return

        target.time_out = time_out
        print(f"Da ghi nhan xe {plate} ra luc {time_out}.")

    # b) Xóa thông tin xe khỏi cấu trúc dữ liệu
    def remove_vehicle(self, plate):
        if plate in self._records:
            del self._records[plate]
            print(f"Da xoa thong tin xe {plate}.")
        else:
            print(f"Khong tim thay xe co bien so {plate}.")

    # c) Liệt kê các xe vào bãi trong khoảng thời gian [time_from, time_to]
    def list_in_range(self, time_from, time_to):
        if time_from > time_to:
            print("Khoang thoi gian khong hop le.")
            return

        rows = []
        for plate, records in self._records.items():
            for visit in records:
                if time_from <= visit.time_in <= time_to:
                    rows.append((visit.time_in, plate, visit))

        rows.sort(key=lambda row: (row[0], row[1]))
        if not rows:
            print("Khong co luot xe nao vao bai trong khoang thoi gian nay.")
            return

        for _, plate, visit in rows:
            out_text = "Chua ra" if visit.time_out is None else visit.time_out
            print(f"Bien so: {plate} | Vao: {visit.time_in} | Ra: {out_text}")

    # d) Thống kê số lượt xe vào trong một ngày
    def count_entries_by_day(self, day):
        if not day:
            return 0

        total = 0
        for records in self._records.values():
            for visit in records:
                if visit.time_in[: len(day)] == day:
                    total += 1
        return total

    # e) Liệt kê các xe hiện còn trong bãi
    def list_parked_vehicles(self):
        rows = []
        for plate, records in self._records.items():
            for visit in records:
                if visit.time_out is None:
                    rows.append((visit.time_in, plate))

        if not rows:
            print("Khong co xe nao dang trong bai.")
            return

        rows.sort()
        for time_in, plate in rows:
            print(f"Bien so: {plate} | Vao: {time_in} | Chua ra")

    # f) Xe có lượt ở lại bãi lâu nhất trong một ngày
    def longest_stay(self, day):
        if not day:
            print("Ngay khong hop le.")
            return

        best_plate = None
        best_minutes = -1

        for plate, records in self._records.items():
            for visit in records:
                if visit.time_out is None:
                    continue
                if visit.time_in[: len(day)] != day:
                    continue

                minutes = self._minutes_between(visit.time_in, visit.time_out)
                if minutes > best_minutes:
                    best_minutes = minutes
                    best_plate = plate

        if best_plate is None:
            print(f"Khong co luot xe nao trong ngay {day}.")
        else:
            print(
                f"Xe o lau nhat trong ngay {day}: {best_plate} - {best_minutes} phut"
            )

    @staticmethod
    def _minutes_between(start_text, end_text):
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
