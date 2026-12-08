#include <cstdint>
#include <vector>
using namespace std;

// Dem so nguyen to nho hon n bang sang so le
class Solution
{
public:
    int countPrimes(int n)
    {
        // Khong co so nguyen to nao nho hon 2
        if (n <= 2) { return 0; }

        int oddCount = n / 2;
        vector<uint8_t> isPrime(oddCount, 1);

        // Duyet cac so le tu 3 den can bac hai cua n
        for (long long p = 3; p * p < n; p += 2)
        {
            if (isPrime[p / 2])
            {
                for (long long m = p * p; m < n; m += 2 * p)
                {
                    isPrime[m / 2] = 0;
                }
            }
        }

        int total = 1; // Tinh san so 2
        for (int idx = 1; idx < oddCount; ++idx)
        {
            total += isPrime[idx];
        }

        return total;
    }
};
