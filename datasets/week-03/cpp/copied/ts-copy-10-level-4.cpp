#include <unordered_map>
#include <vector>
using namespace std;

class Solution {
private:
    unordered_map<int, int> buildIndexTable(const vector<int>& values) const {
        unordered_map<int, int> lookup;
        lookup.reserve(values.size());
        for (size_t i = 0; i < values.size(); ++i) {
            lookup.insert_or_assign(values[i], static_cast<int>(i));
        }
        return lookup;
    }

    vector<int> findDistinctPair(const vector<int>& values, const unordered_map<int, int>& lookup, int goal) const {
        vector<int> answer;
        for (size_t i = 0; i < values.size(); ++i) {
            const int currentIndex = static_cast<int>(i);
            const auto found = lookup.find(goal - values[i]);
            if (found != lookup.end() && found->second != currentIndex) {
                answer.push_back(currentIndex);
                answer.push_back(found->second);
                break;
            }
        }
        return answer;
    }

public:
    vector<int> twoSum(vector<int>& nums, int target) {
        const unordered_map<int, int> table = buildIndexTable(nums);
        return findDistinctPair(nums, table, target);
    }
};
