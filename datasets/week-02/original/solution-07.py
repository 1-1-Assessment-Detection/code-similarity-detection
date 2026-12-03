class Solution:
    def _mark(self, flags, p, n):
        for multiple in range(p * p, n, p):
            flags[multiple] = 0

    def countPrimes(self, n: int) -> int:
        if n <= 2:
            return 0
        flags = bytearray([1]) * n
        flags[0] = 0
        flags[1] = 0
        limit = int(n ** 0.5)
        for p in range(2, limit + 1):
            if flags[p]:
                self._mark(flags, p, n)
        ans = 0
        for x in flags:
            ans += x
        return ans
