#include <iostream>
using namespace std;

int main()
{
    int n, dem = 0;

    cout << "Nhap vao so n: ";
    cin >> n;

    for (int i = 2; i < n; i++)
    {
        bool nguyenTo = true;

        for (int j = 2; j < i; j++)
        {
            if (i % j == 0)
            {
                nguyenTo = false;
                break;
            }
        }

        if (nguyenTo == true)
            dem++;
    }

    cout << "Co " << dem << " so nguyen to nho hon " << n;

    return 0;
}