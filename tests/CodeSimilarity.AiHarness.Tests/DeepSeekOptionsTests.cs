using CodeSimilarity.AIHarness;
using Microsoft.Extensions.Configuration;

namespace CodeSimilarity.AiHarness.Tests;

// Cấu hình AI chỉ lấy từ bên ngoài (appsettings, biến môi trường), code không ghi sẵn nhà cung cấp nào
public class DeepSeekOptionsTests
{
    private static IConfigurationSection Section(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>("AIProvider:" + v.Key, v.Value)))
            .Build().GetSection("AIProvider");

    [Fact]
    public void ReadsKeyBaseUrlAndModel()
    {
        var options = DeepSeekOptions.FromConfiguration(Section(
            ("ApiKey", "k"), ("BaseUrl", "https://router.example/v1"), ("Model", "cds-combo")))!;

        Assert.Equal("k", options.ApiKey);
        Assert.Equal("https://router.example/v1", options.BaseUrl);
        Assert.Equal("cds-combo", options.Model);
        Assert.Equal(0, options.Temperature);
    }

    // Tên khóa cũ trên Railway và máy dev vẫn chạy trong lúc đổi sang ApiKey
    [Fact]
    public void ReadsOldKeyName()
    {
        var options = DeepSeekOptions.FromConfiguration(Section(
            ("DEEPSEEK-API-KEY", "old"), ("BaseUrl", "https://router.example/v1"), ("Model", "m")))!;

        Assert.Equal("old", options.ApiKey);
    }

    [Fact]
    public void NoKey_MeansNoAi()
    {
        Assert.Null(DeepSeekOptions.FromConfiguration(Section(("BaseUrl", "https://router.example/v1"), ("Model", "m"))));
    }

    // Có khóa mà thiếu địa chỉ: báo ngay lúc khởi động thay vì để mọi cặp "AI chưa đánh giá được"
    [Fact]
    public void KeyWithoutBaseUrl_Throws()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            DeepSeekOptions.FromConfiguration(Section(("ApiKey", "k"), ("Model", "m"))));

        Assert.Contains("AIProvider:BaseUrl", error.Message);
    }

    // Không ghi Model thì dùng combo của nhóm trên 9router; muốn model khác thì đặt AIProvider:Model
    [Fact]
    public void NoModel_UsesTeamCombo()
    {
        var options = DeepSeekOptions.FromConfiguration(Section(("ApiKey", "k"), ("BaseUrl", "https://router.example/v1")))!;

        Assert.Equal("cds-combo", options.Model);
    }

    [Fact]
    public void ReadsTemperature()
    {
        var options = DeepSeekOptions.FromConfiguration(Section(
            ("ApiKey", "k"), ("BaseUrl", "https://router.example/v1"), ("Model", "m"), ("Temperature", "0.5")))!;

        Assert.Equal(0.5, options.Temperature);
    }
}
