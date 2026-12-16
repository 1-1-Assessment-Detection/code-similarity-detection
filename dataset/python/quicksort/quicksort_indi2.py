# QuickSort khong de quy: stack luu doan (lo, hi), phan hoach tai cho.
def partition_in_place(values, left, right):
    pivot = values[right]
    boundary = left - 1
    cursor = left

    while cursor < right:
        if values[cursor] <= pivot:
            boundary += 1
            values[boundary], values[cursor] = values[cursor], values[boundary]
        cursor += 1

    values[boundary + 1], values[right] = values[right], values[boundary + 1]
    return boundary + 1


def iterative_quick_sort(values):
    if len(values) < 2:
        return values

    stack = [(0, len(values) - 1)]
    while stack:
        low, high = stack.pop()
        if low >= high:
            continue

        pivot_index = partition_in_place(values, low, high)
        if low < pivot_index - 1:
            stack.append((low, pivot_index - 1))
        if pivot_index + 1 < high:
            stack.append((pivot_index + 1, high))

    return values


def main():
    try:
        first_line = input().strip()
    except EOFError:
        return
    if not first_line:
        return

    count = int(first_line)
    if count <= 0:
        return

    numbers = []
    while len(numbers) < count:
        try:
            line = input()
        except EOFError:
            break
        numbers.extend(int(token) for token in line.split())

    numbers = numbers[:count]
    iterative_quick_sort(numbers)
    print("Cac so sau khi sap xep:")
    for number in numbers:
        print(number)


if __name__ == "__main__":
    main()
