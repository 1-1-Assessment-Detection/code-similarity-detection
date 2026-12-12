class Solution:
    ZERO = 0

    def moveZeroes(self, nums: list[int]) -> None:
        write = 0
        for value in nums:
            if value != self.ZERO:
                nums[write] = value
                write += 1
        for i in range(write, len(nums)):
            nums[i] = self.ZERO
