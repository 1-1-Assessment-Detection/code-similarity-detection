#include <cstdint>
#include <vector>
using namespace std;

class Solution {
private:
    void markMultiples(int current, int limit, const vector<int>& foundPrimes, vector<uint8_t>& marked) {
        size_t idx = 0;
        while (idx < foundPrimes.size()) {
            int factor = foundPrimes[idx];
            if (1LL * current * factor >= limit) {
                break;
            }
            marked[current * factor] = 1;
            if (current % factor == 0) {
                break;
            }
            ++idx;
        }
    }

public:
    int countPrimes(int n) {
        if (n > 2) {
            vector<uint8_t> marked(n, 0);
            vector<int> foundPrimes;
            foundPrimes.reserve(n / 10 + 16);

            int value = 2;
            while (value < n) {
                if (marked[value] == 0) {
                    foundPrimes.push_back(value);
                }
                markMultiples(value, n, foundPrimes, marked);
                ++value;
            }

            return static_cast<int>(foundPrimes.size());
        }
        return 0;
    }
};
