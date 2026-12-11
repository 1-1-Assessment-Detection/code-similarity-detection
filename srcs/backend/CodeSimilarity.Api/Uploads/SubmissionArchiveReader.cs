using System.IO.Compression;
using System.Text;
using CodeSimilarity.Api.Data.Entities;
using CodeSimilarity.Api.Scanning;

namespace CodeSimilarity.Api.Uploads;

public sealed record ArchiveReadResult(IReadOnlyList<NewSubmission> Submissions, IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Reads a zip in which every source file is one submission. Entries are read in memory and never extracted,
/// so their paths are only used as identifiers. The submission id is the path inside the archive,
/// the student id is the file name without its extension.
/// </summary>
public static class SubmissionArchiveReader
{
    public const long MaxArchiveBytes = 10 * 1024 * 1024;
    public const int MaxSubmissions = 500;
    public const int MaxFileBytes = 256 * 1024;
    public const long MaxTotalBytes = 50 * 1024 * 1024;
    public const int MaxIdLength = 64;
    private const int MaxReportedErrors = 20;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static ArchiveReadResult Read(Stream archive, ScanLanguage language)
    {
        var extension = language == ScanLanguage.Cpp ? ".cpp" : ".py";
        var submissions = new List<NewSubmission>();
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        long totalBytes = 0;

        try
        {
            using var zip = new ZipArchive(archive, ZipArchiveMode.Read, leaveOpen: true);
            foreach (var entry in zip.Entries)
            {
                if (errors.Count >= MaxReportedErrors)
                {
                    break;
                }

                var path = entry.FullName.Replace('\\', '/');
                if (path.EndsWith('/') || IsMetadata(path))
                {
                    continue;
                }

                if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"{path}: only {extension} files are accepted for this language.");
                    continue;
                }

                if (path.Length > MaxIdLength)
                {
                    errors.Add($"{path}: the path must be at most {MaxIdLength} characters.");
                    continue;
                }

                var studentId = Path.GetFileNameWithoutExtension(path[(path.LastIndexOf('/') + 1)..]);
                if (string.IsNullOrWhiteSpace(studentId))
                {
                    errors.Add($"{path}: the file name is empty.");
                    continue;
                }

                if (!ids.Add(path))
                {
                    errors.Add($"{path}: appears more than once.");
                    continue;
                }

                if (submissions.Count == MaxSubmissions)
                {
                    errors.Add($"The archive must contain at most {MaxSubmissions} submissions.");
                    break;
                }

                var bytes = ReadLimited(entry, MaxFileBytes);
                if (bytes is null)
                {
                    errors.Add($"{path}: larger than {MaxFileBytes / 1024} KB.");
                    continue;
                }

                totalBytes += bytes.Length;
                if (totalBytes > MaxTotalBytes)
                {
                    errors.Add($"The extracted files exceed {MaxTotalBytes / 1024 / 1024} MB in total.");
                    break;
                }

                var source = Decode(bytes);
                if (source is null)
                {
                    errors.Add($"{path}: not valid UTF-8 text.");
                    continue;
                }

                // PostgreSQL text columns cannot store U+0000.
                if (source.Contains('\0'))
                {
                    errors.Add($"{path}: contains the NUL character.");
                    continue;
                }

                submissions.Add(new NewSubmission(path, studentId, source));
            }
        }
        catch (InvalidDataException)
        {
            return new ArchiveReadResult([], ["The file is not a valid zip archive."]);
        }

        if (errors.Count == 0 && submissions.Count == 0)
        {
            errors.Add($"The archive contains no {extension} files.");
        }

        return new ArchiveReadResult(submissions, errors);
    }

    // Hidden files and the folders macOS adds when zipping are not submissions.
    private static bool IsMetadata(string path) =>
        path.Split('/').Any(segment => segment.StartsWith('.') || segment == "__MACOSX");

    /// <summary>Returns null when the entry is larger than the limit; the declared size in the header is not trusted.</summary>
    private static byte[]? ReadLimited(ZipArchiveEntry entry, int limit)
    {
        using var input = entry.Open();
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + read > limit)
            {
                return null;
            }

            output.Write(buffer, 0, read);
        }

        return output.ToArray();
    }

    private static string? Decode(byte[] bytes)
    {
        try
        {
            return StrictUtf8.GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }
}
