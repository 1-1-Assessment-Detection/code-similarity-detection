using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Core.Tests;

/// <summary>Token dựng tay: mỗi token một dòng riêng, nên tọa độ tính được bằng mắt (token thứ i ở dòng i+1).</summary>
internal static class TestTokens
{
    public static List<Token> Of(params string[] texts) =>
        texts.Select((t, i) => new Token("op", t, i + 1, 0, i + 1, t.Length)).ToList();

    /// <summary>Các token khác nhau từng đôi: prefix0, prefix1...</summary>
    public static string[] Seq(string prefix, int count) =>
        Enumerable.Range(0, count).Select(i => prefix + i).ToArray();

    /// <summary>Cắt chuỗi gốc theo tọa độ (dòng từ 1, cột từ 0, điểm cuối loại trừ).</summary>
    public static string Slice(string source, int line, int column, int endLine, int endColumn)
    {
        var lines = source.Split('\n');
        if (line == endLine) return lines[line - 1][column..endColumn];
        var parts = new List<string> { lines[line - 1][column..] };
        parts.AddRange(lines[line..(endLine - 1)]);
        parts.Add(lines[endLine - 1][..endColumn]);
        return string.Join("\n", parts);
    }
}
