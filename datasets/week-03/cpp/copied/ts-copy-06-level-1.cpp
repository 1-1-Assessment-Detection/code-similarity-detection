#include <unordered_map>
#include <vector>
using namespace std;

// Tim cap chi so co tong bang target bang bang bam mot luot
class Solution
{
public:
    vector<int> twoSum(vector<int>& nums, int target)
    {
        unordered_map<int, int> seen;

        for (int i = 0; i < static_cast<int>(nums.size()); ++i)
        {
            int need = target - nums[i];
            auto it = seen.find(need);

            // Neu da gap phan bu truoc do thi tra ve ngay
            if (it != seen.end()) { return {it->second, i}; }

            seen[nums[i]] = i;
        }

        return {};
    }
};
