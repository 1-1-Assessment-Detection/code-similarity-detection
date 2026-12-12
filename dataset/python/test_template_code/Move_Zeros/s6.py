class Solution:
    @staticmethod
    def moveZeroes(nums: list[int]) -> None:
        write = 0
        for value in filter(None, nums):
            nums[write] = value
            write += 1
        while write < len(nums):
            nums[write] = 0
            write += 1
