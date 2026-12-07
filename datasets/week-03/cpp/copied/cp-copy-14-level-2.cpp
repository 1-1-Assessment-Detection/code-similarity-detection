#include <cstdint>
#include <vector>
using namespace std;

class Solution {
public:
    int countPrimes(int limit) {
        if (limit <= 2) {
            return 0;
        }

        int halfLimit = limit / 2;
        vector<uint8_t> oddFlags(halfLimit, 1);

        for (long long cand = 3; cand * cand < limit; cand += 2) {
            if (oddFlags[cand / 2]) {
                for (long long multiple = cand * cand; multiple < limit; multiple += 2 * cand) {
                    oddFlags[multiple / 2] = 0;
                }
            }
        }

        int primeTotal = 1;
        for (int slot = 1; slot < halfLimit; ++slot) {
            primeTotal += oddFlags[slot];
        }
        return primeTotal;
    }
};
