using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Tools;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

namespace CodeSimilarity.AiHarness.Tests;

public sealed class ClassFrequencyToolTests
{
    private readonly ClassFrequencyTool _tool = new();

    [Fact]
    public void Count_Cpp_ZeroOneAndMany()
    {
        var session = CreateSession(
            SourceLanguage.Cpp,
            ("s1", "unordered_map<int, int> seen;\nreturn {0, 1};"),
            ("s2", "unordered_map<int, int> seen;\nreturn {1, 2};"),
            ("s3", "vector<pair<int, int>> entries;\nsort(entries.begin(), entries.end());"),
            ("s4", "unordered_map<int, int> seen;\nreturn {2, 3};"));

        var zero = _tool.Count(session, "std::priority_queue<int> pq;");
        Assert.Equal(FrequencyQueryStatus.NotFound, zero.Status);
        Assert.Equal(0, zero.MatchingSubmissionCount);
        Assert.Equal(4, zero.TotalSubmissionCount);
        Assert.Empty(zero.MatchedSubmissionIds);

        var one = _tool.Count(session, "sort(entries.begin(), entries.end());");
        Assert.Equal(FrequencyQueryStatus.Matched, one.Status);
        Assert.Equal(1, one.MatchingSubmissionCount);
        Assert.Equal(0.25, one.FrequencyRatio, precision: 6);
        Assert.Equal(["s3"], one.MatchedSubmissionIds);

        var many = _tool.Count(session, "unordered_map<int, int> seen;");
        Assert.Equal(3, many.MatchingSubmissionCount);
        Assert.Equal(0.75, many.FrequencyRatio, precision: 6);
        Assert.Equal(["s1", "s2", "s4"], many.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_Python_ZeroOneAndMany()
    {
        var session = CreateSession(
            SourceLanguage.Python,
            ("p1", "if n <= 2:\n    return 0\nsieve = bytearray([1]) * n"),
            ("p2", "if n <= 2:\n    return 0\nis_prime = [True] * n"),
            ("p3", "if n < 3:\n    return 0\nsieve = bytearray([1]) * n"));

        Assert.Equal(FrequencyQueryStatus.NotFound, _tool.Count(session, "import heapq").Status);
        Assert.Equal(["p2"], _tool.Count(session, "is_prime = [True] * n").MatchedSubmissionIds);
        Assert.Equal(["p1", "p3"], _tool.Count(session, "sieve = bytearray([1]) * n").MatchedSubmissionIds);
    }

    [Theory]
    [InlineData(SourceLanguage.Cpp, "total += 1;", "total += 1;\ntotal += 1;\ntotal += 1;", "total += 1;\ntotal += 1;")]
    [InlineData(SourceLanguage.Python, "total += 1", "total += 1\ntotal += 1\ntotal += 1", "total += 1\ntotal += 1")]
    public void Count_RepeatedInSameFile_CountsOnce(
        SourceLanguage language,
        string snippet,
        string sub1,
        string sub2)
    {
        var session = CreateSession(language, ("sub-1", sub1), ("sub-2", sub2), ("sub-3", "return 0"));
        var result = _tool.Count(session, snippet);

        Assert.Equal(FrequencyQueryStatus.Matched, result.Status);
        Assert.Equal(2, result.MatchingSubmissionCount);
        Assert.Equal(3, result.TotalSubmissionCount);
        Assert.Equal(["sub-1", "sub-2"], result.MatchedSubmissionIds);
    }

    [Fact]
    public void Prepare_MatchesStatelessCount()
    {
        var session = CreateSession(
            SourceLanguage.Cpp,
            ("s1", "unordered_map<int, int> seen;\nreturn {0, 1};"),
            ("s2", "unordered_map<int, int> seen;\nreturn {1, 2};"),
            ("s3", "return {};"));

        var index = _tool.Prepare(session);
        Assert.Equal(3, index.TotalSubmissionCount);

        var expected = _tool.Count(session, "unordered_map<int, int> seen;");
        var actual = index.Count("unordered_map<int, int> seen;");
        Assert.Equal(expected.ScanId, actual.ScanId);
        Assert.Equal(expected.AssignmentId, actual.AssignmentId);
        Assert.Equal(expected.Language, actual.Language);
        Assert.Equal(expected.MatchMode, actual.MatchMode);
        Assert.Equal(expected.Status, actual.Status);
        Assert.Equal(expected.MatchingSubmissionCount, actual.MatchingSubmissionCount);
        Assert.Equal(expected.TotalSubmissionCount, actual.TotalSubmissionCount);
        Assert.Equal(expected.FrequencyRatio, actual.FrequencyRatio, precision: 6);
        Assert.Equal(expected.MatchedSubmissionIds, actual.MatchedSubmissionIds);

        Assert.Equal(FrequencyQueryStatus.NotFound, index.Count("std::map<int, int> ordered;").Status);
        Assert.Equal(FrequencyQueryStatus.EmptySnippet, index.Count("   ").Status);
    }

    [Theory]
    [InlineData(SourceLanguage.Cpp, "// note\r\nif (it != seen.end()) /* inline */ {\r\n    return { it->second, i };\r\n}\r\n", "if(it!=seen.end()){return{it->second,i};}")]
    [InlineData(SourceLanguage.Python, "# header\r\nif n <= 2:  # base\r\n    return \\\r\n        0\r\n", "if   n<=2:\nreturn 0")]
    public void Count_IgnoresCommentsWhitespaceAndLineBreaks(SourceLanguage language, string code, string query)
    {
        var session = CreateSession(language, ("s1", code));
        Assert.Equal(["s1"], _tool.Count(session, query).MatchedSubmissionIds);
    }

    [Fact]
    public void Count_KeepsCommentMarkersInsideStringsAndTokenBoundaries()
    {
        var cpp = CreateSession(
            SourceLanguage.Cpp,
            ("c1", "string url = \"https://example.com\"; int abc = 1;"),
            ("c2", "string url = \"https:\"; // example.com\nint a = 1;"));

        Assert.Equal(["c1"], _tool.Count(cpp, "string url = \"https://example.com\";").MatchedSubmissionIds);
        Assert.Equal(["c2"], _tool.Count(cpp, "int a").MatchedSubmissionIds);

        var py = CreateSession(
            SourceLanguage.Python,
            ("p1", "tag = \"#not-a-comment\""),
            ("p2", "tag = \"\" #not-a-comment"));
        Assert.Equal(["p1"], _tool.Count(py, "tag = \"#not-a-comment\"").MatchedSubmissionIds);
    }

    [Fact]
    public void Count_NormalizedIdentifier_MatchesRenamedVariables()
    {
        var cpp = CreateSession(
            SourceLanguage.Cpp,
            ("orig", "int need = target - nums[i];"),
            ("renamed", "int diff = goal - arr[pos];"));

        Assert.Equal(1, _tool.Count(cpp, "int need = target - nums[i];", FrequencyMatchMode.NormalizedToken).MatchingSubmissionCount);
        Assert.Equal(["orig", "renamed"], _tool.Count(cpp, "int need = target - nums[i];", FrequencyMatchMode.NormalizedIdentifier).MatchedSubmissionIds);

        var py = CreateSession(
            SourceLanguage.Python,
            ("orig", "for p in range(2, limit):\n    total += flags[p]"),
            ("renamed", "for x in range(2, bound):\n    ans += sieve[x]"));

        Assert.Equal(2, _tool.Count(py, "for p in range(2, limit): total += flags[p]", FrequencyMatchMode.NormalizedIdentifier).MatchingSubmissionCount);
    }

    [Theory]
    [InlineData(SourceLanguage.Cpp, null)]
    [InlineData(SourceLanguage.Cpp, "")]
    [InlineData(SourceLanguage.Cpp, "   \t\r\n  ")]
    [InlineData(SourceLanguage.Cpp, "// only comment\n/* block */")]
    [InlineData(SourceLanguage.Python, "# only comment")]
    public void Count_EmptyOrCommentOnlySnippet_ReturnsEmptySnippet(SourceLanguage language, string? snippet)
    {
        var session = CreateSession(language, ("s1", "return 0"));
        var result = _tool.Count(session, snippet);

        Assert.Equal(FrequencyQueryStatus.EmptySnippet, result.Status);
        Assert.Equal(0, result.MatchingSubmissionCount);
        Assert.Equal(1, result.TotalSubmissionCount);
        Assert.Empty(result.MatchedSubmissionIds);
    }

    [Fact]
    public void Count_HandlesEmptySubmissionsAndInvalidSession()
    {
        var emptyClass = _tool.Count(CreateSession(SourceLanguage.Cpp), "return {};");
        Assert.Equal(FrequencyQueryStatus.EmptySubmissions, emptyClass.Status);
        Assert.Equal(0, emptyClass.TotalSubmissionCount);
        Assert.Equal(0.0, emptyClass.FrequencyRatio);

        var withEmptyFiles = _tool.Count(
            CreateSession(SourceLanguage.Cpp, ("s-empty", ""), ("s-comment", "// todo"), ("s-real", "return {};")),
            "return {};");
        Assert.Equal(3, withEmptyFiles.TotalSubmissionCount);
        Assert.Equal(["s-real"], withEmptyFiles.MatchedSubmissionIds);

        var duplicateIds = CreateSession(SourceLanguage.Cpp, ("dup", "return {};"), ("dup", "return {0, 1};"));
        Assert.Throws<ArgumentException>(() => _tool.Count(duplicateIds, "return {};"));
    }

    [Fact]
    public void CountForSession_IsolatesScanAssignmentAndLanguage()
    {
        var cppCode = "for (int i = 0; i < n; ++i) { sum += i; }";
        var pyCode = "for i in range(n):\n    total += i";
        var sessions = new[]
        {
            CreateSession("scan-A", "assignment-1", SourceLanguage.Cpp, ("a1", cppCode), ("a2", "return 0;")),
            CreateSession("scan-A", "assignment-1", SourceLanguage.Python, ("p1", pyCode), ("p2", pyCode)),
            CreateSession("scan-B", "assignment-1", SourceLanguage.Cpp, ("b1", cppCode), ("b2", cppCode), ("b3", cppCode)),
            CreateSession("scan-A", "assignment-2", SourceLanguage.Cpp, ("c1", cppCode), ("c2", cppCode))
        };

        var cppA1 = _tool.CountForSession(sessions, "scan-A", "assignment-1", SourceLanguage.Cpp, cppCode);
        Assert.Equal(["a1"], cppA1.MatchedSubmissionIds);
        Assert.Equal(2, cppA1.TotalSubmissionCount);
        Assert.Equal(2, _tool.CountForSession(sessions, "scan-A", "assignment-1", SourceLanguage.Python, pyCode).MatchingSubmissionCount);
        Assert.Equal(3, _tool.CountForSession(sessions, "scan-B", "assignment-1", SourceLanguage.Cpp, cppCode).MatchingSubmissionCount);
        Assert.Equal(2, _tool.CountForSession(sessions, "scan-A", "assignment-2", SourceLanguage.Cpp, cppCode).MatchingSubmissionCount);

        Assert.Throws<KeyNotFoundException>(() =>
            _tool.CountForSession(sessions, "scan-missing", "assignment-1", SourceLanguage.Cpp, cppCode));
    }

    [Fact]
    public void Count_Week03CppDatasets_TemplatePairAndSessionIsolation()
    {
        var root = FindRepoRoot();
        var cppRoot = Path.Combine(root, "datasets", "week-03", "cpp");
        var twoSum = LoadSubmissions(cppRoot, "ts-*.cpp");
        var countPrimes = LoadSubmissions(cppRoot, "cp-*.cpp");
        Assert.Equal(10, twoSum.Count);
        Assert.Equal(15, countPrimes.Count);

        var template = File.ReadAllText(Path.Combine(root, "datasets", "code_templates", "templates", "1-two-sum.cpp"));
        var tsSession = new ScanSessionContext("scan-w3", "1-two-sum", SourceLanguage.Cpp, template, twoSum);
        var cpSession = new ScanSessionContext("scan-w3", "204-count-primes", SourceLanguage.Cpp, null, countPrimes);

        var index = _tool.Prepare(tsSession);
        Assert.Equal(10, index.Count("vector<int> twoSum(vector<int>& nums, int target)").MatchingSubmissionCount);
        Assert.Equal(["ts-copy-06-level-1", "ts-orig-01"], index.Count("int need = target - nums[i];").MatchedSubmissionIds);
        Assert.Equal(
            ["ts-copy-06-level-1", "ts-copy-07-level-2", "ts-orig-01", "ts-orig-02"],
            _tool.Count(tsSession, "int need = target - nums[i];", FrequencyMatchMode.NormalizedIdentifier).MatchedSubmissionIds);

        var sessions = new[] { cpSession, tsSession };
        Assert.Equal(7, _tool.CountForSession(sessions, "scan-w3", "204-count-primes", SourceLanguage.Cpp, "class Solution {").MatchingSubmissionCount);
        Assert.Equal(10, _tool.CountForSession(sessions, "scan-w3", "1-two-sum", SourceLanguage.Cpp, "class Solution {").MatchingSubmissionCount);
    }

    [Fact]
    public void Count_Week03PythonTwoSumDataset()
    {
        var root = FindRepoRoot();
        var submissions = LoadSubmissions(Path.Combine(root, "datasets", "week-03", "python"), "two-sum-*.py");
        Assert.Equal(5, submissions.Count);

        var template = File.ReadAllText(Path.Combine(root, "datasets", "code_templates", "templates", "1-two-sum.py"));
        var index = _tool.Prepare(new ScanSessionContext("w3-py", "1-two-sum", SourceLanguage.Python, template, submissions));

        Assert.Equal(["two-sum-01", "two-sum-04", "two-sum-06"], index.Count("def twoSum(self, nums: List[int], target: int) -> List[int]:").MatchedSubmissionIds);
        Assert.Equal(["two-sum-04", "two-sum-06"], index.Count("prevMap = {}\nfor i, n in enumerate(nums):\n    diff = target - n").MatchedSubmissionIds);
        Assert.Equal(FrequencyQueryStatus.NotFound, index.Count("hash_nums = {}").Status);
    }

    private static ScanSessionContext CreateSession(SourceLanguage language, params (string Id, string Code)[] submissions) =>
        CreateSession("scan-test", "assign-test", language, submissions);

    private static ScanSessionContext CreateSession(
        string scanId,
        string assignmentId,
        SourceLanguage language,
        params (string Id, string Code)[] submissions) =>
        new(scanId, assignmentId, language, null,
            submissions.Select(item => new Submission(item.Id, item.Code)).ToList());

    internal static List<Submission> LoadSubmissions(string folder, string pattern) =>
        Directory.GetFiles(Path.Combine(folder, "original"), pattern)
            .Concat(Directory.GetFiles(Path.Combine(folder, "copied"), pattern))
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => new Submission(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path)))
            .ToList();

    internal static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "datasets")) &&
                Directory.Exists(Path.Combine(dir.FullName, "srcs")))
                return dir.FullName;
        }

        throw new DirectoryNotFoundException("Repository root not found.");
    }
}
