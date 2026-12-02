class Solution:
    def countPrimes(self, n: int) -> int:
        if n <= 2: return 0

        # chi kiem tra cac so le tu 3 tro len
        is_prime = [1] * n
        limit = int(n ** 0.5)

        for i in range(3, limit + 1, 2):
            if is_prime[i]:
                for j in range(i * i, n, 2 * i):
                    is_prime[j] = 0

        total = 1
        for k in range(3, n, 2):
            if is_prime[k]:
                total += 1

        return total
