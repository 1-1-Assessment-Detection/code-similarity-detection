class Solution:
    def _sieve_step(self, seen, step, n):
        added = 0
        for pos in range(step * step, n, 2 * step):
            if not seen[pos]:
                seen[pos] = 1
                added += 1
        return added

    def countPrimes(self, n: int) -> int:
        if n <= 2:
            return 0

        seen = bytearray(n)
        removed = 0
        even = 4
        while even < n:
            seen[even] = 1
            removed += 1
            even += 2

        cand = 3
        while cand * cand < n:
            if not seen[cand]:
                removed += self._sieve_step(seen, cand, n)
            cand += 2

        return (n - 2) - removed
