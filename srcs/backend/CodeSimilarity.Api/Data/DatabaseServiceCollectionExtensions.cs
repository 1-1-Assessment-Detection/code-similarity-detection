using CodeSimilarity.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Data;

public static class DatabaseServiceCollectionExtensions
{
    public static IServiceCollection AddAppDatabase(this IServiceCollection services, string connectionString)
    {
        // Since Npgsql EF Core 9, enums are mapped here: EF builds and disposes the data source itself
        // and maps each enum for both EF and ADO.NET, using the same snake_case names as HasPostgresEnum.
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql
            .MapEnum<ScanSource>()
            .MapEnum<ScanLanguage>()
            .MapEnum<ScanStatus>()
            .MapEnum<AiStatus>()
            .MapEnum<RiskLevel>()));
        return services;
    }
}
