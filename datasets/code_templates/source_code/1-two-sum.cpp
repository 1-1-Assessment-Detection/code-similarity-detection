#include <vector>
#include <unordered_map>
using namespace std;

class Solution {
public:
    vector<int> twoSum(vector<int>& nums, int target) {
        unordered_map<int, int> indexByValue;

        for (int i = 0; i < static_cast<int>(nums.size()); ++i) {
            int complement = target - nums[i];
            auto match = indexByValue.find(complement);

            if (match != indexByValue.end()) {
                return {match->second, i};
            }

            indexByValue[nums[i]] = i;
        }

        return {};
    }
};