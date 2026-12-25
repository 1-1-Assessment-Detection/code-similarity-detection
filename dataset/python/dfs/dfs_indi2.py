# state: 0 = chua tham, 1 = dang xu ly, 2 = da xu ly xong.
def explore_with_matrix(matrix, start):
    size = len(matrix)
    state = [0] * size
    order = []
    stack = [(start, 0)]
    state[start] = 1
    order.append(start)

    while stack:
        vertex, next_neighbor = stack[-1]
        if next_neighbor >= size:
            state[vertex] = 2
            stack.pop()
            continue

        stack[-1] = (vertex, next_neighbor + 1)
        if matrix[vertex][next_neighbor] == 1 and state[next_neighbor] == 0:
            state[next_neighbor] = 1
            order.append(next_neighbor)
            stack.append((next_neighbor, 0))

    return order


def main():
    try:
        first_line = input().strip()
    except EOFError:
        return
    if not first_line:
        return

    size = int(first_line)
    if size <= 0:
        return

    try:
        start = int(input().strip())
    except (EOFError, ValueError):
        return
    if start < 0 or start >= size:
        return

    matrix = []
    for _ in range(size):
        row = []
        while len(row) < size:
            try:
                line = input()
            except EOFError:
                break
            if not line:
                break
            row.extend(int(value) for value in line.split())
        if len(row) < size:
            return
        matrix.append(row[:size])

    order = explore_with_matrix(matrix, start)
    print("Thu tu duyet:")
    for vertex in order:
        print(vertex)


if __name__ == "__main__":
    main()
