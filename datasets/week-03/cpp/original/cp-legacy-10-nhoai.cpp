#include <iostream>
using namespace std;

int main()
{
    int n, ketQua = 0;

    cout << "Nhap vao so n: ";
    cin >> n;

    bool a[100001] = {};

    for (int i = 2; i < n; i++)
    {
        if (a[i] == false)
        {
            ketQua++;

            for (int j = i * 2; j < n; j += i)
            {
                a[j] = true;
            }
        }
    }

    cout << "Co " << ketQua << " so nguyen to nho hon " << n;

    return 0;
}