#include <algorithm>
#include <utility>
#include <vector>
using namespace std;

class Solution {
public:
    vector<int> twoSum(vector<int>& nums, int target) {
        int n = static_cast<int>(nums.size());
        vector<pair<int, int>> entries;
        entries.reserve(n);
        for (int i = 0; i < n; ++i) {
            entries.emplace_back(nums[i], i);
        }

        sort(entries.begin(), entries.end());

        int left = 0;
        int right = n - 1;
        while (left < right) {
            long long sum = 1LL * entries[left].first + entries[right].first;
            if (sum == target) {
                return {entries[left].second, entries[right].second};
            }
            if (sum < target) {
                ++left;
            } else {
                --right;
            }
        }
        return {};
    }
};
