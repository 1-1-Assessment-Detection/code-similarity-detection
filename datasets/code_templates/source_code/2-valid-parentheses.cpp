#include <string>
#include <stack>
using namespace std;

class Solution {
public:
    bool isValid(string s) {
        stack<char> expectedClosings;

        for (char bracket : s) {
            switch (bracket) {
                case '(':
                    expectedClosings.push(')');
                    break;
                case '[':
                    expectedClosings.push(']');
                    break;
                case '{':
                    expectedClosings.push('}');
                    break;
                default:
                    if (expectedClosings.empty() || expectedClosings.top() != bracket) {
                        return false;
                    }
                    expectedClosings.pop();
            }
        }

        return expectedClosings.empty();
    }
};
