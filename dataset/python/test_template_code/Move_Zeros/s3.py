class Solution:
    def moveZeroes(
        self,
        # Danh sách sẽ được sửa tại chỗ.
        nums: list[int]
    ) -> None:
        hole = 0
        for i in range(len(nums)):
            if nums[i] != 0:
                if i > hole:
                    nums[hole] = nums[i]
                    nums[i] = 0
                hole += 1
