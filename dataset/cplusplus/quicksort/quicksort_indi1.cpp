#include <iostream>
#include <vector>
#include <utility>
using namespace std;

// Lomuto: chon pivot la phan tu cuoi cua doan [left, right].
int partitionLomuto(vector<int>& data, int left, int right) {
    int pivot = data[right];
    int boundary = left;
    for (int scan = left; scan < right; ++scan) {
        if (data[scan] <= pivot) {
            swap(data[scan], data[boundary]);
            ++boundary;
        }
    }
    swap(data[boundary], data[right]);
    return boundary;
}

void quickSortLomuto(vector<int>& data, int left, int right) {
    if (left >= right) {
        return;
    }
    int pivotIndex = partitionLomuto(data, left, right);
    quickSortLomuto(data, left, pivotIndex - 1);
    quickSortLomuto(data, pivotIndex + 1, right);
}

int main() {
    int n;
    if (!(cin >> n) || n < 0) {
        return 0;
    }
    vector<int> data(n);
    for (int i = 0; i < n; ++i) {
        cin >> data[i];
    }
    quickSortLomuto(data, 0, n - 1);
    cout << "Mang sau khi sap xep:\n";
    for (int i = 0; i < n; ++i) {
        if (i > 0) {
            cout << ' ';
        }
        cout << data[i];
    }
    cout << '\n';
    return 0;
}
