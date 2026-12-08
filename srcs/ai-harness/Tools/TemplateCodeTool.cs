using System.Text.RegularExpressions;
using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.AiHarness.Tools;

public static class TemplateCodeTool
{
    public const string ToolName = "xem_code_mau_giang_vien";

    // A scan request carries its own template_code; the catalog only serves offline experiments.
    // A missing exercise template is valid. A missing catalog is a configuration error.
    public static string? Read(ScanSessionContext session, string repositoryRoot)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!string.IsNullOrWhiteSpace(session.TemplateCode)) return session.TemplateCode;
        ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(session.AssignmentId);
        var assignment = session.AssignmentId;
        if (!Regex.IsMatch(assignment, @"\A[0-9]+(?:-[a-z0-9]+)*\z"))
            throw new ArgumentException("Use an exercise ID or its catalog slug (for example 1-two-sum).", nameof(session));

        var extension = session.Language switch
        {
            SourceLanguage.Python => ".py",
            SourceLanguage.Cpp => ".cpp",
            _ => throw new ArgumentOutOfRangeException(nameof(session), "Unsupported source language.")
        };
        var directory = Path.Combine(repositoryRoot, "datasets", "code_templates", "templates");
        var pattern = assignment.Contains('-') ? assignment + extension : assignment + "-*" + extension;
        var files = Directory.GetFiles(directory, pattern);
        if (files.Length == 0) return null;
        if (files.Length > 1)
            throw new InvalidDataException($"Multiple templates match exercise {assignment} and {session.Language}.");

        var code = File.ReadAllText(files[0]);
        if (string.IsNullOrWhiteSpace(code))
            throw new InvalidDataException($"Empty template for exercise {assignment} and {session.Language}.");
        return code;
    }
}
