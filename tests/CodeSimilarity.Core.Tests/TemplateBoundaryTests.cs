using CodeSimilarity.Api.Services;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Core.Tests;

public class TemplateBoundaryTests
{
    private static readonly string Dataset = Path.GetFullPath("../../../../../dataset/cplusplus", AppContext.BaseDirectory);

    [Fact]
    public void Boundaries_UseDirectBracesWithoutChangingTokens()
    {
        const string code = "class A { public: void f() { if (x) {} } };";
        var source = Tokenizer.TokenizeWithImports(code, "cpp");
        Assert.Equal(Tokenizer.Tokenize(code, "cpp"), source.Tokens);
        var outer = Assert.Single(source.Boundaries);
        Assert.Equal(";", source.Tokens[outer.End].Text);
        var body = outer.Body!;
        var method = body.Members.Single(n => n.Type == "function_definition").Body!;
        Assert.Equal(code.IndexOf("{ if"), source.Tokens[method.OpenBrace].Column);
        Assert.Equal(code.IndexOf("} };"), source.Tokens[method.CloseBrace].Column);
        Assert.Equal(code.LastIndexOf('}'), source.Tokens[body.CloseBrace].Column);
    }

    [Theory]
    [InlineData("1.cpp")]
    [InlineData("2.cpp")]
    public void HappyNumber_KeepsBodyAndExtraMethods(string file)
    {
        var folder = Path.Combine(Dataset, "test_template_code", "happy_number");
        var template = File.ReadAllText(Path.Combine(folder, "template.cpp"));
        var code = File.ReadAllText(Path.Combine(folder, file));
        var expected = code.Split('\n');
        foreach (var i in new[] { 0, 1, 2, 14, Array.FindLastIndex(expected, line => line.Contains("};")) })
            expected[i] = new string(' ', expected[i].TrimEnd('\r').Length) + (expected[i].EndsWith('\r') ? "\r" : "");
        Assert.Equal(string.Join('\n', expected), AnalysisPipeline.CleanForDisplay(code, template, "cpp"));
    }

    [Fact]
    public void BrowserHistory_ReplacedReturnsKeepStudentBlocks()
    {
        var folder = Path.Combine(Dataset, "problem_1");
        var template = File.ReadAllText(Path.Combine(folder, "template.cpp"));
        var code = File.ReadAllText(Path.Combine(folder, "submissions", "chatgpt_sub.cpp"));
        var display = AnalysisPipeline.CleanForDisplay(code, template, "cpp");
        Assert.DoesNotContain("string back()", display);
        Assert.DoesNotContain("string forward()", display);
        Assert.Contains("return pages[current - 1];", display);
        Assert.Contains("return \"\";", display);
        Assert.DoesNotContain("int main()", display);
        Assert.Contains("#include <algorithm>", display);
    }

    [Fact]
    public void IdenticalRepeatedStatementsAreRemoved()
    {
        const string template = "void f() { tick(); tick(); }";
        Assert.True(string.IsNullOrWhiteSpace(AnalysisPipeline.CleanForDisplay(template, template, "cpp")));
    }

    [Theory]
    [InlineData("int sum(int a, int b) { $ }", "return a + b;")]
    [InlineData("using namespace std; void f() { $ }", "if (ok) { run(); }")]
    [InlineData("using namespace std; void f() { $ } void g() {}", "int a = 1;")]
    [InlineData("class A { public: void f() { $ } };", "if (x) { run(); } else { stop(); }")]
    [InlineData("class Solution { public: bool isHappy(int n) { $ } };", "while (n) { if (n == 1) { return true; } --n; }")]
    [InlineData("struct A { void f() { $ } };", "for (;;) { break; }")]
    [InlineData("class A { public: void f() { $ } };", "const char* s = \"}\";")]
    [InlineData("class A { public: $ void f() {} };", "void extra() { if (x) {} }")]
    [InlineData("class A { public: int f(int x) { $ return 0; } };", "if (x) { return 0; }")]
    [InlineData("class A { public: void f() {} }; $", "class B { public: void f() {} };")]
    public void OnlyTemplateTokensAreRemoved(string frame, string added)
    {
        var code = frame.Replace("$", added);
        var display = AnalysisPipeline.CleanForDisplay(code, frame.Replace("$", ""), "cpp");
        Assert.Equal(added.PadLeft(frame.IndexOf('$') + added.Length).PadRight(code.Length), display);
    }

    [Theory]
    [InlineData("int sum(int a, int b) {", "int sum(int a, int b) { return a + b;")]
    [InlineData("int sum(int a, int b) {}", "int sum(int a, int b) { return a + b;")]
    [InlineData("int sum(int a, int b) {}", "int sum(int a, int b) {} int sum(int a, int b) {}")]
    [InlineData("int sum(int a, int b) {}", "int sum(int a, long b) { return a + b; }")]
    [InlineData("int sum(int a, int b) {}", "class A { int sum(int a, int b) { return a + b; } };")]
    [InlineData("int sum(int a, int b) {}", "namespace A { int sum(int a, int b) { return a + b; } }")]
    [InlineData("#include <vector>\nint sum(int a, int b) {}", "namespace A { int sum(int a, int b) { return a + b; } }")]
    public void UncertainFrameIsPreserved(string template, string code)
    {
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, template, "cpp"));
    }
}
