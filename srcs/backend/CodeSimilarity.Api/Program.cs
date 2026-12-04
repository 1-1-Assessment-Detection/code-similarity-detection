using System.Text.Json;
using CodeSimilarity.Api.Authentication;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Scanning;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    // Per-machine settings kept out of git. They override user secrets;
    // environment variables and command-line arguments are re-added so they still win.
    builder.Configuration
        .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true)
        .AddEnvironmentVariables()
        .AddCommandLine(args);
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Missing connection string 'ConnectionStrings:DefaultConnection'. Set it in appsettings.Local.json, user secrets or an environment variable (see README.md).");
}

builder.Services.AddAppDatabase(connectionString);

builder.Services.AddScanning();
builder.Services.AddSingleton<ApiKeyFilter>();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var apiKey = new OpenApiSecurityScheme
    {
        Name = ApiKeyFilter.HeaderName,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" }
    };
    options.AddSecurityDefinition("ApiKey", apiKey);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [apiKey] = [] });
});

var app = builder.Build();

if (args.Contains("--seed"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Sample data can only be seeded in the Development environment.");
    }

    using var scope = app.Services.CreateScope();
    var seeded = await SampleDataSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    app.Logger.LogInformation(seeded ? "Sample data added." : "Sample data already exists.");
    return;
}

if (string.IsNullOrWhiteSpace(app.Configuration[ApiKeyFilter.ConfigurationKey]))
{
    throw new InvalidOperationException(
        "Missing API key 'Api:Key'. Set it in appsettings.Local.json, user secrets or an environment variable (see README.md).");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Exposed to WebApplicationFactory in tests.
public partial class Program;
