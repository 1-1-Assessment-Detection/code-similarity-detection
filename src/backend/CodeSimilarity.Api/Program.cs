using Npgsql;

namespace CodeSimilarity.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // File cấu hình nằm ở src/backend (thư mục cha của project này)
        var configDir = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, ".."));
        builder.Configuration.AddJsonFile(Path.Combine(configDir, "appsettings.json"), optional: true, reloadOnChange: true);
        builder.Configuration.AddJsonFile(Path.Combine(configDir, $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: true);

        // Add services to the container.
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();

        // Kiểm tra kết nối DB lúc khởi động
        CheckDatabase(app);

        app.Run();
    }

    private static void CheckDatabase(WebApplication app)
    {
        var connectionString = app.Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            app.Logger.LogError("Chưa cấu hình ConnectionStrings:DefaultConnection");
            return;
        }

        try
        {
            using var conn = new NpgsqlConnection(connectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT version()", conn);
            app.Logger.LogInformation("Kết nối PostgreSQL thành công: {Version}", cmd.ExecuteScalar());
        }
        catch (Exception ex)
        {
            app.Logger.LogError("Kết nối PostgreSQL thất bại: {Message}", ex.Message);
        }
    }
}
