using CodeSimilarity.AIHarness;
using Microsoft.Extensions.Configuration;

namespace CodeSimilarity.AiHarness.Tests;

// Cấu hình AI chỉ lấy từ bên ngoài (appsettings, biến môi trường), code không ghi sẵn nhà cung cấp nào
public class AiProviderOptionsTests
{
    private static IConfigurationSection Section(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>("AIProvider:" + v.Key, v.Value)))
            .Build().GetSection("AIProvider");

    [Fact]
    public void ReadsKeyBaseUrlAndModel()
    {
        var options = AiProviderOptions.FromConfiguration(Section(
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
        var options = AiProviderOptions.FromConfiguration(Section(
            ("DEEPSEEK-API-KEY", "old"), ("BaseUrl", "https://router.example/v1"), ("Model", "m")))!;

        Assert.Equal("old", options.ApiKey);
    }

    [Fact]
    public void NoKey_MeansNoAi()
    {
        Assert.Null(AiProviderOptions.FromConfiguration(Section(("BaseUrl", "https://router.example/v1"), ("Model", "m"))));
    }

    // Có khóa mà thiếu địa chỉ: báo ngay lúc khởi động thay vì để mọi cặp "AI chưa đánh giá được"
    [Fact]
    public void KeyWithoutBaseUrl_Throws()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            AiProviderOptions.FromConfiguration(Section(("ApiKey", "k"), ("Model", "m"))));

        Assert.Contains("AIProvider:BaseUrl", error.Message);
    }

    // Không ghi Model thì dùng combo của nhóm trên 9router; muốn model khác thì đặt AIProvider:Model
    [Fact]
    public void NoModel_UsesTeamCombo()
    {
        var options = AiProviderOptions.FromConfiguration(Section(("ApiKey", "k"), ("BaseUrl", "https://router.example/v1")))!;

        Assert.Equal("cds-combo", options.Model);
    }

    [Fact]
    public void ReadsTemperature()
    {
        var options = AiProviderOptions.FromConfiguration(Section(
            ("ApiKey", "k"), ("BaseUrl", "https://router.example/v1"), ("Model", "m"), ("Temperature", "0.5")))!;

        Assert.Equal(0.5, options.Temperature);
    }

    [Theory]
    [InlineData(null, AiPairWorkers.DefaultWorkers)]
    [InlineData("3", 3)]
    public void Workers_FromConfiguration_OrDefault(string? configured, int expected)
    {
        var options = AiProviderOptions.FromConfiguration(Section(("ApiKey", "k"), ("BaseUrl", "https://router.example/v1"), ("Workers", configured!)))!;

        Assert.Equal(expected, options.Workers);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("low", "low")]
    [InlineData("medium", "medium")]
    [InlineData("HIGH", "high")]
    public void ReasoningEffort_FromConfiguration_OrNotSet(string? configured, string? expected)
    {
        var options = AiProviderOptions.FromConfiguration(
            Section(("ApiKey", "k"), ("BaseUrl", "https://router.example/v1"), ("ReasoningEffort", configured!)))!;

        Assert.Equal(expected, options.ReasoningEffort);
    }

    // Gõ sai thì báo ngay lúc khởi động, không để từng cặp chấm lỗi
    [Fact]
    public void InvalidReasoningEffort_Throws()
    {
        var error = Assert.Throws<InvalidOperationException>(() => AiProviderOptions.FromConfiguration(
            Section(("ApiKey", "k"), ("BaseUrl", "https://router.example/v1"), ("ReasoningEffort", "hgih"))));

        Assert.Contains("AIProvider:ReasoningEffort", error.Message);
        Assert.Contains("hgih", error.Message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("sáu")]
    public void InvalidWorkers_Throws(string configured)
    {
        var error = Assert.Throws<InvalidOperationException>(() => AiProviderOptions.FromConfiguration(
            Section(("ApiKey", "k"), ("BaseUrl", "https://router.example/v1"), ("Workers", configured))));

        Assert.Contains("AIProvider:Workers", error.Message);
    }
}
