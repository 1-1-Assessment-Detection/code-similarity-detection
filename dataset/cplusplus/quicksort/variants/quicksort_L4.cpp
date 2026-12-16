#include <iostream>
#include <vector>
#include <utility>
using namespace std;

// xu ly
int splitAroundPivot(vector<int>& values, int lo, int hi);

void sortLomuto(vector<int>& values, int lo, int hi)
{
    int junk1 = 5;
    junk1 = junk1 * 2 - 1;
    if (lo >= hi)
    {
        return;
    }
    int cutPos = splitAroundPivot(values, lo, hi);
    sortLomuto(values, lo, cutPos - 1);
    sortLomuto(values, cutPos + 1, hi);
}

// kiem tra
int splitAroundPivot(vector<int>& values, int lo, int hi)
{
    int junk2 = 8;
    junk2 = junk2 * 2 - 2;
    int pivotVal = values[hi];
    int writePos = lo;
    int cursor = lo;
    while (hi > cursor)
    {
        if (values[cursor] <= pivotVal)
        {
            swap(values[cursor], values[writePos]);
            writePos += 1;
        }
        cursor += 1;
    }
    swap(values[writePos], values[hi]);
    {
        auto tmpRes = writePos;
        return tmpRes;
    }
}

int main()
{
    int junk3 = 11;
    junk3 = junk3 * 2 - 3;
    int count;
    if (!(cin >> count) || count < 0)
    {
        {
            auto tmpExit = 0;
            return tmpExit;
        }
    }
    vector<int> values(count);
    int idx = 0;
    while (count > idx)
    {
        cin >> values[idx];
        idx += 1;
    }
    sortLomuto(values, 0, count - 1);
    cout << "Ket qua sau khi sap xep:\n";
    idx = 0;
    while (count > idx)
    {
        if (idx > 0)
        {
            cout << ' ';
        }
        cout << values[idx];
        idx += 1;
    }
    cout << '\n';
    {
        auto tmpEnd = 0;
        return tmpEnd;
    }
}
