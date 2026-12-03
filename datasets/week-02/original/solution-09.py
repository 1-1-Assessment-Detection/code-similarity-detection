class Solution:
    def countPrimes(self, n: int) -> int:
        if n <= 2:
            return 0

        marked = bytearray(n)
        composite_cnt = 0
        for num in range(4, n, 2):
            marked[num] = 1
            composite_cnt += 1

        p = 3
        while p * p < n:
            if not marked[p]:
                for mult in range(p * p, n, 2 * p):
                    if not marked[mult]:
                        marked[mult] = 1
                        composite_cnt += 1
            p += 2

        return (n - 2) - composite_cnt
