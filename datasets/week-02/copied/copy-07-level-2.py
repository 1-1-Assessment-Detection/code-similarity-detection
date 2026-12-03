class Solution:
    def _cross_out(self, arr, d, top):
        for idx in range(d * d, top, d):
            arr[idx] = 0

    def countPrimes(self, n: int) -> int:
        if n <= 2:
            return 0
        arr = bytearray([1]) * n
        arr[0] = 0
        arr[1] = 0
        bound = int(n ** 0.5)
        for d in range(2, bound + 1):
            if arr[d]:
                self._cross_out(arr, d, n)
        cnt = 0
        for bit in arr:
            cnt += bit
        return cnt
