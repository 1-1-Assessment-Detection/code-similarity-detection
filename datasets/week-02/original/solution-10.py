from array import array
import math


class Solution:
    def _small_primes(self, limit):
        if limit < 2:
            return []
        tiny = [True] * (limit + 1)
        tiny[0] = tiny[1] = False
        for i in range(2, math.isqrt(limit) + 1):
            if tiny[i]:
                for j in range(i * i, limit + 1, i):
                    tiny[j] = False
        return [i for i in range(2, limit + 1) if tiny[i]]

    def countPrimes(self, n: int) -> int:
        if n <= 2:
            return 0
        root = math.isqrt(n - 1)
        bases = self._small_primes(root)
        buf = array("B", [1]) * n
        buf[0] = 0
        buf[1] = 0
        for p in bases:
            for mult in range(p * p, n, p):
                buf[mult] = 0
        return buf.count(1)
