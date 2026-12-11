using CodeSimilarity.Api.Data.Entities;

namespace CodeSimilarity.Api.Contracts;

/// <summary>Lowercase names used for enum values in JSON requests and responses.</summary>
public static class ApiNames
{
    public static ScanLanguage? ParseLanguage(string? value) => value switch
    {
        "python" => ScanLanguage.Python,
        "cpp" => ScanLanguage.Cpp,
        _ => null
    };

    public static string Of(Enum value) => value.ToString().ToLowerInvariant();
}
