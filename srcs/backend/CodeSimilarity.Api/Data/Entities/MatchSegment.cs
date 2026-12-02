using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Data.Entities;

/// <summary>Matching line ranges of two submissions (1-based, inclusive).</summary>
public record MatchSegment(
    [property: JsonPropertyName("a_from")] int AFrom,
    [property: JsonPropertyName("a_to")] int ATo,
    [property: JsonPropertyName("b_from")] int BFrom,
    [property: JsonPropertyName("b_to")] int BTo);
