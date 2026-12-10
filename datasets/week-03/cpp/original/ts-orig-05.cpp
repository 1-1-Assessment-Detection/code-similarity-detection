#include <map>
#include <vector>
using namespace std;

class Solution {
private:
    int lookupComplement(const map<int, int>& orderedIndex, int needed) const {
        auto iter = orderedIndex.find(needed);
        return iter == orderedIndex.end() ? -1 : iter->second;
    }

public:
    vector<int> twoSum(vector<int>& nums, int target) {
        map<int, int> orderedIndex;
        for (int idx = static_cast<int>(nums.size()) - 1; idx >= 0; --idx) {
            int matchIdx = lookupComplement(orderedIndex, target - nums[idx]);
            if (matchIdx != -1) {
                return {idx, matchIdx};
            }
            orderedIndex[nums[idx]] = idx;
        }
        return {};
    }
};
