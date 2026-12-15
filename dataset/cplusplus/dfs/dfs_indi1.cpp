#include <iostream>
#include <vector>
using namespace std;

// DFS de quy tren do thi vo huong, dinh duoc danh so tu 0.
void visitDepthFirst(int vertex, const vector<vector<int>>& graph, vector<char>& visited, vector<int>& trace) {
    visited[vertex] = 1;
    trace.push_back(vertex);
    for (int neighbor : graph[vertex]) {
        if (!visited[neighbor]) {
            visitDepthFirst(neighbor, graph, visited, trace);
        }
    }
}

int main() {
    ios::sync_with_stdio(false);
    cin.tie(nullptr);
    int vertexCount = 0;
    int edgeCount = 0;
    if (!(cin >> vertexCount >> edgeCount) || vertexCount <= 0) {
        return 0;
    }
    vector<vector<int>> graph(vertexCount);
    for (int i = 0; i < edgeCount; ++i) {
        int u = 0;
        int v = 0;
        if (!(cin >> u >> v)) {
            return 0;
        }
        graph[u].push_back(v);
        graph[v].push_back(u);
    }
    int start = 0;
    if (!(cin >> start)) {
        return 0;
    }
    vector<char> visited(vertexCount, 0);
    vector<int> trace;
    trace.reserve(vertexCount);
    visitDepthFirst(start, graph, visited, trace);
    cout << "Thu tu DFS: ";
    for (size_t i = 0; i < trace.size(); ++i) {
        if (i > 0) {
            cout << ' ';
        }
        cout << trace[i];
    }
    cout << '\n';
    return 0;
}
