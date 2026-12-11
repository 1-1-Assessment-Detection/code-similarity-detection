using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

namespace Layer1Experiment;

internal static class Checks
{
    internal const string PythonTemplate = "def solve():\n    pass\n";
    internal const string PythonA = "def solve():\n    total = 0\n    for i in range(10):\n        total += i\n    print(total)\n";
    internal const string PythonB = "def solve():\n    result = 0\n    for x in range(10):\n        result += x\n    print(result)\n";

    public static void Run(ISimilarityDetector detector)
    {
        const string cppA = "int sum(int number) { int total = 0; while (number > 0) { total += number; --number; } return total; }";
        const string cppB = "int add ( int value ) { /* renamed */ int result=0; while(value>0){result+=value;--value;} return result; }";
        const string cppTemplate = "int solve() { }";
        var checks = new (string Name, Action Check)[]
        {
            ("Issue #22 Python example and original coordinates", () =>
            {
                var match = Compare(SourceLanguage.Python, PythonA, PythonB, PythonTemplate);
                Require(match.SimilarityScore == 100, "Expected 100% after renaming.");
                var region = match.MatchedRegions.Single();
                Require(region == new MatchedRegion(new SourceRange(2, 5, 5, 17), new SourceRange(2, 5, 5, 18)), $"Unexpected region {region}.");
            }),
            ("Exact and reformatted C++", () =>
            {
                Require(Compare(SourceLanguage.Cpp, cppA, cppA).SimilarityScore == 100, "Identical C++ should match.");
                Require(Compare(SourceLanguage.Cpp, cppA, cppB).SimilarityScore == 100, "Renamed and reformatted C++ should match.");
            }),
            ("Equal Python with comments and different line endings", () =>
            {
                var other = "# comment only\r\n" + PythonA.Replace("\n", "\r\n", StringComparison.Ordinal);
                var region = Compare(SourceLanguage.Python, PythonA, other, PythonTemplate).MatchedRegions.Single();
                Require(region.SubmissionA.FromLine == 2 && region.SubmissionB.FromLine == 3, "Comments must not shift original coordinates.");
                Require(Compare(SourceLanguage.Python, PythonA, other, PythonTemplate).SimilarityScore == 100, "CRLF should produce the same score.");
                Require(Compare(SourceLanguage.Python, PythonA, PythonA.Replace('\n', '\r')).SimilarityScore == 100, "CR should map to original offsets.");
            }),
            ("Renaming a Python function retains its matched range", () =>
            {
                const string source = "def rotate(a, b):\n    return a + b\n";
                var renamed = source.Replace("rotate", "transform", StringComparison.Ordinal);
                var result = Compare(SourceLanguage.Python, source, renamed);
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Single().SubmissionB == new SourceRange(1, 1, 2, 17),
                    "A renamed function should still match at its original coordinates.");
            }),
            ("Template-only submissions have no similarity in either language", () =>
            {
                RequireNoMatch(Compare(SourceLanguage.Python, PythonTemplate, PythonTemplate, PythonTemplate));
                RequireNoMatch(Compare(SourceLanguage.Cpp, cppTemplate, cppTemplate, cppTemplate));
                var repeated = PythonTemplate + PythonTemplate;
                RequireNoMatch(Compare(SourceLanguage.Python, repeated, repeated, repeated));
            }),
            ("Only shared code is a Python template", () =>
                RequireNoMatch(Compare(SourceLanguage.Python, "def solve():\n    return 1", "def solve():\n    yield 2", PythonTemplate))),
            ("Repeated template statements are excluded when their counts match", () =>
            {
                const string template = "print('Ready')\nprint('Ready')\n";
                RequireNoMatch(Compare(SourceLanguage.Python, template, template, template));
                var source = template + "print('answer')\n";
                var result = Compare(SourceLanguage.Python, source, source, template);
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Single().SubmissionA == new SourceRange(3, 1, 3, 16),
                    "Only the answer after the two shared statements should match.");
            }),
            ("Template is excluded from C++ positions and score", () =>
            {
                const string source = "int solve() { return 777; }";
                var result = Compare(SourceLanguage.Cpp, source, source, cppTemplate);
                Require(result.SimilarityScore == 100, "The unmasked body should match.");
                Require(result.MatchedRegions.Single().SubmissionA == new SourceRange(1, 15, 1, 26), "Only the body should be reported.");
            }),
            ("Python f-string does not prevent masking a shared template header", () =>
            {
                const string source = "def solve():\n    return f'{1}'\n";
                var result = Compare(SourceLanguage.Python, source, source, PythonTemplate);
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Single().SubmissionA == new SourceRange(2, 5, 2, 18),
                    "Only the learner's return statement should match.");
            }),
            ("C++ preprocessor directive and surrounding template are excluded", () =>
            {
                const string template = "#define LIMIT 10\nint solve() { }\n";
                const string source = "#define LIMIT 10\nint solve() { return 777; }\n";
                var result = Compare(SourceLanguage.Cpp, source, source, template);
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Single().SubmissionA == new SourceRange(2, 15, 2, 26),
                    "The macro and function scaffold should be excluded.");
            }),
            ("Reformatted C++ directives are masked before mapping original coordinates", () =>
            {
                const string template = "#define LIMIT 10\nint solve() { }\n";
                const string a = "#define LIMIT 10\nint solve() { return 777; }\n";
                const string b = "\r\n#  define   LIMIT 10\r\n\r\nint solve (\r\n  ) {\r\n  /* 😀 */\treturn 777;\r\n}\r\n";
                var match = Compare(SourceLanguage.Cpp, a, b, template);
                Require(match.SimilarityScore == 100, "Formatting a directive should not leave template tokens in the score.");
                Require(match.MatchedRegions.Single() == new MatchedRegion(new(2, 15, 2, 26), new(6, 12, 6, 23)),
                    "The matched return statements should retain original line and UTF-16 column coordinates on both sides.");
            }),
            ("Whitespace in a template literal is significant", () =>
            {
                const string template = "const char* banner = \"a b\";\n";
                const string same = "\r\nconst\tchar* banner=\"a b\";\r\n";
                const string different = "\r\nconst\tchar* banner=\"ab\";\r\n";
                RequireNoMatch(Compare(SourceLanguage.Cpp, same, same, template));
                var match = Compare(SourceLanguage.Cpp, different, different, template);
                Require(match.SimilarityScore == 100 && match.MatchedRegions.Single().SubmissionA.FromLine == 2,
                    "A different literal should keep the declaration available for comparison.");
            }),
            ("Reformatted Python template is masked in its own scope", () =>
            {
                const string template = "def solve():\n    value = 8\n";
                const string a = "\r\ndef solve (\r\n):\r\n\r\n\tvalue=8\r\n\treturn 2 * value\r\n";
                const string b = "def solve():\n  value = 8\n  return 2 * value\n";
                var match = Compare(SourceLanguage.Python, a, b, template);
                Require(match.SimilarityScore == 100 &&
                    match.MatchedRegions.Single() == new MatchedRegion(new(6, 2, 6, 18), new(3, 3, 3, 19)),
                    "A tab and two-space indentation should keep the body in the same scope and preserve source coordinates.");
                const string inFunction = "def solve():\n\n\tpass\n\tsetup()\n";
                var moved = Compare(SourceLanguage.Python, inFunction, inFunction, "def solve():\n    pass\nsetup()\n");
                Require(moved.MatchedRegions.Single().SubmissionA == new SourceRange(4, 2, 4, 9),
                    "Moving a statement into a function changes its scope, so the outer template must not mask it.");
            }),
            ("C++ include guard and enclosed template are excluded", () =>
            {
                const string template = "#ifndef SOLUTION_HPP\n#define SOLUTION_HPP\nint solve() { }\n#endif\n";
                var source = template.Replace("{ }", "{ return 7; }", StringComparison.Ordinal);
                var result = Compare(SourceLanguage.Cpp, source, source, template);
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Single().SubmissionA == new SourceRange(3, 15, 3, 24),
                    "The include guard and function scaffold should be excluded.");
            }),
            ("C++ preprocessor alternatives remain separate scopes", () =>
            {
                const string template = "#if ENABLED\nint solve() { }\n#elif LEGACY\nint fallback() { }\n#else\nint alternate() { }\n#endif\n";
                var source = template.Replace("{ }", "{ return 7; }", StringComparison.Ordinal);
                var result = Compare(SourceLanguage.Cpp, source, source, template);
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Select(region => region.SubmissionA.FromLine).SequenceEqual(new[] { 2, 4, 6 }) &&
                    result.MatchedRegions.All(region => region.SubmissionA.FromLine == region.SubmissionA.ToLine),
                    "Only the learner code on each branch should match.");
            }),
            ("C++ constructor scaffold is excluded when Issue #21 masks only the class", () =>
            {
                const string template = "class Solution {\npublic:\n    Solution() { }\n};\n";
                const string source = "class Solution {\npublic:\n    Solution() { int value = 777; }\n};\n";
                var result = Compare(SourceLanguage.Cpp, source, source, template);
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Single().SubmissionA == new SourceRange(3, 18, 3, 34),
                    "Only the constructor body supplied by the learner should match.");
            }),
            ("A matched region cannot cross a masked C++ declaration", () =>
            {
                const string source = "int before = 11;\nint shared = 99;\nint after = 22;\n";
                var result = Compare(SourceLanguage.Cpp, source, source, "int shared = 99;\n");
                Require(result.SimilarityScore == 100 && result.MatchedRegions.Count == 2, "Expected two disjoint regions.");
                Require(result.MatchedRegions.All(region => region.SubmissionA.ToLine != 2), "Mask must not be in an output range.");
            }),
            ("UTF-16 positions with BMP and supplementary Unicode", () =>
            {
                const string source = "/* đ🙂 */ int vị = 17;";
                var result = Compare(SourceLanguage.Cpp, source, source);
                Require(result.MatchedRegions.Single().SubmissionA == new SourceRange(1, 11, 1, source.Length + 1), "Columns must map to UTF-16 offsets.");
                const string template = "# 🐧\ndef solución():\n    pass\n";
                const string body = "# 🐧\ndef solución():\n    return 'chào🙂'\n";
                var python = Compare(SourceLanguage.Python, body, body, template).MatchedRegions.Single().SubmissionA;
                Require(python == new SourceRange(3, 5, 3, "    return 'chào🙂'".Length + 1), "Mask and UTF-16 offsets must agree.");
            }),
            ("Unrelated and empty submissions", () =>
            {
                RequireNoMatch(Compare(SourceLanguage.Python, "return 1", "raise ValueError('other')"));
                RequireNoMatch(Compare(SourceLanguage.Python, "  \n# comment\n", "\n"));
                RequireNoMatch(Compare(SourceLanguage.Cpp, string.Empty, cppA));
            }),
            ("Recoverable syntax error does not create a missing-token match", () =>
            {
                var result = Compare(SourceLanguage.Python, "def f(:\n    return 1\n", PythonA);
                Require(result.SimilarityScore is >= 0 and <= 100, "Syntax recovery must keep a valid score.");
                foreach (var region in result.MatchedRegions)
                {
                    Require(region.SubmissionA.FromLine is 1 or 2 && region.SubmissionA.ToLine is 1 or 2, "Recovery emitted an invalid source line.");
                }
            }),
            ("Repeat occurrences never count the same source twice", () =>
            {
                // Use at least k + w - 1 tokens so a complete winnowing window is shared.
                const string block = "val += 1; val *= 23;\n";
                var result = Compare(SourceLanguage.Cpp, block + block, block);
                Require(Math.Abs(result.SimilarityScore - 200.0 / 3) < 0.000001 && result.MatchedRegions.Count == 1, "Expected a one-to-one alignment.");
            }),
            ("Reordered methods retain matching regions", () =>
            {
                const string one = "int one(int x) { return x * 11 + 2; }\n";
                const string two = "int two(int x) { if (x > 0) return 99; return 13; }\n";
                var result = Compare(SourceLanguage.Cpp, one + two, two + one);
                Require(result.SimilarityScore > 90 && result.MatchedRegions.Any(region => region.SubmissionA.FromLine == 1 && region.SubmissionB.FromLine == 2), "Expected a moved match.");
            }),
            ("Every pair occurs once and order is deterministic", () =>
            {
                Submission[] inputs = [new("C", PythonB), new("A", PythonA), new("B", PythonB)];
                var result = detector.Detect(SourceLanguage.Python, PythonTemplate, inputs);
                Require(result.Select(pair => (pair.SubmissionIdA, pair.SubmissionIdB)).SequenceEqual(new[] { ("A", "B"), ("A", "C"), ("B", "C") }), "Unexpected pair sequence.");
                var reversed = detector.Detect(SourceLanguage.Python, PythonTemplate, inputs.Reverse().ToArray());
                Require(result.Zip(reversed).All(pair => pair.First.SimilarityScore == pair.Second.SimilarityScore && pair.First.MatchedRegions.SequenceEqual(pair.Second.MatchedRegions)), "Result changed with input order.");
                Require(detector.Detect(SourceLanguage.Python, string.Empty, []).Count == 0, "An empty batch has no pairs.");
                Require(detector.Detect(SourceLanguage.Python, string.Empty, [inputs[0]]).Count == 0, "A single submission has no pairs.");
            }),
            ("Invalid arguments fail explicitly", () =>
            {
                Expect<ArgumentException>(() => detector.Detect(SourceLanguage.Cpp, string.Empty, [new("A", cppA), new("A", cppB)]));
                Expect<ArgumentException>(() => detector.Detect(SourceLanguage.Python, string.Empty, [new(" ", PythonA)]));
                Expect<ArgumentOutOfRangeException>(() => detector.Detect((SourceLanguage)99, string.Empty, []));
                Expect<ArgumentNullException>(() => detector.Detect(SourceLanguage.Python, null!, []));
                Expect<ArgumentNullException>(() => detector.Detect(SourceLanguage.Python, string.Empty, [new("A", null!)]));
            })
        };

        foreach (var (name, check) in checks)
        {
            check();
            Console.WriteLine($"PASS  {name}");
        }

        Console.WriteLine($"{checks.Length}/{checks.Length} checks passed.");

        PairMatch Compare(SourceLanguage language, string first, string second, string template = "") =>
            detector.Detect(language, template, [new("A", first), new("B", second)]).Single();
    }

    private static void RequireNoMatch(PairMatch pair) =>
        Require(pair.SimilarityScore == 0 && pair.MatchedRegions.Count == 0, "Expected no evidence of similarity.");

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void Expect<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }
}
