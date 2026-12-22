import sys


# QuickSort ba nhanh, pivot lay o dau mang.
def three_way_quick_sort(values):
    if len(values) <= 1:
        return values[:]

    pivot = values[0]
    smaller = [item for item in values if item < pivot]
    equal = [item for item in values if item == pivot]
    larger = [item for item in values if item > pivot]

    return (
        three_way_quick_sort(smaller)
        + equal
        + three_way_quick_sort(larger)
    )


# Doc so luong phan tu va day so tu stdin.
def main():
    tokens = sys.stdin.read().split()
    if not tokens:
        return

    count = int(tokens[0])
    if count < 0:
        return

    numbers = [int(token) for token in tokens[1 : count + 1]]
    if len(numbers) != count:
        return

    ordered = three_way_quick_sort(numbers)
    print("Mang sau khi sap xep:")
    print(" ".join(str(number) for number in ordered))


if __name__ == "__main__":
    main()
