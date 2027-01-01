using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Filters;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using CodeSimilarity.Api.Services.Auth;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;
using Npgsql;
using System.Threading.RateLimiting;

namespace CodeSimilarity.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Giá trị từ biến môi trường, đọc trước khi các file bên dưới đè lên
        var reportBaseUrl = builder.Configuration["ReportBaseUrl"];

        // File cấu hình nằm ở backend/ (thư mục cha của project này)
        var configDir = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, ".."));
        builder.Configuration.AddJsonFile(Path.Combine(configDir, "appsettings.json"), optional: true, reloadOnChange: true);
        builder.Configuration.AddJsonFile(Path.Combine(configDir, $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: true);
        // docker-compose truyền chuỗi rỗng khi chưa điền REPORT_BASE_URL, lúc đó vẫn dùng địa chỉ trong file
        if (!string.IsNullOrWhiteSpace(reportBaseUrl))
            builder.Configuration.AddInMemoryCollection([new("ReportBaseUrl", reportBaseUrl)]);

        // Add services to the container.
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi(ScansOpenApi.DocumentName, ScansOpenApi.Configure);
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

        // AI (Lớp 1 tìm template, Lớp 2 chấm cặp): chỉ bật khi đã cấu hình AIProvider:ApiKey (kèm BaseUrl; không ghi Model thì dùng cds-combo)
        var aiOptions = AiProviderOptions.FromConfiguration(builder.Configuration.GetSection("AIProvider"));
        if (aiOptions != null)
        {
            builder.Services.AddSingleton(aiOptions);
            builder.Services.AddHttpClient<AiProviderClient>(c => c.Timeout = TimeSpan.FromSeconds(120));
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

        // Lưu file zip gốc lên Cloudflare R2: chỉ bật khi đã cấu hình đủ mục R2, không có thì bỏ qua
        var r2Options = builder.Configuration.GetSection("R2").Get<R2Options>();
        if (r2Options?.IsConfigured == true)
        {
            builder.Services.AddSingleton(r2Options);
            builder.Services.AddSingleton<R2Storage>();
        }

        // Xử lý nền cho các scan nhóm 1.2 gửi qua API
        builder.Services.AddSingleton<ScanQueue>();
        builder.Services.AddHostedService<ScanWorker>();

        // Đăng nhập Web UI bằng cookie. Nhóm 1.2 vẫn dùng X-API-Key như cũ.
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<AuthCodeStore>();
        builder.Services.AddHttpClient<EmailSender>(c => c.Timeout = TimeSpan.FromSeconds(15));
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
        {
            o.Cookie.Name = "csd_session";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
            // Máy dev chạy http nên không ép Secure; môi trường thật luôn https
            o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            o.ExpireTimeSpan = TimeSpan.FromDays(7);
            o.SlidingExpiration = true;
            o.Events.OnValidatePrincipal = Session.ValidateAsync;
        });

        // Chặn spam gửi email: tối đa 30 yêu cầu/phút cho đăng ký + quên mật khẩu
        builder.Services.AddRateLimiter(o =>
        {
            o.AddPolicy(Controllers.AuthController.MailRateLimit, _ => RateLimitPartition.GetFixedWindowLimiter("mail",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
            o.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ErrorResponse("too_many_requests", "Quá nhiều yêu cầu. Vui lòng thử lại sau."), ct);
            };
        });

        builder.Services.AddScoped<ApiKeyFilter>();
        builder.Services.AddScoped<ApiRequestLogFilter>();
        builder.Services.AddScoped<PortalAccessFilter>();
        builder.Services.TryAddSingleton(TimeProvider.System);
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

        // Tài liệu công khai, chỉ có /scans: mở ở mọi môi trường cho trang Tài liệu API
        app.MapOpenApi(ScansOpenApi.Route);

        app.UseHttpsRedirection();

        app.UseAuthentication();
        app.UseRateLimiter();

        app.MapControllers();

        // Kiểm tra kết nối DB lúc khởi động
        CheckDatabase(app);
        CheckStorage(app);
        LogAiGate(app);

        app.Run();
    }

    // Log từng request HTTP đã tắt trong appsettings, nên AI báo bận phải ghi riêng
    private static void LogAiGate(WebApplication app)
    {
        if (app.Services.GetService<AiProviderOptions>() is not { } ai) return;
        ai.Gate.LimitChanged = (from, to) =>
        {
            if (to > from) app.Logger.LogInformation("AI đã ổn: số lượt gọi cùng lúc {From} -> {To}", from, to);
            else app.Logger.LogWarning("AI báo bận: số lượt gọi cùng lúc {From} -> {To}", from, to);
        };
    }

    private static void CheckStorage(WebApplication app)
    {
        var storage = app.Services.GetService<R2Storage>();
        if (storage == null)
        {
            app.Logger.LogWarning("Chưa cấu hình R2: file zip tải lên sẽ không được lưu lại");
            return;
        }

        try
        {
            storage.CheckAsync().GetAwaiter().GetResult();
            app.Logger.LogInformation("Kết nối R2 thành công");
        }
        catch (Exception ex)
        {
            app.Logger.LogError("Kết nối R2 thất bại: {Message}", ex.Message);
        }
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
