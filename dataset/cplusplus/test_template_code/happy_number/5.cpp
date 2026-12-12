class Solution {
public:
    bool isHappy(int n);
private:
    int next(int n);
};

int Solution::next(int n) {
    int r = 0;
    while (n) {
        r += (n % 10) * (n % 10);
        n /= 10;
    }
    return r;
}

bool Solution::isHappy(int n) {
    int seen[1000] = {0};
    while (n != 1) {
        if (n < 1000 && seen[n]++) return false;
        n = next(n);
    }
    return true;
}
