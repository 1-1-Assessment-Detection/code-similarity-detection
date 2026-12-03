using CodeSimilarity.Core.Preprocessing;
using TreeSitter;

namespace CodeSimilarity.Core.Parsing;

internal sealed class TreeSitterParser : IDisposable
{
    private readonly Language language;
    private readonly Parser parser;

    public TreeSitterParser(SourceLanguage sourceLanguage)
    {
        language = new Language(sourceLanguage switch
        {
            SourceLanguage.Python => "Python",
            SourceLanguage.Cpp => "C++",
            _ => throw new ArgumentOutOfRangeException(nameof(sourceLanguage))
        });

        try
        {
            parser = new Parser(language);
        }
        catch
        {
            language.Dispose();
            throw;
        }
    }

    public Tree Parse(SourceText source) => parser.Parse(source.ParserText)
        ?? throw new InvalidOperationException("Tree-sitter did not return a syntax tree.");

    public void Dispose()
    {
        parser.Dispose();
        language.Dispose();
    }
}
