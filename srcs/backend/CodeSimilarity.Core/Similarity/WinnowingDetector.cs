using CodeSimilarity.Core.Fingerprinting;
using CodeSimilarity.Core.Normalization;
using CodeSimilarity.Core.Parsing;
using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.Core.Similarity;

public sealed class WinnowingDetector : ISimilarityDetector
{
    public IReadOnlyList<PairMatch> Detect(SourceLanguage language, string templateCode, IReadOnlyList<Submission> submissions)
    {
        ArgumentNullException.ThrowIfNull(templateCode);
        ArgumentNullException.ThrowIfNull(submissions);
        if (language is not (SourceLanguage.Python or SourceLanguage.Cpp))
        {
            throw new ArgumentOutOfRangeException(nameof(language));
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var submission in submissions)
        {
            ArgumentNullException.ThrowIfNull(submission);
            ArgumentException.ThrowIfNullOrWhiteSpace(submission.SubmissionId);
            ArgumentNullException.ThrowIfNull(submission.SourceCode);
            if (!ids.Add(submission.SubmissionId))
            {
                throw new ArgumentException($"Duplicate submission ID: {submission.SubmissionId}", nameof(submissions));
            }
        }

        if (submissions.Count < 2)
        {
            return [];
        }

        using var parser = new TreeSitterParser(language);
        var template = string.IsNullOrWhiteSpace(templateCode)
            ? string.Empty
            : Format(templateCode, new SourceText(templateCode), language, parser).Text;
        var templateSyntax = ReadTemplateSyntax(template, parser);
        var prepared = submissions.OrderBy(submission => submission.SubmissionId, StringComparer.Ordinal)
            .Select(submission => Prepare(submission, template, language, parser, templateSyntax))
            .ToArray();

        var pairs = new List<PairMatch>();
        for (var first = 0; first < prepared.Length - 1; first++)
        {
            for (var second = first + 1; second < prepared.Length; second++)
            {
                pairs.Add(PairMatcher.Compare(prepared[first], prepared[second]));
            }
        }

        return pairs.AsReadOnly();
    }

    private static List<TemplateSyntax.Unit>? ReadTemplateSyntax(string templateCode, TreeSitterParser parser)
    {
        if (string.IsNullOrWhiteSpace(templateCode))
        {
            return null;
        }

        var source = new SourceText(templateCode);
        using var tree = parser.Parse(source);
        return tree.RootNode.HasError ? null : TemplateSyntax.Read(source, tree.RootNode);
    }

    private static FormattedSource Format(string sourceCode, SourceText source, SourceLanguage language, TreeSitterParser parser)
    {
        using var tree = parser.Parse(source);
        return SourceFormatting.Normalize(sourceCode, tree.RootNode, language);
    }

    private static PreparedSubmission Prepare(Submission submission, string template, SourceLanguage language,
        TreeSitterParser parser, List<TemplateSyntax.Unit>? templateSyntax)
    {
        var original = new SourceText(submission.SourceCode);
        var formatted = Format(submission.SourceCode, original, language, parser);
        var temporary = TemporarySourceFile.WriteAndRead(formatted.Text);
        var normalized = string.Equals(temporary, template, StringComparison.Ordinal)
            ? new NormalizedCode([], [])
            : NormalizeSubmission(new SourceText(temporary), temporary, template, language, parser, templateSyntax);
        var fingerprints = Winnowing.Create(normalized);
        return new PreparedSubmission(submission.SubmissionId, original, formatted.Offsets, normalized.Tokens, fingerprints,
            fingerprints.ToLookup(item => item.Key));
    }

    private static NormalizedCode NormalizeSubmission(SourceText source, string sourceCode, string templateCode,
        SourceLanguage language, TreeSitterParser parser, List<TemplateSyntax.Unit>? templateSyntax)
    {
        var filtered = TemplateFilter.Filter(sourceCode, templateCode, language);
        // Parse the temp before masking because removing headers or braces can invalidate its syntax.
        using var tree = parser.Parse(source);
        var root = tree.RootNode;
        var ignored = filtered.IgnoredRegions.Select(source.ToOffsets);
        if (templateSyntax is { Count: > 0 } && !root.HasError)
        {
            // The syntax tree identifies scaffold the template lexer could not match.
            var additional = TemplateSyntax.FindMatchingSpans(TemplateSyntax.Read(source, root), templateSyntax);
            ignored = ignored.Concat(additional).OrderBy(region => region.Start);
        }

        return CodeNormalizer.Normalize(root, source, ignored.ToArray());
    }
}

internal sealed record PreparedSubmission(
    string Id,
    SourceText Original,
    SourceOffsetMap Offsets,
    NormalizedToken[] Tokens,
    IReadOnlyList<Fingerprint> Fingerprints,
    ILookup<FingerprintKey, Fingerprint> FingerprintsByKey);
