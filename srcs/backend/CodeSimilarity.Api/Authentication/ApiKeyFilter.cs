using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CodeSimilarity.Api.Authentication;

/// <summary>Rejects requests whose <c>X-API-Key</c> header differs from the configured <c>Api:Key</c>.</summary>
public sealed class ApiKeyFilter(IConfiguration configuration) : IAuthorizationFilter
{
    public const string HeaderName = "X-API-Key";
    public const string ConfigurationKey = "Api:Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expected = configuration[ConfigurationKey];
        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(expected) || !FixedTimeEquals(provided, expected))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Missing or invalid API key."
            })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
        }
    }

    // Hashing first gives both inputs the same length, so the comparison time does not leak the key.
    private static bool FixedTimeEquals(string left, string right) => CryptographicOperations.FixedTimeEquals(
        SHA256.HashData(Encoding.UTF8.GetBytes(left)),
        SHA256.HashData(Encoding.UTF8.GetBytes(right)));
}
