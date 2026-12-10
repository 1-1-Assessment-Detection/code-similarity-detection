#include <unordered_map>
#include <vector>
using namespace std;

class Solution {
public:
    vector<int> twoSum(vector<int>& nums, int target) {
        int n = static_cast<int>(nums.size());
        unordered_map<int, int> lastPos;
        lastPos.reserve(nums.size());

        for (int k = 0; k < n; ++k) {
            lastPos[nums[k]] = k;
        }

        for (int k = 0; k < n; ++k) {
            int partner = target - nums[k];
            auto entry = lastPos.find(partner);
            if (entry != lastPos.end() && entry->second != k) {
                return {k, entry->second};
            }
        }
        return {};
    }
};
