import math


class Solution:
    def _collect_seed_primes(self, upper: int) -> list:
        if upper < 2:
            return []
        mark = bytearray(b"\x01") * (upper + 1)
        mark[0] = 0
        mark[1] = 0
        for factor in range(2, math.isqrt(upper) + 1):
            if mark[factor]:
                start = factor * factor
                mark[start : upper + 1 : factor] = bytearray((upper - start) // factor + 1)
        return [val for val in range(2, upper + 1) if mark[val]]

    def countPrimes(self, n: int) -> int:
        if n <= 2:
            return 0
        seed_limit = math.isqrt(n - 1)
        seed_primes = self._collect_seed_primes(seed_limit)
        flags = bytearray(b"\x01") * n
        flags[0] = 0
        flags[1] = 0
        for factor in seed_primes:
            start = factor * factor
            flags[start:n:factor] = bytearray((n - 1 - start) // factor + 1)
        return flags.count(1)
