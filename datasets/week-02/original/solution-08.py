class Solution:
    def countPrimes(self, n: int) -> int:
        if n <= 2:
            return 0
        if n == 3:
            return 1
        if n <= 5:
            return 2

        sieve = bytearray([1]) * n
        limit = int(n ** 0.5)
        for p in range(5, limit + 1, 6):
            if sieve[p]:
                for j in range(p * p, n, 2 * p):
                    sieve[j] = 0
            q = p + 2
            if q <= limit and sieve[q]:
                for j in range(q * q, n, 2 * q):
                    sieve[j] = 0

        cnt = 2
        for x in range(5, n, 6):
            if sieve[x]:
                cnt += 1
            if x + 2 < n and sieve[x + 2]:
                cnt += 1
        return cnt
