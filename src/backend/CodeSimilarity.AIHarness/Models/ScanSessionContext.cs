namespace CodeSimilarity.AIHarness.Models;

public enum SourceLanguage
{
    Python = 0,
    Cpp = 1
}

/// <summary>Một bài nộp trong phiên quét: mã định danh và mã nguồn.</summary>
public sealed record SessionSubmission(string SubmissionId, string SourceCode);

/// <summary>Dữ liệu của đúng một phiên quét và một đề bài, để các công cụ AI không lẫn bài giữa các phiên.</summary>
public sealed record ScanSessionContext(
    string ScanId,
    string AssignmentId,
    SourceLanguage Language,
    string? TemplateCode,
    IReadOnlyList<SessionSubmission> Submissions);
