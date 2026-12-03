class Solution(object):
    def twoSum(self, nums, target):
        index_by_value = {}

        for index, value in enumerate(nums):
            complement = target - value
            if complement in index_by_value:
                return [index_by_value[complement], index]
            index_by_value[value] = index

        return []
