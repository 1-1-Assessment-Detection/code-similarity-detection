import sys
from collections import defaultdict


# DFS de quy duoi dang generator: moi lan yield la mot dinh duoc tham.
def walk_graph(graph, vertex, visited):
    visited.add(vertex)
    yield vertex
    for neighbor in graph[vertex]:
        if neighbor not in visited:
            yield from walk_graph(graph, neighbor, visited)


def main():
    tokens = sys.stdin.read().split()
    if len(tokens) < 2:
        return

    vertex_count = int(tokens[0])
    edge_count = int(tokens[1])
    if vertex_count <= 0:
        return

    graph = defaultdict(list)
    position = 2
    for _ in range(edge_count):
        if position + 1 >= len(tokens):
            return
        u = int(tokens[position])
        v = int(tokens[position + 1])
        graph[u].append(v)
        graph[v].append(u)
        position += 2

    if position >= len(tokens):
        return
    start = int(tokens[position])

    visited = set()
    order = list(walk_graph(graph, start, visited))
    print("Thu tu DFS:", " ".join(str(vertex) for vertex in order))


if __name__ == "__main__":
    main()
