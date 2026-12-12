class Solution:
    def moveZeroes(
        self,
        nums: list[int],
    ) -> None:
        write = 0
        for value in nums:
            if value:
                nums[write] = value
                write += 1
        for i in range(write, len(nums)):
            nums[i] = 0
