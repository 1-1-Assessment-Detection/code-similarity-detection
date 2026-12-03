class Solution:
    def countPrimes(self, n: int) -> int:
        if n < 3:
            return 0
        if n == 3:
            return 1
        if n <= 5:
            return 2

        table = bytearray([1]) * n
        bound = int(n ** 0.5)
        k = 5
        while k <= bound:
            k2 = k + 2
            if k2 <= bound and table[k2]:
                m = k2 * k2
                while m < n:
                    table[m] = 0
                    m += 2 * k2
            if table[k]:
                m = k * k
                while m < n:
                    table[m] = 0
                    m += 2 * k
            k += 6

        res = 2
        cur = 5
        while cur < n:
            if table[cur]:
                res += 1
            if cur + 2 < n and table[cur + 2]:
                res += 1
            cur += 6
        return res
