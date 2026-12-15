using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Filters;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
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
        builder.Services.AddOpenApi(o => o.AddDocumentTransformer((doc, _, _) =>
        {
            // Thêm ô nhập X-API-Key (nút Authorize) trên Swagger
            doc.Components ??= new OpenApiComponents();
            doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            doc.Components.SecuritySchemes["ApiKey"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Name = "X-API-Key"
            };
            doc.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("ApiKey", doc)] = [] }];
            return Task.CompletedTask;
        }));

        // Database: map các enum của PostgreSQL + tên cột snake_case
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(builder.Configuration.GetConnectionString("DefaultConnection"));
        dataSourceBuilder.MapEnum<ScanSource>("scan_source");
        dataSourceBuilder.MapEnum<ScanLanguage>("scan_language");
        dataSourceBuilder.MapEnum<Models.ScanStatus>("scan_status");
        dataSourceBuilder.MapEnum<AiStatus>("ai_status");
        dataSourceBuilder.MapEnum<Models.RiskLevel>("risk_level");
        var dataSource = dataSourceBuilder.Build();
        builder.Services.AddDbContext<AppDbContext>(o => o
            .UseNpgsql(dataSource, npgsql => npgsql
                .MapEnum<ScanSource>("scan_source")
                .MapEnum<ScanLanguage>("scan_language")
                .MapEnum<Models.ScanStatus>("scan_status")
                .MapEnum<AiStatus>("ai_status")
                .MapEnum<Models.RiskLevel>("risk_level"))
            .UseSnakeCaseNamingConvention());

        // AI nhận diện template (DeepSeek): chỉ bật khi đã cấu hình AIProvider:DEEPSEEK-API-KEY, không có thì bỏ qua bước AI
        var aiOptions = builder.Configuration.GetSection("AIProvider").Get<DeepSeekOptions>();
        if (!string.IsNullOrWhiteSpace(aiOptions?.ApiKey))
        {
            builder.Services.AddSingleton(aiOptions);
            builder.Services.AddHttpClient<DeepSeekClient>(c => c.Timeout = TimeSpan.FromSeconds(120));
            builder.Services.AddTransient<AiTemplateDetector>();
            builder.Services.AddTransient<IPairChecker, AiPairChecker>();
        }
        else
        {
            // Chưa có khóa AI: dùng bản giả quy đổi từ điểm Lớp 1
            builder.Services.AddSingleton<IPairChecker, FakePairChecker>();
        }

        // Kiểm tra cặp "căng" bằng AI: cấu hình chọn cặp gửi AI
        builder.Services.Configure<PairSelectionOptions>(builder.Configuration.GetSection("AiPairCheck"));

        // Xử lý nền cho các scan nhóm 1.2 gửi qua API
        builder.Services.AddSingleton<ScanQueue>();
        builder.Services.AddHostedService<ScanWorker>();

        builder.Services.AddScoped<ApiKeyFilter>();
        builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
        {
            // Body sai định dạng -> 400 theo ErrorResponse của hợp đồng
            o.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(
                new ErrorResponse("bad_request", "Dữ liệu đầu vào không hợp lệ."));
        });

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "CodeSimilarity API v1"));
        }

        app.UseHttpsRedirection();

        app.MapControllers();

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
