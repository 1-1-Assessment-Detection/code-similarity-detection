#include <algorithm>
#include <utility>
#include <vector>
using namespace std;

class Solution {
private:
    static bool comparePairs(const pair<int, int>& a, const pair<int, int>& b) {
        if (a.first != b.first) {
            return a.first < b.first;
        }
        return a.second < b.second;
    }

public:
    vector<int> twoSum(vector<int>& nums, int target) {
        int size = static_cast<int>(nums.size());
        vector<pair<int, int>> indexed;
        indexed.reserve(size);

        int idx = 0;
        while (idx < size) {
            indexed.push_back({nums[idx], idx});
            ++idx;
        }

        sort(indexed.begin(), indexed.end(), comparePairs);

        for (int lo = 0, hi = size - 1; lo < hi;) {
            long long total = 1LL * indexed[lo].first + indexed[hi].first;
            if (total > target) {
                --hi;
            } else if (total < target) {
                ++lo;
            } else {
                return {indexed[lo].second, indexed[hi].second};
            }
        }
        return {};
    }
};
