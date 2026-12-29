using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.Matching;

namespace CodeSimilarity.AIHarness.Tools;

public sealed record SourceSnippet(string SubmissionId, CodeSpan Span, string Text);

/// <summary>Các đoạn nghi trùng của từng bài, theo đúng thứ tự hai bài được yêu cầu.</summary>
public sealed record SimilarSnippets(IReadOnlyList<SourceSnippet> A, IReadOnlyList<SourceSnippet> B);

/// <summary>
/// Implements <c>xem_doan_giong</c>: cắt văn bản các đoạn nghi trùng từ tọa độ Winnowing (SpansA/SpansB).
/// Mã nguồn truyền vào phải là bản mà tọa độ được tính trên đó (bản đã bỏ template/comment của AnalysisPipeline.CleanForDisplay).
/// Tọa độ theo CodeSpan: dòng từ 1, cột từ 0, điểm cuối loại trừ.
/// </summary>
public static class SimilarSnippetTool
{
    public const string ToolName = "xem_doan_giong";

    public static SimilarSnippets Read(
        SessionSubmission a, IReadOnlyList<CodeSpan> spansA,
        SessionSubmission b, IReadOnlyList<CodeSpan> spansB)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(spansA);
        ArgumentNullException.ThrowIfNull(spansB);
        ArgumentException.ThrowIfNullOrWhiteSpace(a.SubmissionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(b.SubmissionId);
        if (a.SubmissionId == b.SubmissionId)
            throw new ArgumentException("The two submissions must be distinct.", nameof(b));

        var first = new IndexedSource(a);
        var second = new IndexedSource(b);
        return new SimilarSnippets(spansA.Select(first.Extract).ToArray(), spansB.Select(second.Extract).ToArray());
    }

    private sealed class IndexedSource
    {
        private readonly SessionSubmission submission;
        private readonly List<(int Start, int Length)> lines = [];

        /// <summary>Khởi tạo một đối tượng IndexedSource từ một bản ghi Submission.</summary>
        public IndexedSource(SessionSubmission submission)
        {
            this.submission = submission;
            string text = submission.SourceCode;
            ArgumentNullException.ThrowIfNull(text);
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] is not ('\r' or '\n')) continue;
                lines.Add((start, i - start));
                if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                start = i + 1;
            }
            lines.Add((start, text.Length - start));
        }

        /// <summary>Trích ra đoạn văn bản từ tọa độ CodeSpan, giữ nguyên số dòng/cột gốc.</summary>
        public SourceSnippet Extract(CodeSpan span)
        {
            ArgumentNullException.ThrowIfNull(span);
            int start = Offset(span.StartLine, span.StartColumn);
            int end = Offset(span.EndLine, span.EndColumn);
            if (end <= start)
                throw new ArgumentException("A matched span must contain source text.", nameof(span));
            return new(submission.SubmissionId, span, submission.SourceCode[start..end]);
        }

        /// <summary>Chuyển tọa độ dòng/cột sang offset trong chuỗi, để cắt đoạn.</summary>
        private int Offset(int line, int column)
        {
            if (line < 1 || line > lines.Count)
                throw new ArgumentOutOfRangeException(nameof(line));
            var entry = lines[line - 1];
            if (column < 0 || column > entry.Length)
                throw new ArgumentOutOfRangeException(nameof(column));
            return entry.Start + column;
        }
    }
}
