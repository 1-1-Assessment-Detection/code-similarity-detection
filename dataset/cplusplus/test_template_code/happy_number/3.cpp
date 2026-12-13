struct Solution {
    bool isHappy(int num) {
        auto step = [](int x) {
            int s = 0;
            for (; x; x /= 10) s += (x % 10) * (x % 10);
            return s;
        };
        int slow = num, fast = step(num);
        while (fast != 1 && slow != fast) {
            slow = step(slow);
            fast = step(step(fast));
        }
        return fast == 1;
    }
};
