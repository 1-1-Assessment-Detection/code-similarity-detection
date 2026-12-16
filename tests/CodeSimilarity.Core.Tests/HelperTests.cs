using System.Text;
using CodeSimilarity.CodeTokenizer;
using CodeSimilarity.Helper;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Core.Tests;

/// <summary>H01: xóa comment.</summary>
public class CommentStripperTests
{
    private static string Sp(string s) => new(' ', s.Length);

    [Fact]
    public void Cpp_LineAndBlockComments_BecomeSpaces_KeepingLineBreaks()
    {
        const string source = "int a; // note\r\nint /* x\r\ny */ b;";
        var expected = "int a; " + Sp("// note") + "\r\nint " + Sp("/* x") + "\r\n" + Sp("y */") + " b;";

        Assert.Equal(expected, CommentStripper.Strip(source, CommentSyntax.CStyle));
    }

    [Theory]
    [InlineData("auto u = \"https://x.dev/a\";")]
    [InlineData("auto s = \"/* not a comment */\";")]
    [InlineData("auto q = \"say \\\"// hi\\\"\";")]
    [InlineData("char c = '\"'; char d = '/';")]
    [InlineData("auto r = R\"xy(// keep )\" /* keep */)xy\";")]
    public void Cpp_CommentMarkersInsideLiterals_AreKept(string source)
    {
        Assert.Equal(source, CommentStripper.Strip(source, CommentSyntax.CStyle));
    }

    [Fact]
    public void Cpp_CommentAfterRawString_IsStripped()
    {
        const string code = "auto r = R\"(//a)\"; ";
        Assert.Equal(code + Sp("// b"), CommentStripper.Strip(code + "// b", CommentSyntax.CStyle));
    }

    [Fact]
    public void Cpp_UnterminatedBlockComment_BlanksToEnd()
    {
        Assert.Equal("a; " + Sp("/* bc") + "\n  ", CommentStripper.Strip("a; /* bc\nde", CommentSyntax.CStyle));
    }

    [Fact]
    public void Cpp_UnterminatedString_StopsAtEndOfLine()
    {
        var stripped = CommentStripper.Strip("x = \"abc\ny; // z", CommentSyntax.CStyle);
        Assert.Equal("x = \"abc\ny; " + Sp("// z"), stripped);
    }

    [Theory]
    [InlineData("auto r = R\"a b(x)a b\"; ")] // delimiter có khoảng trắng: không phải raw string
    [InlineData("auto r = R\"(x; ")]          // raw string không đóng
    public void Cpp_InvalidRawString_IsTreatedAsNormalString(string code)
    {
        var stripped = CommentStripper.Strip(code + "\n// c", CommentSyntax.CStyle);
        Assert.Equal(code + "\n" + Sp("// c"), stripped);
    }

    [Theory]
    [InlineData("s = \"# not a comment\"")]
    [InlineData("s = '''\n# inside\n'''")]
    [InlineData("s = \"\"\"doc \\\"\"\" # still\n\"\"\"")]
    [InlineData("s = 'it\\'s # here'")]
    public void Python_HashInsideStrings_IsKept(string source)
    {
        Assert.Equal(source, CommentStripper.Strip(source, CommentSyntax.Python));
    }

    [Fact]
    public void Python_CommentsIncludingLastLine_AreBlanked()
    {
        var stripped = CommentStripper.Strip("x = 1  # a\r\n# b", CommentSyntax.Python);
        Assert.Equal("x = 1  " + Sp("# a") + "\r\n" + Sp("# b"), stripped);
    }

    [Theory]
    [InlineData("s = '''abc # x")]
    [InlineData("s = \"abc # x")]
    public void Python_UnterminatedString_DoesNotThrowOrChange(string source)
    {
        Assert.Equal(source, CommentStripper.Strip(source, CommentSyntax.Python));
    }

    [Fact]
    public void Strip_EmptyAndList_KeepOrder()
    {
        Assert.Equal("", CommentStripper.Strip("", CommentSyntax.CStyle));
        Assert.Equal(["a " + Sp("//1"), "", "b"],
            CommentStripper.Strip(["a //1", "", "b"], CommentSyntax.CStyle));
    }
}

/// <summary>H02: mã băm và nhóm trùng.</summary>
public class ContentHasherTests
{
    private const string EmptySha = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

    [Fact]
    public void TextHash_IsLowerHexSha256_AndIgnoresWhitespace()
    {
        Assert.Equal(EmptySha, ContentHasher.Hash(""));
        Assert.Equal(EmptySha, ContentHasher.Hash(" \r\n\t"));
        Assert.Matches("^[0-9a-f]{64}$", ContentHasher.Hash("int a;"));
        Assert.Equal(ContentHasher.Hash("int a;"), ContentHasher.Hash("  int\r\n a ;"));
        Assert.NotEqual(ContentHasher.Hash("int a;"), ContentHasher.Hash("int b;"));
    }

    [Fact]
    public void TokenHash_IgnoresNames_ButNotLiteralsOrBoundaries()
    {
        static List<Token> Py(string code) => Tokenizer.Tokenize(code, "python");

        Assert.Equal(ContentHasher.Hash(Py("a = b + 1")), ContentHasher.Hash(Py("x = y + 1")));
        Assert.NotEqual(ContentHasher.Hash(Py("a = b + 1")), ContentHasher.Hash(Py("a = b + 2")));
        Assert.NotEqual(ContentHasher.Hash(TestTokens.Of("ab", "c")), ContentHasher.Hash(TestTokens.Of("a", "bc")));
        Assert.Equal(EmptySha, ContentHasher.Hash(new List<Token>()));
    }

    [Fact]
    public void FindDuplicateGroups_Text_ReturnsOnlyGroupsOfTwoOrMore()
    {
        Assert.Empty(ContentHasher.FindDuplicateGroups(new Dictionary<string, string>()));
        Assert.Empty(ContentHasher.FindDuplicateGroups(new Dictionary<string, string> { ["a"] = "x" }));

        var groups = ContentHasher.FindDuplicateGroups(new Dictionary<string, string>
        {
            ["a"] = "x = 1", ["b"] = "x=1", ["c"] = "y = 2", ["d"] = "y=2", ["e"] = "z",
        });

        Assert.Equal(2, groups.Count);
        Assert.Equal(["a", "b"], groups[ContentHasher.Hash("x=1")]);
        Assert.Equal(["c", "d"], groups[ContentHasher.Hash("y=2")]);
    }

    [Fact]
    public void FindDuplicateGroups_Tokens_GroupsRenamedCopies()
    {
        static IReadOnlyList<Token> Py(string code) => Tokenizer.Tokenize(code, "python");

        var groups = ContentHasher.FindDuplicateGroups(new Dictionary<string, IReadOnlyList<Token>>
        {
            ["a"] = Py("a = 1"), ["b"] = Py("b = 1"), ["c"] = Py("c = 2"),
        });

        Assert.Equal(["a", "b"], Assert.Single(groups).Value);
    }
}

/// <summary>H03, H04: che template và ghép với xóa comment.</summary>
public class TemplateMaskerTests
{
    [Fact]
    public void Mask_WithoutRegionsOrEmptyInput_ReturnsOriginal()
    {
        Assert.Equal("abc", TemplateMasker.Mask("abc", []));
        Assert.Equal("", TemplateMasker.Mask("", [new MaskRegion(1, 0, 1, 1)]));
    }

    [Fact]
    public void Mask_MultiLineRegion_KeepsCrLfAndColumns()
    {
        var masked = TemplateMasker.Mask("abcd\r\nefgh\r\nijkl", [new MaskRegion(1, 2, 3, 1)]);
        Assert.Equal("ab  \r\n    \r\n jkl", masked);
    }

    [Fact]
    public void Mask_OverlappingAndOutOfRangeRegions_AreClipped_AndIdempotent()
    {
        MaskRegion[] regions = [new(1, 1, 1, 3), new(1, 2, 1, 99), new(0, 0, 0, 5), new(9, 0, 9, 5), new(2, -5, 2, 1)];

        var once = TemplateMasker.Mask("abcde\nfg", regions);

        Assert.Equal("a    \n g", once);
        Assert.Equal(once, TemplateMasker.Mask(once, regions));
    }

    [Fact]
    public void Mask_EndColumnZero_LeavesLastLineUntouched()
    {
        Assert.Equal("  \ncd", TemplateMasker.Mask("ab\ncd", [new MaskRegion(1, 0, 2, 0)]));
    }

    [Fact]
    public void MaskThenStrip_LeavesOnlyStudentCode_AtTheSameColumns()
    {
        const string source = "int f() { // head\n  s = \"//x\"; /* mid */ y = 2;\n}";

        // Vùng template: "int f() {" trên dòng 1 và "}" trên dòng 3
        var result = CommentStripper.Strip(
            TemplateMasker.Mask(source, [new MaskRegion(1, 0, 1, 9), new MaskRegion(3, 0, 3, 1)]),
            CommentSyntax.CStyle);

        var expected = new string(' ', 17) + "\n  s = \"//x\";           y = 2;\n ";
        Assert.Equal(expected, result);
        Assert.Equal(source.Split('\n')[1].IndexOf("y = 2", StringComparison.Ordinal),
            result.Split('\n')[1].IndexOf("y = 2", StringComparison.Ordinal));
    }
}

/// <summary>H05: đọc file.</summary>
public sealed class RawFileReaderTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();
    private const string Content = "dòng 1\r\ndòng 2 😀\n";

    public void Dispose() => File.Delete(_path);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadsSameTextFromPathAndStream_StreamStaysOpen(bool bom)
    {
        await File.WriteAllTextAsync(_path, Content, new UTF8Encoding(bom));

        Assert.Equal(Content, await RawFileReader.ReadAsync(_path));
        await using var stream = File.OpenRead(_path);
        Assert.Equal(Content, await RawFileReader.ReadAsync(stream));
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task EmptyFile_ReturnsEmptyString()
    {
        Assert.Equal("", await RawFileReader.ReadAsync(_path));
    }

    [Fact]
    public async Task MissingFile_Throws()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() => RawFileReader.ReadAsync(_path + ".none"));
    }

    [Fact]
    public async Task CancelledToken_Throws()
    {
        await File.WriteAllTextAsync(_path, Content);
        var cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RawFileReader.ReadAsync(_path, cancelled));
        using var stream = new MemoryStream([1, 2, 3]);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RawFileReader.ReadAsync(stream, cancelled));
    }
}
