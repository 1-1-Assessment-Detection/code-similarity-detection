using CodeSimilarity.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CodeSimilarity.Api.Data;

public static class DatabaseServiceCollectionExtensions
{
    public static IServiceCollection AddAppDatabase(this IServiceCollection services, string connectionString)
    {
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.MapEnum<ScanSource>();
        dataSourceBuilder.MapEnum<ScanLanguage>();
        dataSourceBuilder.MapEnum<ScanStatus>();
        dataSourceBuilder.MapEnum<AiStatus>();
        dataSourceBuilder.MapEnum<RiskLevel>();
        var dataSource = dataSourceBuilder.Build();

        // Registered through a factory so the container disposes the connection pool.
        services.AddSingleton(_ => dataSource);
        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        return services;
    }
}
