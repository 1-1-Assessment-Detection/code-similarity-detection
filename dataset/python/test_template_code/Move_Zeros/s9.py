def moveZeroes(self, nums: list[int]) -> None:
    write = 0
    for i, value in enumerate(nums):
        if value:
            nums[write], nums[i] = value, nums[write]
            write += 1
