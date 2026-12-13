class Solution {
public:
    static int digitSquareSum(int x) {
        int total = 0;
        while (x > 0) {
            total += (x % 10) * (x % 10);
            x /= 10;
        }
        return total;
    }

    [[nodiscard]] bool isHappy(int n) noexcept {
        for (int i = 0; i < 20; ++i) {
            if (n == 1) return true;
            n = digitSquareSum(n);
        }
        return n == 1;
    }
};
