class Solution:
    def moveZeroes(self, values: list[int]) -> None:
        zeros = 0
        for i, value in enumerate(values):
            if value == 0:
                zeros += 1
            elif zeros:
                values[i - zeros] = value
                values[i] = 0
