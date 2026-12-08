#include <unordered_map>
#include <vector>
using namespace std;

// Tim 2 chi so co tong bang target, dung bang bam 1 luot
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

            // Co san so con thieu trong map thi tra ve luon
            if (it != seen.end()) { return {it->second, i}; }

            seen[nums[i]] = i;
        }

        return {};
    }
};
