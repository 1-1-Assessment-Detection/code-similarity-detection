#include <vector>
using namespace std;

class Solution {
public:
    vector<int> twoSum(vector<int>& nums, int target) {
        int count = static_cast<int>(nums.size());
        for (int first = 0; first < count; ++first) {
            for (int second = first + 1; second < count; ++second) {
                if (1LL * nums[first] + nums[second] == target) {
                    return {first, second};
                }
            }
        }
        return {};
    }
};
