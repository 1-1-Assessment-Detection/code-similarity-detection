#include <iostream>
#include <map>
#include <set>
#include <stack>
#include <vector>

// DFS khong de quy: dung stack va tap dinh da tham.
std::vector<int> exploreIteratively(int startVertex,
                                    const std::map<int, std::vector<int>>& adjacency) {
    std::vector<int> walk;
    std::set<int> seen;
    std::stack<int> frontier;
    frontier.push(startVertex);

    while (!frontier.empty()) {
        int vertex = frontier.top();
        frontier.pop();
        if (seen.count(vertex) != 0) {
            continue;
        }
        seen.insert(vertex);
        walk.push_back(vertex);

        auto found = adjacency.find(vertex);
        if (found == adjacency.end()) {
            continue;
        }
        const std::vector<int>& neighbours = found->second;
        for (auto it = neighbours.rbegin(); it != neighbours.rend(); ++it) {
            if (seen.count(*it) == 0) {
                frontier.push(*it);
            }
        }
    }
    return walk;
}

int main() {
    std::ios::sync_with_stdio(false);
    std::cin.tie(nullptr);

    int startVertex = 0;
    if (!(std::cin >> startVertex)) {
        return 0;
    }

    std::map<int, std::vector<int>> adjacency;
    int leftVertex = 0;
    int rightVertex = 0;
    while (std::cin >> leftVertex >> rightVertex) {
        adjacency[leftVertex].push_back(rightVertex);
        adjacency[rightVertex].push_back(leftVertex);
    }

    std::vector<int> walk = exploreIteratively(startVertex, adjacency);
    for (int vertex : walk) {
        std::cout << vertex << '\n';
    }
    return 0;
}
