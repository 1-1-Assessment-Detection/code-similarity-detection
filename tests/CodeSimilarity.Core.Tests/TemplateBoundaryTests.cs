using CodeSimilarity.Api.Services;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Core.Tests;

public class TemplateBoundaryTests
{
    internal const string Header = "void g(int n, int& x, int& y) {";
    internal const string Loop = "for (int i = 0; i < n; i++) x += i;";
    internal const string Frame = Header + Loop + "}";

    [Theory]
    [InlineData("namespace Student {", "}")]
    [InlineData("namespace A { namespace B {", "}}")]
    [InlineData("inline namespace A {", "}")]
    [InlineData("namespace {", "}")]
    [InlineData("namespace A { void g(int x){++x;} ", "}")]
    public void NamespaceWrapper_KeepsScopeAndOverloads(string prefix, string suffix)
    {
        var code = prefix + Header + Loop + "y++;}" + suffix;
        var display = AnalysisPipeline.CleanForDisplay(code, Frame, "cpp");
        Assert.Equal(prefix + new string(' ', Header.Length + Loop.Length) + "y++; " + suffix, display);
    }

    [Theory]
    [InlineData("namespace A {" + Frame + "} namespace B {" + Frame + "}")]
    [InlineData("class Other { public: " + Frame + " };")]
    [InlineData("namespace A {void g(long n, int& x, int& y) {" + Loop + "}}")]
    [InlineData("namespace A {" + Header + "if(n){" + Loop + "}}}")]
    public void NamespaceWrapper_UnverifiedFunctionStaysIntact(string code)
    {
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, Frame, "cpp"));
    }

    [Fact]
    public void NamespaceWrapper_PrefersGlobalFunction()
    {
        const string other = "namespace B {" + Frame + "}";
        Assert.Equal(other, AnalysisPipeline.CleanForDisplay(Frame + other, Frame, "cpp").Trim());
    }

    [Fact]
    public void NamespaceWrapper_RequiresAllTemplateStatements()
    {
        const string code = "namespace A {void f(){first(); student();}}";
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, "void f(){first(); second();}", "cpp"));
    }

    [Fact]
    public void MissingClose_KeepsRealStatementsWithoutInventingTokens()
    {
        const string code = Header + Loop + "if(n){ y++; }";
        var source = Tokenizer.TokenizeWithImports(code, "cpp");
        Assert.True(source.HasSyntaxError);
        Assert.Equal(Tokenizer.Tokenize(code, "cpp"), source.Tokens);
        var body = Assert.Single(source.Boundaries).Body;
        Assert.NotNull(body);
        Assert.Null(body.CloseBrace);
        Assert.Contains((source.Tokens.Count, 0), source.ErrorRanges);
        Assert.Equal(["for_statement", "if_statement"], body.Members.Select(n => n.Type));
    }

    [Theory]
    [InlineData(Frame + "\nvoid broken(", "function_definition")]
    [InlineData(Header + "\nif(n){{{{ y++;\n" + Loop + "\n}", "for_statement")]
    [InlineData(Header + Loop + "\n/* {{{\n}", "for_statement")]
    public void ErrorNode_PreservesValidPartsAndTokenOrder(string code, string expected)
    {
        var source = Tokenizer.TokenizeWithImports(code, "cpp");
        Assert.True(source.HasSyntaxError);
        Assert.Equal(Tokenizer.Tokenize(code, "cpp"), source.Tokens);
        Assert.Contains(source.Boundaries, n => n.Type == expected);
    }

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
        Assert.Equal(code.IndexOf("} };"), source.Tokens[method.CloseBrace!.Value].Column);
        Assert.Equal(code.LastIndexOf('}'), source.Tokens[body.CloseBrace!.Value].Column);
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
