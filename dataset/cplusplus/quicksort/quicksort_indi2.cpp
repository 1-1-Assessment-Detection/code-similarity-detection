#include <cstdio>
#include <utility>

// Hoare: pivot la phan tu giua, hai con tro quet vao trong.
int hoarePartition(int* values, int first, int last) {
    int pivot = values[(first + last) / 2];
    int i = first - 1;
    int j = last + 1;
    while (true) {
        do {
            i += 1;
        } while (values[i] < pivot);
        do {
            j -= 1;
        } while (values[j] > pivot);
        if (i >= j) {
            return j;
        }
        std::swap(values[i], values[j]);
    }
}

void hoareQuickSort(int* values, int first, int last) {
    if (first < last) {
        int split = hoarePartition(values, first, last);
        hoareQuickSort(values, first, split);
        hoareQuickSort(values, split + 1, last);
    }
}

int main() {
    int count = 0;
    if (std::scanf("%d", &count) != 1 || count <= 0) {
        return 0;
    }
    int* values = new int[count];
    int readCount = 0;
    while (readCount < count) {
        if (std::scanf("%d", &values[readCount]) != 1) {
            delete[] values;
            return 0;
        }
        readCount += 1;
    }
    hoareQuickSort(values, 0, count - 1);
    std::printf("Day da sap xep (Hoare): ");
    for (int k = 0; k < count; k += 1) {
        std::printf("%d", values[k]);
        std::putchar(k + 1 < count ? ' ' : '\n');
    }
    delete[] values;
    return 0;
}
