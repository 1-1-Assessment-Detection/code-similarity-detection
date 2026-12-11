using System.IO.Compression;
using System.Text;
using CodeSimilarity.Api.Data.Entities;
using CodeSimilarity.Api.Uploads;

namespace CodeSimilarity.Api.Tests;

public class SubmissionArchiveReaderTests
{
    [Fact]
    public void ReadsEachSourceFileAsOneSubmission()
    {
        using var zip = CreateZip(
            ("sv01.py", "print(1)\n"),
            ("lop-a/sv02.py", "﻿print(2)"),
            ("lop-a/", null),
            ("__MACOSX/._sv01.py", "x"),
            (".DS_Store", "x"));

        var result = SubmissionArchiveReader.Read(zip, ScanLanguage.Python);

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
        Assert.Collection(result.Submissions,
            first => Assert.Equal(("sv01.py", "sv01", "print(1)\n"), (first.SubmissionId, first.StudentId, first.SourceCode)),
            second => Assert.Equal(("lop-a/sv02.py", "sv02", "print(2)"), (second.SubmissionId, second.StudentId, second.SourceCode)));
    }

    [Fact]
    public void AcceptsOnlyTheExtensionOfTheLanguage()
    {
        using var zip = CreateZip(("a.cpp", "int main(){}"), ("b.py", "print(1)"));

        var result = SubmissionArchiveReader.Read(zip, ScanLanguage.Cpp);

        Assert.Contains(result.Errors, error => error.StartsWith("b.py:"));
    }

    [Fact]
    public void RejectsAnArchiveWithoutSourceFiles()
    {
        using var zip = CreateZip(("folder/", null));

        var result = SubmissionArchiveReader.Read(zip, ScanLanguage.Python);

        Assert.False(result.IsValid);
        Assert.Empty(result.Submissions);
    }

    [Fact]
    public void RejectsDataThatIsNotAZip()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("not a zip"));

        var result = SubmissionArchiveReader.Read(stream, ScanLanguage.Python);

        Assert.Equal(["The file is not a valid zip archive."], result.Errors);
    }

    [Fact]
    public void RejectsFilesOverTheSizeLimit()
    {
        using var zip = CreateZip(("big.py", new string('a', SubmissionArchiveReader.MaxFileBytes + 1)));

        var result = SubmissionArchiveReader.Read(zip, ScanLanguage.Python);

        Assert.Contains(result.Errors, error => error.StartsWith("big.py:"));
    }

    [Fact]
    public void RejectsInvalidUtf8AndNulCharacters()
    {
        using var zip = CreateZip(("nul.py", "a\0b"));
        using var latin1 = CreateZipBytes(("latin1.py", [0x63, 0xE0, 0x0A]));

        Assert.Contains(SubmissionArchiveReader.Read(zip, ScanLanguage.Python).Errors, error => error.StartsWith("nul.py:"));
        Assert.Contains(SubmissionArchiveReader.Read(latin1, ScanLanguage.Python).Errors, error => error.StartsWith("latin1.py:"));
    }

    [Fact]
    public void RejectsDuplicateAndOverlongPaths()
    {
        var longPath = new string('x', SubmissionArchiveReader.MaxIdLength) + ".py";
        using var zip = CreateZip(("same.py", "1"), ("same.py", "2"), (longPath, "3"));

        var result = SubmissionArchiveReader.Read(zip, ScanLanguage.Python);

        Assert.Contains(result.Errors, error => error.StartsWith("same.py: appears more than once"));
        Assert.Contains(result.Errors, error => error.StartsWith(longPath));
    }

    private static MemoryStream CreateZip(params (string Name, string? Content)[] entries) =>
        CreateZipBytes(entries.Select(x => (x.Name, x.Content is null ? null : Encoding.UTF8.GetBytes(x.Content))).ToArray());

    private static MemoryStream CreateZipBytes(params (string Name, byte[]? Content)[] entries)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                var entry = zip.CreateEntry(name);
                if (content is not null)
                {
                    using var output = entry.Open();
                    output.Write(content);
                }
            }
        }

        stream.Position = 0;
        return stream;
    }
}
