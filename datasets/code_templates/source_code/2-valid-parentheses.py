class Solution(object):
    def isValid(self, s):
        closing_by_opening = {"(": ")", "[": "]", "{": "}"}
        expected_closings = []

        for bracket in s:
            if bracket in closing_by_opening:
                expected_closings.append(closing_by_opening[bracket])
            elif not expected_closings or expected_closings.pop() != bracket:
                return False

        return not expected_closings
