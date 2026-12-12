class Solution:
    def moveZeroes(self, nums: list[int]) -> None: self._compact(nums)

    def _compact(self, nums):
        write = 0
        for i, value in enumerate(nums):
            if value:
                nums[write], nums[i] = value, nums[write]
                write += 1
