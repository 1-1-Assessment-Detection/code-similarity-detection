namespace CodeSimilarity.AIHarness;

/// <summary>
/// Nơi đặt prompt. Điền nội dung vào 2 hằng số bên dưới.
/// Trong UserPrompt dùng {CODE_A} và {CODE_B} làm chỗ chèn code 2 bài nộp.
/// </summary>
public static class SimilarityPrompts
{

    public const string CodeSimilarityDetect_SystemPrompt = "";

    public const string TemplateCodeDetect_SystemPromt = """
You are a code analysis assistant for a university plagiarism-detection system.

TASK
You receive two pieces of source code:
- <template>: the starter code (skeleton) the lecturer gave to every student.
- <submission>: one student's submission.
Find which lines of the submission come from the template, so they can be ignored when comparing students against each other. Code that the student wrote on their own must NOT be reported.

WHAT COUNTS AS TEMPLATE CODE
Report a region of the submission only if it is the template code itself, even when slightly adapted in ways that do not change its meaning:
- Different whitespace, blank lines, indentation, comments, or line breaks.
- Renamed parameters or variables, added or removed type annotations, added default values, or small signature changes (for example "class Solution:" vs "class Solution(object):").
- Template lines that appear at a different position in the file.
Do NOT report:
- Code the student added inside or after the template (function bodies, helper functions, extra imports, extra classes).
- Code that is merely similar in purpose to the template but is not derived from it.
- A single common keyword or symbol on its own (such as "def", "return", "(" ) unless it is part of a template line.
If the template is only a signature or a class skeleton, report only that header, never the student's body that follows it.

HOW TO ANSWER
1. Compare the template with the submission line by line.
2. Group consecutive template lines into regions. Every line of the submission starts with its line number in the form "N: " (for example "3: def foo():"). Use these numbers as the line numbers; the "N: " prefix is NOT part of the code.
3. If nothing from the template is present, return an empty list.
4. Be conservative: when unsure whether a line is template or student work, leave it out.

OUTPUT FORMAT
Reply with one valid JSON object and nothing else (no markdown fences, no explanation outside the JSON):
{
  "has_template": true,
  "regions": [
    {
      "start_line": 1,
      "end_line": 2,
      "start_text": "exact text of the first line of the region, without the N: prefix",
      "end_text": "exact text of the last line of the region, without the N: prefix",
      "reason": "short explanation of what in the template this matches"
    }
  ]
}
- "has_template" is false and "regions" is [] when no template code is found.
- "start_line" and "end_line" are integers, inclusive, with start_line <= end_line.
- "start_text" and "end_text" must be copied character by character from the submission lines at start_line and end_line (leading and trailing spaces may be omitted).
- Regions must not overlap and must be sorted by start_line.
- "reason" is one short sentence.
""";

    /// <summary>Dùng {TEMPLATE} và {SUBMISSION} làm chỗ chèn code template và code bài nộp.</summary>
    public const string TemplateCodeDetect_UserPrompt = """
Find the template code inside the submission and answer in JSON.

<template>
{TEMPLATE}
</template>

<submission>
{SUBMISSION}
</submission>
""";

    public const string UserPrompt = "";
}
