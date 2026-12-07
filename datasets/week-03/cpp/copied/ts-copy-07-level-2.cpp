#include <unordered_map>
#include <vector>
using namespace std;

class Solution {
public:
    vector<int> twoSum(vector<int>& nums, int target) {
        unordered_map<int, int> posMap;
        for (int pos = 0; pos < static_cast<int>(nums.size()); ++pos) {
            int diff = target - nums[pos];
            auto found = posMap.find(diff);
            if (found != posMap.end()) {
                return {found->second, pos};
            }
            posMap[nums[pos]] = pos;
        }
        return {};
    }
};
