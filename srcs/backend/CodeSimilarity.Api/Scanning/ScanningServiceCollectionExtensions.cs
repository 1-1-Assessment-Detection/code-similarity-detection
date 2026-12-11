using CodeSimilarity.Core.Similarity;

namespace CodeSimilarity.Api.Scanning;

public static class ScanningServiceCollectionExtensions
{
    public static IServiceCollection AddScanning(this IServiceCollection services)
    {
        services.AddSingleton<ScanQueue>();
        services.AddSingleton<ISimilarityDetector, WinnowingDetector>();
        services.AddScoped<ScanProcessor>();
        services.AddScoped<ScanIntake>();
        services.AddHostedService<ScanWorker>();
        return services;
    }
}
