#include <vector>
using namespace std;

class Solution {
public:
    vector<int> twoSum(vector<int>& nums, int target) {
        int total = static_cast<int>(nums.size());
        int left = 0;
        while (left < total) {
            int right = total - 1;
            while (right > left) {
                if (1LL * nums[left] + nums[right] == target) {
                    return {left, right};
                }
                --right;
            }
            ++left;
        }
        return {};
    }
};
