using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;
using MysticMind.PostgresEmbed;
using Npgsql;

namespace CodeSimilarity.Api.Tests;

/// <summary>
/// PostgreSQL tạm cho toàn bộ bộ test. Mặc định tải và chạy bản PostgreSQL nhúng (không cài vào máy);
/// đặt biến TEST_PG_CONNECTION (user có quyền CREATE DATABASE) để dùng server có sẵn. Không dùng DB phát triển.
/// Mỗi test lấy một database riêng, nhân bản từ database mẫu đã nạp docs/database/schema.sql.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string Template = "csd_test_template";
    private PgServer? _server;
    private string _admin = "";
    private readonly List<string> _databases = [];

    public async Task InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable("TEST_PG_CONNECTION");
        if (string.IsNullOrWhiteSpace(external))
        {
            _server = new PgServer(new PgServerOptions
            {
                PgVersion = "17.5.0",
                ClearInstanceDirOnStop = true,
                ServerParams = new Dictionary<string, string> { ["fsync"] = "off", ["max_connections"] = "300" },
            });
            await _server.StartAsync();
            _admin = $"Host=localhost;Port={_server.PgPort};Username=postgres;Password=test;Database=postgres;Pooling=false";
        }
        else
        {
            _admin = new NpgsqlConnectionStringBuilder(external) { Pooling = false }.ConnectionString;
        }

        await ExecuteAsync(_admin, $"DROP DATABASE IF EXISTS {Template}");
        await ExecuteAsync(_admin, $"CREATE DATABASE {Template}");
        var schema = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "schema.sql"));
        await ExecuteAsync(For(Template), schema);
    }

    public async Task<TestDatabase> CreateDatabaseAsync()
    {
        var name = "csd_test_" + Guid.NewGuid().ToString("N");
        await ExecuteAsync(_admin, $"CREATE DATABASE {name} TEMPLATE {Template}");
        lock (_databases) _databases.Add(name);
        return new TestDatabase(For(name));
    }

    private string For(string database) => new NpgsqlConnectionStringBuilder(_admin) { Database = database }.ConnectionString;

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        if (_server != null)
        {
            // Tắt server tạm là xóa cả thư mục; xóa từng database dễ quá giờ khi máy tải nặng và làm sót thư mục.
            await _server.StopAsync();
            await _server.DisposeAsync();
            return;
        }

        foreach (var name in _databases)
            await ExecuteAsync(_admin, $"DROP DATABASE IF EXISTS {name} WITH (FORCE)");
        await ExecuteAsync(_admin, $"DROP DATABASE IF EXISTS {Template}");
    }
}

/// <summary>Một database riêng của một test.</summary>
public sealed class TestDatabase(string connectionString) : IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource = BuildDataSource(connectionString);

    public string ConnectionString { get; } = connectionString;

    /// <summary>Cùng cấu hình enum và snake_case như Program.cs.</summary>
    public DbContextOptions<AppDbContext> Options => new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(_dataSource, npgsql => npgsql
            .MapEnum<ScanSource>("scan_source")
            .MapEnum<ScanLanguage>("scan_language")
            .MapEnum<ScanStatus>("scan_status")
            .MapEnum<AiStatus>("ai_status")
            .MapEnum<RiskLevel>("risk_level"))
        .UseSnakeCaseNamingConvention()
        .Options;

    public AppDbContext Context() => new(Options);

    public async Task SqlAsync(string sql)
    {
        await using var cmd = _dataSource.CreateCommand(sql);
        await cmd.ExecuteNonQueryAsync();
    }

    private static NpgsqlDataSource BuildDataSource(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.MapEnum<ScanSource>("scan_source");
        builder.MapEnum<ScanLanguage>("scan_language");
        builder.MapEnum<ScanStatus>("scan_status");
        builder.MapEnum<AiStatus>("ai_status");
        builder.MapEnum<RiskLevel>("risk_level");
        return builder.Build();
    }

    public async ValueTask DisposeAsync() => await _dataSource.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
