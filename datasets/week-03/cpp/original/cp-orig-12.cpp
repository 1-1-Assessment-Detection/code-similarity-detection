#include <cstdint>
#include <vector>
using namespace std;

class Solution {
public:
    int countPrimes(int n) {
        if (n <= 2) {
            return 0;
        }

        vector<uint8_t> isComposite(n, 0);
        vector<int> primes;
        primes.reserve(n / 10 + 16);

        for (int x = 2; x < n; ++x) {
            if (!isComposite[x]) {
                primes.push_back(x);
            }
            for (int p : primes) {
                if (1LL * x * p >= n) {
                    break;
                }
                isComposite[x * p] = 1;
                if (x % p == 0) {
                    break;
                }
            }
        }

        return static_cast<int>(primes.size());
    }
};
