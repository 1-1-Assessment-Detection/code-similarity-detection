using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Tools;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

namespace CodeSimilarity.AiHarness.Tests;

public sealed class ClassFrequencyToolTests
{
    private readonly ClassFrequencyTool _tool = new();

    // --- Core frequency counts (0, 1, many, repeated in same file, prepared index) ---

    [Fact]
    public void Count_Cpp_FrequencyZeroOneAndMany_ReturnsExactDocumentCounts()
    {
        var session = CreateSession(
            SourceLanguage.Cpp,
            ("s1", "unordered_map<int, int> seen;\nreturn {0, 1};"),
            ("s2", "unordered_map<int, int> seen;\nreturn {1, 2};"),
            ("s3", "vector<pair<int, int>> entries;\nsort(entries.begin(), entries.end());"),
            ("s4", "unordered_map<int, int> seen;\nreturn {2, 3};"));

        var zero = _tool.Count(session, "std::priority_queue<int> pq;");
        Assert.Equal(FrequencyQueryStatus.NotFound, zero.Status);
        Assert.Equal(SourceLanguage.Cpp, zero.Language);
        Assert.Equal(0, zero.MatchingSubmissionCount);
        Assert.Equal(4, zero.TotalSubmissionCount);
        Assert.Equal(0.0, zero.FrequencyRatio);
        Assert.Empty(zero.MatchedSubmissionIds);

        var one = _tool.Count(session, "sort(entries.begin(), entries.end());");
        Assert.Equal(FrequencyQueryStatus.Matched, one.Status);
        Assert.Equal(1, one.MatchingSubmissionCount);
        Assert.Equal(0.25, one.FrequencyRatio, precision: 6);
        Assert.Equal(["s3"], one.MatchedSubmissionIds);

        var many = _tool.Count(session, "unordered_map<int, int> seen;");
        Assert.Equal(FrequencyQueryStatus.Matched, many.Status);
        Assert.Equal(3, many.MatchingSubmissionCount);
        Assert.Equal(0.75, many.FrequencyRatio, precision: 6);
        Assert.Equal(["s1", "s2", "s4"], many.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_Python_FrequencyZeroOneAndMany_ReturnsExactDocumentCounts()
    {
        var session = CreateSession(
            SourceLanguage.Python,
            ("p1", "if n <= 2:\n    return 0\nsieve = bytearray([1]) * n"),
            ("p2", "if n <= 2:\n    return 0\nis_prime = [True] * n"),
            ("p3", "if n < 3:\n    return 0\nsieve = bytearray([1]) * n"));

        Assert.Equal(FrequencyQueryStatus.NotFound, _tool.Count(session, "import heapq").Status);

        var one = _tool.Count(session, "is_prime = [True] * n");
        Assert.Equal(1, one.MatchingSubmissionCount);
        Assert.Equal(["p2"], one.MatchedSubmissionIds);

        var many = _tool.Count(session, "sieve = bytearray([1]) * n");
        Assert.Equal(2, many.MatchingSubmissionCount);
        Assert.Equal(["p1", "p3"], many.MatchedSubmissionIds);
    }

    [Theory]
    [InlineData(SourceLanguage.Cpp, "total += 1;", "total += 1;\ntotal += 1;\ntotal += 1;", "total += 1;\ntotal += 1;")]
    [InlineData(SourceLanguage.Python, "total += 1", "total += 1\ntotal += 1\ntotal += 1", "total += 1\ntotal += 1")]
    public void Count_RepeatedOccurrencesInSameSubmission_CountsEachSubmissionOnce(
        SourceLanguage language,
        string snippet,
        string submission1,
        string submission2)
    {
        var session = CreateSession(
            language,
            ("sub-1", submission1),
            ("sub-2", submission2),
            ("sub-3", "return 0"));

        var result = _tool.Count(session, snippet);

        Assert.Equal(FrequencyQueryStatus.Matched, result.Status);
        Assert.Equal(2, result.MatchingSubmissionCount);
        Assert.Equal(3, result.TotalSubmissionCount);
        Assert.Equal(["sub-1", "sub-2"], result.MatchedSubmissionIds);
    }

    [Fact]
    public void Prepare_PreTokenizedIndex_MatchesStatelessCountAcrossMultipleLookups()
    {
        var session = CreateSession(
            SourceLanguage.Cpp,
            ("s1", "unordered_map<int, int> seen;\nreturn {0, 1};"),
            ("s2", "unordered_map<int, int> seen;\nreturn {1, 2};"),
            ("s3", "return {};"));

        var index = _tool.Prepare(session);
        Assert.Equal(3, index.TotalSubmissionCount);

        var seenFreq = index.Count("unordered_map<int, int> seen;");
        Assert.Equal(_tool.Count(session, "unordered_map<int, int> seen;"), seenFreq);
        Assert.Equal(2, seenFreq.MatchingSubmissionCount);
        Assert.Equal(FrequencyQueryStatus.NotFound, index.Count("std::map<int, int> ordered;").Status);
        Assert.Equal(FrequencyQueryStatus.EmptySnippet, index.Count("   ").Status);
    }

    // --- Normalization, comments, string literals, and identifier matching ---

    [Fact]
    public void Count_Cpp_IgnoresCommentsWhitespaceLineContinuationAndCrlf()
    {
        var session = CreateSession(
            SourceLanguage.Cpp,
            ("c1", "// spliced comment \\\r\nskipped_call();\r\nif (it != seen.end()) /* inline */ {\r\n    return { it->second, i };\r\n}\r\n"));

        var matched = _tool.Count(session, "if(it!=seen.end()){return{it->second,i};}");
        Assert.Equal(1, matched.MatchingSubmissionCount);
        Assert.Equal(["c1"], matched.MatchedSubmissionIds);

        var skipped = _tool.Count(session, "skipped_call();");
        Assert.Equal(FrequencyQueryStatus.NotFound, skipped.Status);
    }

    [Fact]
    public void Count_Python_IgnoresCommentsWhitespaceAndLineContinuation()
    {
        var session = CreateSession(
            SourceLanguage.Python,
            ("py1", "# header comment\r\nif n <= 2:  # base case\r\n    return \\\r\n        0\r\n"));

        var result = _tool.Count(session, "if   n<=2:\nreturn 0");

        Assert.Equal(1, result.MatchingSubmissionCount);
        Assert.Equal(["py1"], result.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_PreservesCommentMarkersInsideStringLiterals()
    {
        var cppSession = CreateSession(
            SourceLanguage.Cpp,
            ("c1", "string url = \"https://example.com\";"),
            ("c2", "string url = \"https:\"; // example.com"));

        var cppResult = _tool.Count(cppSession, "string url = \"https://example.com\";");
        Assert.Equal(["c1"], cppResult.MatchedSubmissionIds);

        var pySession = CreateSession(
            SourceLanguage.Python,
            ("p1", "tag = \"#not-a-comment\""),
            ("p2", "tag = \"\" #not-a-comment"));

        var pyResult = _tool.Count(pySession, "tag = \"#not-a-comment\"");
        Assert.Equal(["p1"], pyResult.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_HexAdditionRawStringsAndFourQuoteTripleStrings_TokenizedAccurately()
    {
        var cppSession = CreateSession(
            SourceLanguage.Cpp,
            ("h1", "int v = 0x1E+a; double d = 1e-5; auto s = R\"(// keep)\";"),
            ("h2", "int v = 0x1E + a; double d = 1e-5; auto s = R\"(// keep)\";"));

        Assert.Equal(2, _tool.Count(cppSession, "0x1E + a").MatchingSubmissionCount);
        Assert.Equal(2, _tool.Count(cppSession, "R\"(// keep)\"").MatchingSubmissionCount);

        var pySession = CreateSession(
            SourceLanguage.Python,
            ("t1", "doc = \"\"\"say \"hi\"\"\"\" \nanswer = 42"),
            ("t2", "doc = \"\"\"other\"\"\"\nanswer = 42"));

        var afterTriple = _tool.Count(pySession, "answer = 42");
        Assert.Equal(["t1", "t2"], afterTriple.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_RespectsTokenBoundaries()
    {
        var session = CreateSession(
            SourceLanguage.Cpp,
            ("c1", "int abc = 1;"),
            ("c2", "int a = 1;"));

        var result = _tool.Count(session, "int a");
        Assert.Equal(["c2"], result.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_NormalizedIdentifierMode_MatchesRenamedVariablesInCppAndPython()
    {
        var cppSession = CreateSession(
            SourceLanguage.Cpp,
            ("orig", "int need = target - nums[i];"),
            ("renamed", "int diff = goal - arr[pos];"));

        Assert.Equal(1, _tool.Count(cppSession, "int need = target - nums[i];", FrequencyMatchMode.NormalizedToken).MatchingSubmissionCount);

        var idMode = _tool.Count(cppSession, "int need = target - nums[i];", FrequencyMatchMode.NormalizedIdentifier);
        Assert.Equal(["orig", "renamed"], idMode.MatchedSubmissionIds);

        var pySession = CreateSession(
            SourceLanguage.Python,
            ("orig", "for p in range(2, limit):\n    total += flags[p]"),
            ("renamed", "for x in range(2, bound):\n    ans += sieve[x]"));

        Assert.Equal(2, _tool.Count(pySession, "for p in range(2, limit): total += flags[p]", FrequencyMatchMode.NormalizedIdentifier).MatchingSubmissionCount);
    }

    // --- Empty, BOM, and invalid inputs ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t\r\n  ")]
    [InlineData("// only comment\n/* block comment */")]
    public void Count_Cpp_EmptyOrCommentOnlySnippet_ReturnsEmptySnippetStatus(string? snippet)
    {
        var session = CreateSession(SourceLanguage.Cpp, ("s1", "int x = 1;"), ("s2", "int y = 2;"));

        var result = _tool.Count(session, snippet);

        Assert.Equal(FrequencyQueryStatus.EmptySnippet, result.Status);
        Assert.Equal(0, result.MatchingSubmissionCount);
        Assert.Equal(2, result.TotalSubmissionCount);
        Assert.Empty(result.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_Python_CommentOnlySnippet_ReturnsEmptySnippetStatus()
    {
        var session = CreateSession(SourceLanguage.Python, ("p1", "return 0"));

        var result = _tool.Count(session, "# only comment\n   # second comment");

        Assert.Equal(FrequencyQueryStatus.EmptySnippet, result.Status);
        Assert.Equal(0, result.MatchingSubmissionCount);
    }

    [Fact]
    public void Count_EmptySubmissions_ReturnsEmptySubmissionsStatus()
    {
        var session = CreateSession(SourceLanguage.Cpp);

        var result = _tool.Count(session, "return {};");

        Assert.Equal(FrequencyQueryStatus.EmptySubmissions, result.Status);
        Assert.Equal(0, result.MatchingSubmissionCount);
        Assert.Equal(0, result.TotalSubmissionCount);
        Assert.Equal(0.0, result.FrequencyRatio);
    }

    [Fact]
    public void Count_SubmissionWithEmptyOrCommentOnlyCodeAndBomSnippet_HandlesSafely()
    {
        var session = CreateSession(
            SourceLanguage.Cpp,
            ("s-empty", ""),
            ("s-comment", "// nothing implemented yet"),
            ("s-real", "return {};"));

        var result = _tool.Count(session, "\uFEFFreturn {};");

        Assert.Equal(FrequencyQueryStatus.Matched, result.Status);
        Assert.Equal(3, result.TotalSubmissionCount);
        Assert.Equal(["s-real"], result.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_DuplicateSubmissionIds_ThrowsArgumentException()
    {
        var session = CreateSession(SourceLanguage.Cpp, ("dup", "return {};"), ("dup", "return {0, 1};"));

        Assert.Throws<ArgumentException>(() => _tool.Count(session, "return {};"));
    }

    // --- Session, assignment, and language isolation ---

    [Fact]
    public void CountForSession_IsolatesDifferentScansAssignmentsAndLanguages()
    {
        var sharedCpp = "for (int i = 0; i < n; ++i) { sum += i; }";
        var sharedPy = "for i in range(n):\n    total += i";
        var sessions = new[]
        {
            CreateSession("scan-A", "assignment-1", SourceLanguage.Cpp, ("a1", sharedCpp), ("a2", "return 0;")),
            CreateSession("scan-A", "assignment-1", SourceLanguage.Python, ("p1", sharedPy), ("p2", sharedPy)),
            CreateSession("scan-B", "assignment-1", SourceLanguage.Cpp, ("b1", sharedCpp), ("b2", sharedCpp), ("b3", sharedCpp)),
            CreateSession("scan-A", "assignment-2", SourceLanguage.Cpp, ("c1", sharedCpp), ("c2", sharedCpp))
        };

        var cppA1 = _tool.CountForSession(sessions, "scan-A", "assignment-1", SourceLanguage.Cpp, sharedCpp);
        Assert.Equal(["a1"], cppA1.MatchedSubmissionIds);
        Assert.Equal(2, cppA1.TotalSubmissionCount);

        var pyA1 = _tool.CountForSession(sessions, "scan-A", "assignment-1", SourceLanguage.Python, sharedPy);
        Assert.Equal(2, pyA1.MatchingSubmissionCount);
        Assert.Equal(SourceLanguage.Python, pyA1.Language);

        Assert.Equal(3, _tool.CountForSession(sessions, "scan-B", "assignment-1", SourceLanguage.Cpp, sharedCpp).MatchingSubmissionCount);
        Assert.Equal(2, _tool.CountForSession(sessions, "scan-A", "assignment-2", SourceLanguage.Cpp, sharedCpp).MatchingSubmissionCount);

        Assert.Throws<KeyNotFoundException>(() =>
            _tool.CountForSession(sessions, "scan-missing", "assignment-1", SourceLanguage.Cpp, sharedCpp));
    }

    // --- Real Week 3 datasets (C++ and Python) ---

    [Fact]
    public void Count_RealWeek03TwoSumCppDataset_DistinguishesTemplateFromPairSpecificCode()
    {
        var repoRoot = FindRepoRoot();
        var submissions = LoadSubmissions(Path.Combine(repoRoot, "datasets", "week-03", "cpp"), "ts-*.cpp");
        Assert.Equal(10, submissions.Count);

        var template = File.ReadAllText(Path.Combine(repoRoot, "datasets", "code_templates", "templates", "1-two-sum.cpp"));
        var session = new ScanSessionContext("week03-cpp-twosum", "1-two-sum", SourceLanguage.Cpp, template, submissions);
        var index = _tool.Prepare(session);

        var templateFreq = index.Count("vector<int> twoSum(vector<int>& nums, int target)");
        Assert.Equal(10, templateFreq.MatchingSubmissionCount);
        Assert.Equal(1.0, templateFreq.FrequencyRatio, precision: 6);

        var pairSpecificFreq = index.Count("int need = target - nums[i];");
        Assert.Equal(["ts-copy-06-level-1", "ts-orig-01"], pairSpecificFreq.MatchedSubmissionIds);

        var structuralFreq = _tool.Count(session, "int need = target - nums[i];", FrequencyMatchMode.NormalizedIdentifier);
        Assert.Equal(["ts-copy-06-level-1", "ts-copy-07-level-2", "ts-orig-01", "ts-orig-02"], structuralFreq.MatchedSubmissionIds);
    }

    [Fact]
    public void CountForSession_RealWeek03CountPrimesAndTwoSum_DoNotLeakAcrossProblems()
    {
        var cppRoot = Path.Combine(FindRepoRoot(), "datasets", "week-03", "cpp");
        var countPrimes = LoadSubmissions(cppRoot, "cp-*.cpp");
        var twoSum = LoadSubmissions(cppRoot, "ts-*.cpp");
        Assert.Equal(15, countPrimes.Count);
        Assert.Equal(10, twoSum.Count);

        var sessions = new[]
        {
            new ScanSessionContext("scan-w3", "204-count-primes", SourceLanguage.Cpp, null, countPrimes),
            new ScanSessionContext("scan-w3", "1-two-sum", SourceLanguage.Cpp, null, twoSum)
        };

        var cpResult = _tool.CountForSession(sessions, "scan-w3", "204-count-primes", SourceLanguage.Cpp, "class Solution {");
        var tsResult = _tool.CountForSession(sessions, "scan-w3", "1-two-sum", SourceLanguage.Cpp, "class Solution {");

        Assert.Equal(15, cpResult.TotalSubmissionCount);
        Assert.Equal(7, cpResult.MatchingSubmissionCount);
        Assert.Equal(10, tsResult.TotalSubmissionCount);
        Assert.Equal(10, tsResult.MatchingSubmissionCount);
    }

    [Fact]
    public void Count_RealWeek03PythonTwoSumDataset_MatchesSharedHeaderCopyPairAndIgnoresCommentedCode()
    {
        var repoRoot = FindRepoRoot();
        var submissions = LoadSubmissions(Path.Combine(repoRoot, "datasets", "week-03", "python"), "two-sum-*.py");
        Assert.Equal(5, submissions.Count);

        var template = File.ReadAllText(Path.Combine(repoRoot, "datasets", "code_templates", "templates", "1-two-sum.py"));
        var index = _tool.Prepare(new ScanSessionContext("week03-py-twosum", "1-two-sum", SourceLanguage.Python, template, submissions));

        Assert.Equal(["two-sum-01", "two-sum-04", "two-sum-06"], index.Count("def twoSum(self, nums: List[int], target: int) -> List[int]:").MatchedSubmissionIds);
        Assert.Equal(["two-sum-04", "two-sum-06"], index.Count("prevMap = {}\nfor i, n in enumerate(nums):\n    diff = target - n").MatchedSubmissionIds);
        Assert.Equal(FrequencyQueryStatus.NotFound, index.Count("hash_nums = {}").Status);
    }

    private static ScanSessionContext CreateSession(
        SourceLanguage language,
        params (string Id, string Code)[] submissions) =>
        CreateSession("scan-test", "assign-test", language, submissions);

    private static ScanSessionContext CreateSession(
        string scanId,
        string assignmentId,
        SourceLanguage language,
        params (string Id, string Code)[] submissions) =>
        new(scanId, assignmentId, language, null,
            submissions.Select(item => new Submission(item.Id, item.Code)).ToList());

    private static List<Submission> LoadSubmissions(string datasetFolder, string searchPattern) =>
        Directory.GetFiles(Path.Combine(datasetFolder, "original"), searchPattern)
            .Concat(Directory.GetFiles(Path.Combine(datasetFolder, "copied"), searchPattern))
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => new Submission(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path)))
            .ToList();

    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "datasets")) &&
                Directory.Exists(Path.Combine(current.FullName, "srcs")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root from test base directory.");
    }
}
