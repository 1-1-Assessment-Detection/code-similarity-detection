class Solution(object):
    def moveZeroes(self, nums):
        write = 0
        for i, value in enumerate(nums):
            if value != 0:
                nums[write], nums[i] = value, nums[write]
                write += 1
