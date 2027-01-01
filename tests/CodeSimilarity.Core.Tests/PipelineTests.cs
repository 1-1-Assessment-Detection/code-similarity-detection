using System.Net;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Services;
using CodeSimilarity.Matching;
using Xunit.Abstractions;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Core.Tests;

internal static class Sources
{
    public const string Sum =
        "def total(values):\n    result = 0\n    for v in values:\n        if v > 0:\n            result += v\n    return result\n";

    /// <summary>Sum đổi hết tên.</summary>
    public const string SumRenamed =
        "def acc(items):\n    s = 0\n    for x in items:\n        if x > 0:\n            s += x\n    return s\n";

    public const string Unrelated =
        "class Node:\n    pass\n\nimport os\nprint(os.getcwd())\n";

    public const string CppSum =
        "int total(int* v, int n) {\n  int r = 0;\n  for (int i = 0; i < n; i++) {\n    if (v[i] > 0) r += v[i];\n  }\n  return r;\n}\n";

    /// <summary>Template dài hơn 8 token, không xuất hiện trong các bài trên.</summary>
    public const string ForeignTemplate = "import heapq\nfrom collections import deque, Counter, defaultdict\n";
}

/// <summary>P01: luồng so khớp.</summary>
public class AnalysisPipelineTests
{
    [Fact]
    public async Task NamespaceWrapper_ScanAndDisplayKeepSevenTokens()
    {
        const string code = "namespace Student {" + TemplateBoundaryTests.Header + TemplateBoundaryTests.Loop + "y++;}}";
        var scan = await AnalysisPipeline.RunAsync([new("H07", code)], TemplateBoundaryTests.Frame, "cpp");
        var display = AnalysisPipeline.CleanForDisplay(code, TemplateBoundaryTests.Frame, "cpp");
        Assert.Equal(7, Tokenizer.Tokenize(display, "cpp").Count);
        Assert.Contains("7/8", Assert.Single(scan.Warnings));
        Assert.Empty(scan.Skipped);
    }

    [Theory]
    [InlineData(TemplateBoundaryTests.Header + TemplateBoundaryTests.Loop + "\nif(n){ y++; }", "if(n){ y++; }")]
    [InlineData(TemplateBoundaryTests.Header + TemplateBoundaryTests.Loop + "\n/* {{{\n}", "")]
    [InlineData(TemplateBoundaryTests.Frame + "\nvoid broken(", "void broken(")]
    public void CppRecovery_OnlyMasksConfirmedCode(string code, string kept)
    {
        var display = AnalysisPipeline.CleanForDisplay(code, TemplateBoundaryTests.Frame, "cpp");
        Assert.Equal(code.Length, display.Length);
        Assert.Equal(kept, display.Trim());
        if (kept.Length > 0) Assert.Equal(code.IndexOf(kept), display.IndexOf(kept));
    }

    [Theory]
    [InlineData("if(n){{{{ y++;\n", "\n}")]
    [InlineData("{{}}}}{{{}{}}}{}{\n", "\nfor (int i = 0; i < n; i++) y -= i;\n}}}}{{{}}}}}}{{{{")]
    public void CppRecovery_DoesNotConsumeStudentBraces(string before, string after)
    {
        const string header = TemplateBoundaryTests.Header;
        const string loop = TemplateBoundaryTests.Loop;
        var code = header + before + loop + after;
        var display = AnalysisPipeline.CleanForDisplay(code, TemplateBoundaryTests.Frame, "cpp");
        Assert.Equal(new string(' ', header.Length) + before + new string(' ', loop.Length) + after, display);
    }

    [Fact]
    public void CppRecovery_UnclosedStringLeavesUnverifiedLoopForFallback()
    {
        var code = TemplateBoundaryTests.Header + "\nconst char* p=\"}};\n" + TemplateBoundaryTests.Loop + "\n}";
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, TemplateBoundaryTests.Frame, "cpp"));
    }

    [Fact]
    public async Task CppRecovery_TemplateOnlyCommentCannotMatchMissingClose()
    {
        const string start = TemplateBoundaryTests.Header + TemplateBoundaryTests.Loop;
        var scan = await AnalysisPipeline.RunAsync([new("X01", start + "\nif(n){ y++; }"),
            new("X05", start + "\n/* {{{\n}")], TemplateBoundaryTests.Frame, "cpp");
        Assert.Empty(scan.Pairs);
        Assert.Equal("X05", Assert.Single(scan.Skipped).Name);
        Assert.Empty(scan.Warnings);
    }

    [Fact]
    public async Task CppFrames_ScanAndDisplayKeepOnlyInsertedStatements()
    {
        const string template = "class A { public: void f(int a) {} void g(int b) {} };";
        const string code = "class A { public: void f(int a) {\r\n    a++; // }\r\n} void g(int b) { b--; } };";
        var scan = await AnalysisPipeline.RunAsync([new("a", code), new("b", template)], template, "cpp");
        Assert.Equal("a: chỉ có 6/8 token, bỏ qua Winnowing.", Assert.Single(scan.Warnings));
        Assert.Equal("b", Assert.Single(scan.Skipped).Name);
        var display = AnalysisPipeline.CleanForDisplay(code, template, "cpp");
        Assert.Equal(code.Length, display.Length);
        Assert.Equal(["", "a++;", "b--;"], display.Split("\r\n").Select(line => line.Trim()));
        Assert.Equal(code.IndexOf("b--;"), display.IndexOf("b--;"));
    }

    [Fact]
    public async Task RenamedBodies_AfterSameTemplate_AreGroupedWithoutTemplateLines()
    {
        const string template = "import heapq\nfrom collections import deque, Counter, defaultdict\n";
        var output = await AnalysisPipeline.RunAsync(
            [new("a", template + Sources.Sum), new("b", template + Sources.SumRenamed)], template, "python");

        Assert.Empty(output.Warnings);
        Assert.Equal(IdenticalKind.RenamedOnly, Assert.Single(output.IdenticalGroups).Kind);
        var result = Assert.Single(output.Pairs).Result;
        Assert.Equal(1d, result.Jaccard);
        Assert.Equal(3, Assert.Single(result.SpansA).StartLine);
        Assert.Equal(3, Assert.Single(result.SpansB).StartLine);
        Assert.Empty(output.AiCandidates);
    }

    [Fact]
    public async Task SwappedFunctions_KeepScoreAndOriginalCoordinatesInBothOrders()
    {
        const string twice = "def double(x):\n    return x * 2 + 1";
        const string square = "def square(x):\n    y = x * x\n    return y - 4";
        var a = new InputFile("a", twice + "\n\n" + square);
        var b = new InputFile("b", square + "\n\n" + twice);
        var forward = Assert.Single((await AnalysisPipeline.RunAsync([a, b], null, "python")).Pairs);
        var reverse = Assert.Single((await AnalysisPipeline.RunAsync([b, a], null, "python")).Pairs);

        Assert.Equal(("a", "b"), (forward.NameA, forward.NameB));
        Assert.Equal(("b", "a"), (reverse.NameA, reverse.NameB));
        Assert.Equal(45.45, forward.Result.Jaccard * 100, 2);
        Assert.Equal(forward.Result.Jaccard, reverse.Result.Jaccard);
        Assert.Equal(forward.Result.SpansA, reverse.Result.SpansB);
        Assert.Equal(forward.Result.SpansB, reverse.Result.SpansA);

        // Mốc #56 trước khi cải tiến: double và square vẫn bị gộp ở cả hai bài.
        var spanA = Assert.Single(forward.Result.SpansA);
        var spanB = Assert.Single(forward.Result.SpansB);
        Assert.Equal((1, 6), (spanA.StartLine, spanA.EndLine));
        Assert.Equal((1, 6), (spanB.StartLine, spanB.EndLine));
    }

    [Theory]
    [InlineData("python", "# comment", 0)]
    [InlineData("python", "pass", 1)]
    [InlineData("python", "print(1)", 4)]
    [InlineData("python", "x = 1 + 2 + 3", 7)]
    [InlineData("python", "x = -1 + 2 + 3", 8)]
    [InlineData("python", "x = 1 + 2 + 3 + 4", 9)]
    [InlineData("cpp", "// comment", 0)]
    [InlineData("cpp", ";", 1)]
    [InlineData("cpp", "int *x;", 4)]
    [InlineData("cpp", "int x = 1 + 2;", 7)]
    [InlineData("cpp", "const int x = 1 + 2;", 8)]
    [InlineData("cpp", "int x = 1 + 2 + 3;", 9)]
    public async Task ShortIdenticalFiles_RequireAtLeastEightTokens(string language, string code, int count)
    {
        Assert.Equal(count, Tokenizer.Tokenize(code, language).Count);
        var output = await AnalysisPipeline.RunAsync([new("a", code), new("b", code)], null, language);
        Assert.Equal(count == 0 ? 2 : 0, output.Skipped.Count);
        var warnings = output.Warnings.Where(w => w.Contains("Winnowing"));
        if (count is > 0 and < 8)
            Assert.Equal(new[] { "a", "b" }.Select(name => $"{name}: chỉ có {count}/8 token, bỏ qua Winnowing."), warnings);
        else
            Assert.Empty(warnings);

        if (count >= 8)
            Assert.Equal(1d, Assert.Single(output.Pairs).Result.Jaccard);
        else
        {
            Assert.Empty(output.Pairs);
            Assert.Empty(output.IdenticalGroups);
            Assert.Empty(output.AiCandidates);
        }
    }

    [Theory]
    [InlineData("python", "import math\n", Sources.Sum, "print(1) # comment")]
    [InlineData("cpp", "using namespace std;\n", Sources.CppSum, "int *x; // comment")]
    public async Task ShortFileAfterCleaning_KeepsOtherScoresAndSpans(string language, string template, string code, string shortCode)
    {
        var a = new InputFile("a", template + code);
        var b = new InputFile("b", template + code);
        var baseline = await AnalysisPipeline.RunAsync([a, b], template, language);
        var output = await AnalysisPipeline.RunAsync([a, new("short", template + shortCode), b], template, language);

        Assert.Equal("short: chỉ có 4/8 token, bỏ qua Winnowing.", Assert.Single(output.Warnings));
        Assert.Empty(output.Skipped);
        var expected = Assert.Single(baseline.Pairs).Result;
        var pair = Assert.Single(output.Pairs);
        Assert.Equal(("a", "b"), (pair.NameA, pair.NameB));
        Assert.Equal(expected.Jaccard, pair.Result.Jaccard);
        Assert.Equal(expected.SpansA, pair.Result.SpansA);
        Assert.Equal(expected.SpansB, pair.Result.SpansB);
    }

    [Theory]
    [InlineData("python", Sources.Sum, "def broken(:\n    return (")]
    [InlineData("cpp", Sources.CppSum, "int broken( { return ;")]
    public async Task MalformedFile_DoesNotPreventComparingValidFiles(string language, string code, string broken)
    {
        var output = await AnalysisPipeline.RunAsync(
            [new("a", code), new("broken", broken), new("b", code)], null, language);

        var pair = Assert.Single(output.Pairs);
        Assert.Equal(("a", "b"), (pair.NameA, pair.NameB));
        Assert.Equal(1d, pair.Result.Jaccard);
    }

    [Fact]
    public async Task Bug07_ShortCppTemplate_LeavesInsertedStatementUnmasked()
    {
        const string template = "int f() { return 0; }";
        const string code = "int f() { int x; return 0; }";

        var scan = await AnalysisPipeline.RunAsync([new("a", code)], template, "cpp");
        var display = AnalysisPipeline.CleanForDisplay(code, template, "cpp");

        Assert.Equal("a: chỉ có 3/8 token, bỏ qua Winnowing.", Assert.Single(scan.Warnings));
        Assert.Empty(scan.Skipped);
        Assert.Empty(scan.AiTemplateRegions);
        Assert.Equal("          int x;            ", display);
    }

    [Theory]
    [InlineData("cpp", "int f() { return 0; }", "int f() { if (x) { return 0; } return 0; }", "if (x) { return 0; }")]
    [InlineData("cpp", "void f() {}", "void f() { int x; }", "int x;")]
    [InlineData("python", "def f(x):\n    pass", "def f(x):\n    return x + 1", "return x + 1")]
    [InlineData("python", "def f(x):\n    return 0", "def f(x):\n    if x:\n        return 0\n    return 0",
        "if x:\n        return 0")]
    public void ShortFunction_OnlyMasksTheMatchingFrame(string language, string template, string code, string kept)
    {
        Assert.Equal(kept, AnalysisPipeline.CleanForDisplay(code, template, language).Trim());
    }

    [Theory]
    [InlineData("int g() { return 0; }")]
    [InlineData("int f() { return 1; } int g() { return 0; }")]
    [InlineData("int f() { if (x) { return 0; } return 2; }")]
    [InlineData("int f() { int x; return 0; return 0; }")]
    [InlineData("int f() { int x; return 0; } int f() { int y; return 0; }")]
    [InlineData("int f() { int x; return 0;")]
    public async Task ShortFunction_UncertainMatch_LeavesSubmissionForFallback(string code)
    {
        const string template = "int f() { return 0; }";
        var scan = await AnalysisPipeline.RunAsync([new("a", code)], template, "cpp");

        Assert.Single(scan.Warnings);
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, template, "cpp"));
    }

    [Fact]
    public async Task NoFiles_AndSingleFile_HaveNoPairs()
    {
        var none = await AnalysisPipeline.RunAsync([], null, "python");
        var one = await AnalysisPipeline.RunAsync([new("a", Sources.Sum)], null, "python");

        Assert.Empty(none.Pairs);
        Assert.Empty(one.Pairs);
        Assert.Empty(one.Skipped);
        Assert.Contains("template", Assert.Single(one.Warnings));
    }

    [Theory]
    [InlineData("python", Sources.Sum, "# chú thích\n")]
    [InlineData("cpp", Sources.CppSum, "// chú thích\n")]
    public async Task Pairs_MatchDirectWinnowing_K8W4_AndIdenticalGroupIsFullScore(string language, string source, string comment)
    {
        var output = await AnalysisPipeline.RunAsync([new("a", source), new("b", comment + source)], null, language);

        Assert.Equal((8, 4), (AnalysisPipeline.K, AnalysisPipeline.W));
        var pair = Assert.Single(output.Pairs);
        var tokens = Tokenizer.Tokenize(source, language);
        Assert.Equal(WinnowingMatcher.Compare(tokens, tokens, 8, 4).SharedCount, pair.Result.SharedCount);
        Assert.Equal(1d, pair.Result.Jaccard);
        var group = Assert.Single(output.IdenticalGroups);
        Assert.Equal(IdenticalKind.Exact, group.Kind);
        Assert.Equal(["a", "b"], group.SubmissionIds);
    }

    [Fact]
    public async Task SkipsBlankAndUnrelatedPairs_NoSelfPairs_IndependentOfInputOrder()
    {
        InputFile[] files =
        [
            new("a", Sources.Sum), new("b", Sources.SumRenamed), new("c", Sources.Unrelated),
            new("blank", "# chỉ có comment\n"), new("blank2", "\n"),
        ];

        var forward = await AnalysisPipeline.RunAsync(files, null, "python");
        var backward = await AnalysisPipeline.RunAsync(files.Reverse().ToList(), null, "python");

        static string[] Keys(PipelineOutput o) => o.Pairs
            .Select(p => string.Join('|', new[] { p.NameA, p.NameB }.Order()) + ":" + p.Result.Jaccard)
            .Order().ToArray();
        Assert.Equal(["a|b:1"], Keys(forward));
        Assert.Equal(Keys(forward), Keys(backward));
        Assert.Equal(["blank", "blank2"], forward.Skipped.Select(s => s.Name).Order());
        Assert.DoesNotContain(forward.IdenticalGroups, g => g.SubmissionIds.Contains("blank"));
    }

    [Fact]
    public async Task TemplateOnlySubmission_IsSkipped()
    {
        const string template = "def total(values):\n    result = 0\n    return result\n";

        var output = await AnalysisPipeline.RunAsync([new("t", template), new("a", Sources.Sum)], template, "python");

        Assert.Equal("t", Assert.Single(output.Skipped).Name);
        Assert.DoesNotContain(output.Warnings, w => w.StartsWith("t:"));
    }
}

public class TemplateImportTests
{
    [Fact]
    public async Task DuplicateImport_KeepsOriginalMatchWithoutFallback()
    {
        const string template = "import os\n";
        const string code = template + template;
        Assert.Equal("         \nimport os\n", AnalysisPipeline.CleanForDisplay(code, template, "python"));
        var result = await AnalysisPipeline.RunAsync([new("a", code)], template, "python");
        Assert.Equal("a: chỉ có 2/8 token, bỏ qua Winnowing.", Assert.Single(result.Warnings));
        Assert.Empty(result.Skipped);
    }

    [Theory]
    [InlineData("import os; keep = 10")]
    [InlineData("keep = 10; import os")]
    [InlineData("import os; import sys; keep = 10")]
    public void MixedPythonLine_KeepStatementsAtOriginalColumns(string line)
    {
        var code = line + "\nimport json\n" + Sources.Sum;
        var display = AnalysisPipeline.CleanForDisplay(code, "import os\n" + Sources.Sum, "python");
        Assert.StartsWith(line + "\nimport json\n", display);
        Assert.DoesNotContain("def total", display);
    }

    [Fact]
    public void MixedPythonLine_KeepSeparatorWhenTemplateAlsoHasSemicolon()
    {
        const string code = "import os; keep = 10\n";
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, "import os;", "python"));
    }

    [Theory]
    [InlineData("cpp", "#include <iostream>\r\n#include <string>\r\n#include <vector>\r\n",
        "#include <algorithm>\r\n#include <map>\r\n#include <utility>\r\n",
        "using namespace std;\r\nclass BrowserHistory { public: void visit(const string& url) {} };\r\n")]
    [InlineData("python", "import os\nimport sys\nimport math\n", "import json\n", Sources.Sum)]
    [InlineData("python", "from collections import (\n    deque,\n)\n", "import json\n", Sources.Sum)]
    public async Task InsertedImports_OnlyStudentCodeRemainsDuringScanAndDisplay(
        string language, string imports, string extra, string body)
    {
        var template = imports + body;
        var code = imports + extra + body;
        var display = AnalysisPipeline.CleanForDisplay(code, template, language);
        Assert.Equal(code.Length, display.Length);
        Assert.True(string.IsNullOrWhiteSpace(display[..imports.Length]));
        Assert.Equal(extra, display.Substring(imports.Length, extra.Length));
        Assert.True(string.IsNullOrWhiteSpace(display[(imports.Length + extra.Length)..]));

        // Sau khi che, phần sinh viên thêm còn dưới 8 token, không đủ để báo một cặp trùng.
        var output = await AnalysisPipeline.RunAsync([new("a", code), new("b", code)], template, language);
        var left = Tokenizer.Tokenize(extra, language).Count;
        Assert.InRange(left, 1, 7);
        Assert.Equal(new[] { "a", "b" }.Select(name => $"{name}: chỉ có {left}/8 token, bỏ qua Winnowing."), output.Warnings);
        Assert.Empty(output.Skipped);
        Assert.Empty(output.Pairs);
    }

    [Fact]
    public void ReorderedImports_KeepExtraAndNestedImports()
    {
        var template = "import os\nimport sys\n" + Sources.Sum;
        const string added = "import json";
        const string nested = "def local():\n    import os";
        var code = $"import sys\n{added}\nimport os\nimport time\n{Sources.Sum}{nested}";
        var display = AnalysisPipeline.CleanForDisplay(code, template, "python");
        Assert.Equal([added, "import time", "def local():", "    import os"],
            display.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line)));
    }

    [Theory]
    [InlineData("import os", "import os as other")]
    [InlineData("from collections import deque", "from collections import deque, Counter")]
    [InlineData("import os", "import os\nimport os")]
    public void AmbiguousOrModifiedImports_StayIntact(string expected, string actual)
    {
        var code = $"{actual}\nimport sys\n{Sources.Sum}";
        var display = AnalysisPipeline.CleanForDisplay(code, $"{expected}\n{Sources.Sum}", "python");
        Assert.Equal($"{actual}\nimport sys", display.Trim());
    }

    [Fact]
    public async Task CommonImportAlone_DoesNotConfirmTemplate()
    {
        const string code = "import os\nprint(os.getcwd())";
        const string template = "import os\n" + Sources.Sum;
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, template, "python"));
        var result = await AnalysisPipeline.RunAsync([new("student.py", code)], template, "python");
        var warning = Assert.Single(result.Warnings);
        Assert.StartsWith("student.py:", warning);
        Assert.Contains("không tìm thấy phần template", warning);
    }
}

/// <summary>P02: cắt vùng đã xóa khỏi đoạn trùng và code hiển thị.</summary>
public class PipelineDisplayTests(ITestOutputHelper log)
{
    [Fact]
    public async Task T04_MixedImportsAndUnicode_PrintDiagnostics()
    {
        const string template = "import os\nimport sys\nimport math\n" + Sources.Sum;
        const string extra = "import json";
        const string last = "print('Việt 😀')";
        var a = new InputFile("A.py", ("import sys\nimport os\n" + extra + "  \t# thêm\nimport math\n"
            + Sources.Sum + "\t \n  # dòng trống phía trên\n" + last + "  \t# cuối").Replace("\n", "\r\n"));
        var b = new InputFile("B.py", "\nimport math\nimport os\nimport sys\n" + extra + " # riêng\n"
            + Sources.Sum + "\n" + last + "\n");

        await CheckDisplay(template, a, b, 8,
            [new(3, 0, 3, extra.Length), new(13, 0, 13, last.Length)],
            [new(5, 0, 5, extra.Length), new(13, 0, 13, last.Length)]);
    }

    [Fact]
    public async Task T04_ChaoticNewlines_PrintDiagnostics()
    {
        const string template = "import os\nimport sys\nimport math\n" + Sources.Sum;
        const string aCode = """

            import sys

            import json    # thư viện riêng

            import math
            import os

            def total(
                values
            ):

                result = 0
                for v in values:

                    if v > 0:
                        result += v

                return result


            # phần sinh viên
            def report(

                values
            ):
                clean = [
                    v

                    for v in values
                    if v > 0
                ]     # giữ số dương


                amount = total(
                    clean
                )
                average = (
                    amount
                    / len(clean)
                    if clean
                    else 0
                )

                # xuất kết quả

                return json.dumps(
                    {
                        "sum": amount,

                        "avg": average
                    }
                )


            print(
                report(
                    [1, -2,

                     3, 4]
                )
            )  # in báo cáo

            print('Việt 😀')
            """;
        const string bCode = """
            import os
            import math

            import sys


            import json
            def total(values):
                result = 0

                for v in values:
                    if v > 0:
                        result += v
                return result

            def report(values):
                clean = [v for v in values if v > 0]

                amount = total(clean)  # tổng

                average = (amount / len(clean) if clean else 0)
                return json.dumps({"sum": amount, "avg": average})

            print(report([1, -2, 3, 4]))

            # kết thúc

            print('Việt 😀')
            """;
        var a = new InputFile("A.py", aCode.ReplaceLineEndings("\r\n").Replace("]     #", "]\t  #") + "  \t");
        var b = new InputFile("B.py", bCode.ReplaceLineEndings("\n") + "\n\n");
        // Số token từng dòng code sinh viên trong B, từ import json đến lệnh print cuối.
        const int tokenCount = 2 + 6 + 13 + 6 + 14 + 19 + 16 + 6;
        await CheckDisplay(template, a, b, tokenCount,
            [new(4, 0, 4, 11), new(23, 0, 32, 5), new(35, 4, 43, 5), new(47, 4, 62, 1), new(64, 0, 64, 16)],
            [new(7, 0, 7, 11), new(16, 0, 19, 25), new(21, 4, 24, 28), new(28, 0, 28, 16)]);
    }

    private async Task CheckDisplay(string template, InputFile a, InputFile b, int tokenCount,
        CodeSpan[] expectedA, CodeSpan[] expectedB)
    {
        log.WriteLine("TEMPLATE\n" + template);
        var ab = await AnalysisPipeline.RunAsync([a, b], template, "python");
        var ba = await AnalysisPipeline.RunAsync([b, a], template, "python");
        log.WriteLine($"A/B có {ab.Pairs.Count} cặp, B/A có {ba.Pairs.Count} cặp");
        var forward = Assert.Single(ab.Pairs).Result;
        var reverse = Assert.Single(ba.Pairs).Result;
        var failures = new List<string>();
        void Check(string label, bool ok)
        {
            log.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {label}");
            if (!ok) failures.Add(label);
        }

        log.WriteLine($"Jaccard A/B = {forward.Jaccard:P2}, B/A = {reverse.Jaccard:P2}");
        Check("Hai bài còn cùng nội dung sau lọc, điểm cả hai chiều bằng 100%",
            forward.Jaccard == 1 && reverse.Jaccard == 1);
        log.WriteLine("Dòng từ 1, cột UTF-16 từ 0, loại trừ cột cuối. · là dấu cách, → là tab.");
        static string Visible(string line) => line.TrimEnd('\r').Replace(' ', '·').Replace('\t', '→');
        static string Coordinates(IEnumerable<CodeSpan> spans) => string.Join(" | ",
            spans.Select(s => $"[{s.StartLine}:{s.StartColumn}, {s.EndLine}:{s.EndColumn})"));
        foreach (var (file, wanted, spans, swapped) in new[]
        {
            (a, expectedA, forward.SpansA, reverse.SpansB),
            (b, expectedB, forward.SpansB, reverse.SpansA)
        })
        {
            var clean = AnalysisPipeline.CleanForDisplay(file.Code, template, "python");
            var original = file.Code.Split('\n');
            var lines = clean.Split('\n');
            log.WriteLine($"\n{file.Name} ({(file.Code.Contains('\r') ? "CRLF" : "LF")})  Gốc | Sau lọc");
            for (int i = 0; i < original.Length; i++)
                log.WriteLine($"{i + 1,2}  {Visible(original[i]),-32} | {Visible(lines.ElementAtOrDefault(i) ?? "")}");
            Check($"{file.Name} giữ độ dài từng dòng", original.Select(l => l.Length).SequenceEqual(lines.Select(l => l.Length)));
            // Dựng phần sinh viên từ các vùng mong đợi trên nguồn gốc, độc lập với bộ lọc.
            var expected = Enumerable.Repeat("", original.Length).ToArray();
            foreach (var s in wanted)
                for (int line = s.StartLine; line <= s.EndLine; line++)
                {
                    var end = line == s.EndLine ? s.EndColumn : original[line - 1].Length;
                    var start = line == s.StartLine ? s.StartColumn : 0;
                    expected[line - 1] = new string(' ', start) + original[line - 1][start..end];
                }
            Check($"{file.Name} chỉ giữ code sinh viên", lines.Select(l => l.TrimEnd()).SequenceEqual(expected.Select(l => l.TrimEnd())));
            var tokens = Tokenizer.Tokenize(clean, "python");
            foreach (var group in tokens.GroupBy(t => t.Line))
                log.WriteLine($"Dòng {group.Key,2}  ({group.Count(),2} token)  {string.Join(" ", group.Select(t => t.Text))}");
            var count = tokens.Count;
            Check($"{file.Name} còn đúng {tokenCount} token (thực tế {count})", count == tokenCount);
            log.WriteLine($"Mong đợi  {Coordinates(wanted)}");
            log.WriteLine($"A/B       {Coordinates(spans)}");
            log.WriteLine($"B/A       {Coordinates(swapped)}");
            Check($"{file.Name} không tô template, comment hay mép trắng", spans.SequenceEqual(wanted));
            Check($"{file.Name} đảo bài vẫn đúng tọa độ", swapped.SequenceEqual(wanted));
        }
        Assert.Empty(failures);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task EightTokensAcrossComment_KeepExactUnicodeEdgesInBothOrders(string newline)
    {
        const string first = "x = 'Việt 😀'";
        const string last = "y = 2";
        var a = new InputFile("a", $"{first} \t{newline}  # chú thích{newline}{newline}{last}");
        var b = new InputFile("b", $"{newline}{first}{newline}{last}");
        var tokensA = Tokenizer.Tokenize(AnalysisPipeline.CleanForDisplay(a.Code, null, "python"), "python");
        var tokensB = Tokenizer.Tokenize(b.Code, "python");
        var control = Assert.Single(DuplicateSegmentFinder.Find(tokensA, tokensB, 8));
        Assert.Equal(8, control.TokenCount);
        var ab = Assert.Single((await AnalysisPipeline.RunAsync([a, b], null, "python")).Pairs).Result;
        var ba = Assert.Single((await AnalysisPipeline.RunAsync([b, a], null, "python")).Pairs).Result;
        Assert.Equal(1, ab.Jaccard);
        Assert.Equal(ab.Jaccard, ba.Jaccard);
        Assert.Equal(ab.SpansA, ba.SpansB);
        Assert.Equal(ab.SpansB, ba.SpansA);
        Assert.Equal([new CodeSpan(1, 0, 1, first.Length), new CodeSpan(4, 0, 4, last.Length)], ab.SpansA);
        Assert.Equal(new CodeSpan(2, 0, 3, last.Length), Assert.Single(ab.SpansB));
    }

    private const string Template = "def read_input():\n    data = input().split()\n    return [int(x) for x in data]\n";

    private static string Submission(string name) =>
        Template
        + "def solve_" + name + "(values):  # chú thích A\n"
        + "    best = 0  # chú thích B\n"
        + "    for v in values:\n"
        + "        # chú thích C\n"
        + "        if v > best:\n"
        + "            best = v\n"
        + "    return best\n";

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task Spans_NeverCoverRemovedCharacters(string newline)
    {
        var files = new[] { "a", "b" }.Select(n => new InputFile(n, Submission(n).Replace("\n", newline))).ToList();

        var pair = Assert.Single((await AnalysisPipeline.RunAsync(files, Template, "python")).Pairs);

        foreach (var (file, spans) in new[] { (files[0], pair.Result.SpansA), (files[1], pair.Result.SpansB) })
        {
            Assert.NotEmpty(spans);
            var display = AnalysisPipeline.CleanForDisplay(file.Code, Template, "python");
            Assert.Equal(file.Code.Length, display.Length);
            Assert.DoesNotContain("read_input", display);
            Assert.DoesNotContain("chú thích", display);
            Assert.All(spans, s =>
            {
                var original = TestTokens.Slice(file.Code, s.StartLine, s.StartColumn, s.EndLine, s.EndColumn);
                Assert.Equal(TestTokens.Slice(display, s.StartLine, s.StartColumn, s.EndLine, s.EndColumn), original);
                Assert.False(string.IsNullOrWhiteSpace(original));
            });
        }
    }

    [Fact]
    public void CleanForDisplay_UsesStoredAiRegions_AndFallsBackWhenEmpty()
    {
        var code = Submission("a");

        var byAi = AnalysisPipeline.CleanForDisplay(code, Template, "python", [new CodeSpan(4, 0, 4, 100)]);
        var fallback = AnalysisPipeline.CleanForDisplay(code, Template, "python", []);

        Assert.Contains("read_input", byAi);
        Assert.DoesNotContain("solve_a", byAi);
        Assert.Equal(AnalysisPipeline.CleanForDisplay(code, Template, "python"), fallback);
        Assert.DoesNotContain("read_input", fallback);
    }
}

/// <summary>P03: nhờ AI tìm template (phản hồi giả).</summary>
public class PipelineAiTemplateTests
{
    private sealed class Handler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        private int _inFlight;
        public int Calls;
        public int MaxInFlight;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            var now = Interlocked.Increment(ref _inFlight);
            lock (this) MaxInFlight = Math.Max(MaxInFlight, now);
            try { return await respond(ct); }
            finally { Interlocked.Decrement(ref _inFlight); }
        }
    }

    private static HttpResponseMessage Answer(params string[] ids)
    {
        var content = JsonSerializer.Serialize(new { status = ids.Length > 0 ? "found" : "not_found", candidateIds = ids });
        var body = JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    private static AiTemplateDetector Detector(Handler handler) =>
        new(new AiProviderClient(new HttpClient(handler), new AiProviderOptions { ApiKey = "test-key", BaseUrl = "https://ai.test/v1", Model = "test-model" }));

    private static List<InputFile> Files(int count) =>
        Enumerable.Range(1, count).Select(i => new InputFile($"f{i}", Sources.Sum)).ToList();

    [Theory]
    [InlineData(null)]
    [InlineData(Sources.Sum)] // template khớp sẵn bằng thuật toán
    public async Task AiIsNotCalled_WhenNotNeeded(string? template)
    {
        var handler = new Handler(_ => Task.FromResult(Answer()));

        await AnalysisPipeline.RunAsync(Files(2), template, "python", Detector(handler));

        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task WithoutAi_KeepsFileAndWarns()
    {
        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate, "python");

        Assert.Single(output.Pairs);
        Assert.Equal(["f1", "f2"], output.Warnings.Select(w => w.Split(':')[0]));
    }

    [Fact]
    public async Task AiRegions_AreAppliedPerFile_WithWarning()
    {
        // "result = 0" có trong template nhưng quá ngắn nên thuật toán không tìm thấy; AI chọn đúng câu đó (C2).
        // AI chọn câu không có trong template thì hệ thống không che (xem AiTemplateDetectorGuardTests).
        var handler = new Handler(_ => Task.FromResult(Answer("C2")));

        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate + "result = 0\n", "python", Detector(handler));

        Assert.Equal(2, handler.Calls);
        Assert.Equal(["f1", "f2"], output.AiTemplateRegions.Keys.Order());
        Assert.Equal(new CodeSpan(2, 4, 2, 14), Assert.Single(output.AiTemplateRegions["f1"])); // "result = 0"
        Assert.All(output.Warnings, w => Assert.Contains("AI đã tìm thấy 1 vùng", w));
    }

    [Theory]
    [InlineData(false, "kể cả nhờ AI")]
    [InlineData(true, "nhờ AI thất bại")]
    public async Task NoRegionOrError_KeepsFileAndWarns(bool fail, string expected)
    {
        var handler = new Handler(_ => Task.FromResult(fail
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("boom") }
            : Answer()));

        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate, "python", Detector(handler));

        Assert.Single(output.Pairs);
        Assert.Empty(output.AiTemplateRegions);
        Assert.Equal(2, output.Warnings.Count);
        Assert.All(output.Warnings, w => Assert.Contains(expected, w));
    }

    [Fact]
    public async Task AtMostFourAiCallsRunTogether()
    {
        var release = new TaskCompletionSource();
        var handler = new Handler(async _ => { await release.Task; return Answer(); });

        var run = AnalysisPipeline.RunAsync(Files(5), Sources.ForeignTemplate, "python", Detector(handler));
        for (var i = 0; i < 500 && handler.Calls < 4; i++) await Task.Delay(10);
        await Task.Delay(200); // cho lượt thứ 5 cơ hội chạy nếu không bị chặn
        var startedWhileBlocked = handler.Calls;
        release.SetResult();
        await run.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(4, startedWhileBlocked);
        Assert.Equal(4, handler.MaxInFlight);
        Assert.Equal(5, handler.Calls);
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        using var cts = new CancellationTokenSource();
        var handler = new Handler(async ct =>
        {
            cts.Cancel();
            await Task.Delay(Timeout.Infinite, ct);
            return Answer();
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            AnalysisPipeline.RunAsync(Files(1), Sources.ForeignTemplate, "python", Detector(handler), ct: cts.Token));
    }

    [Fact]
    public async Task AiTimeout_KeepsFileAndWarns()
    {
        var handler = new Handler(_ => throw new TaskCanceledException("AI hết giờ", new TimeoutException()));

        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate, "python", Detector(handler));

        Assert.Single(output.Pairs);
        Assert.Equal(2, output.Warnings.Count);
        Assert.All(output.Warnings, w => Assert.Contains("nhờ AI thất bại", w));
    }
}

/// <summary>P04: chọn cặp gửi AI.</summary>
public class PairSelectorTests
{
    private static PairOutcome Pair(string a, string b, double jaccard) => new(a, b, new WinnowingResult(jaccard, 0, 0, 1, [], []));

    [Fact]
    public void Default_TakesFrom50Below85_SortedDescending_FilteringBeforeRounding()
    {
        var picked = PairSelector.Select(
            [Pair("a", "b", 0.4999), Pair("c", "d", 0.50), Pair("e", "f", 0.849999), Pair("g", "h", 0.85)],
            [], new PairSelectionOptions());

        Assert.Equal(["e", "c"], picked.Select(p => p.NameA));
    }

    [Fact]
    public void ExcludesPairsInSameIdenticalGroup_KeepsPairAcrossGroups()
    {
        IdenticalGroup[] groups = [new(IdenticalKind.Exact, ["a", "b"]), new(IdenticalKind.Exact, ["c", "d"])];

        var picked = PairSelector.Select([Pair("a", "b", 0.6), Pair("a", "c", 0.6), Pair("c", "d", 0.6)], groups, new());

        Assert.Equal(("a", "c"), (picked.Single().NameA, picked.Single().NameB));
    }

    [Theory]
    [InlineData(29, 30)]
    [InlineData(31, 30)]
    public void AtMostThirty_HighestFirst_TiesKeepInputOrder(int ties, int expected)
    {
        var pairs = Enumerable.Range(0, ties).Select(i => Pair($"a{i}", "b", 0.6)).Append(Pair("top", "b", 0.7)).ToList();

        var picked = PairSelector.Select(pairs, [], new());

        Assert.Equal(expected, picked.Count);
        Assert.Equal(["top", "a0", "a1"], picked.Take(3).Select(p => p.NameA));
    }

    [Fact]
    public void CustomOptions()
    {
        PairOutcome[] pairs = [Pair("a", "b", 0.2), Pair("c", "d", 0.9)];

        Assert.Empty(PairSelector.Select(pairs, [], new PairSelectionOptions { MaxPairs = 0, MinSimilarity = 0, MaxSimilarity = 101 }));
        Assert.Equal("a", PairSelector.Select(pairs, [], new PairSelectionOptions { MinSimilarity = 10, MaxSimilarity = 30 }).Single().NameA);
    }

    [Fact]
    public async Task PipelineRequest_CarriesNamesCleanedCodeScoreAndLines()
    {
        var b = Sources.Sum + "print(total([1, 2, 3]))\nprint(total([4]))\n";
        var output = await AnalysisPipeline.RunAsync([new("a", Sources.Sum + "# ghi chú\n"), new("b", b)], null, "python",
            selection: new PairSelectionOptions { MinSimilarity = 0, MaxSimilarity = 101 });

        var request = Assert.Single(output.AiCandidates);
        var pair = Assert.Single(output.Pairs);
        Assert.Equal(("a", "b", "python"), (request.NameA, request.NameB, request.Language));
        Assert.Null(request.TemplateCode);
        Assert.DoesNotContain("ghi chú", request.CodeA);
        Assert.Equal(b, request.CodeB);
        Assert.Equal(Math.Round(pair.Result.Jaccard * 100, 2), request.Similarity);
        Assert.InRange(request.Similarity, 0.01, 99.99);
        Assert.Equal([new LineRange(1, 6)], request.SegmentsA);
        Assert.Equal(pair.Result.SpansB.Count, request.SegmentsB.Count);
        // Code gốc cả lớp (còn comment) đi kèm để AI đếm tần suất
        Assert.Equal([("a", Sources.Sum + "# ghi chú\n"), ("b", b)],
            request.ClassSubmissions!.Select(s => (s.SubmissionId, s.SourceCode)));
    }
}
