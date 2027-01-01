using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

public class PromptLibraryTests
{
    [Fact]
    public void PairCheckV2_LoadsAllParts()
    {
        var prompt = PairCheckPrompt.Load("v2");

        Assert.Equal("v2", prompt.Version);
        Assert.Contains("{NONCE}", prompt.System);
        Assert.Contains("{CODE_A}", prompt.User);
    }

    [Fact]
    public void PairCheckV3_English_HasSamePlaceholdersAsV2()
    {
        var v2 = PairCheckPrompt.Load("v2");
        var v3 = PairCheckPrompt.Load("v3");
        string[] Holes(string text) => System.Text.RegularExpressions.Regex.Matches(text, @"\{[A-Z_]+\}")
            .Select(m => m.Value).Distinct().Order().ToArray();

        Assert.Equal(Holes(v2.System), Holes(v3.System));
        Assert.Equal(Holes(v2.User), Holes(v3.User));
        // Vẫn dặn AI dùng đúng tên 3 công cụ và giải thích bằng tiếng Việt
        foreach (var tool in new[] { "xem_doan_giong", "xem_code_mau_giang_vien", "dem_tan_suat_ca_lop" })
            Assert.Contains(tool, v3.System);
        Assert.Contains("Vietnamese", v3.System);
    }

    [Fact]
    public void PairCheckV3_AsksForLinesB() => Assert.True(PairCheckPrompt.Load("v3").HasLinesB);

    // Bản đang chạy thật phải trả cả dòng của bài B để FE tô được bài B
    [Fact]
    public void CurrentVersion_AsksForLinesB() => Assert.True(PairCheckPrompt.Load(PairCheckPrompt.CurrentVersion).HasLinesB);

    [Fact]
    public void PairCheckV4_AsksForLinesB() => Assert.True(PairCheckPrompt.Load("v4").HasLinesB);

    // Lời giải thích hiện cho giảng viên và Nhóm 1.2, họ không biết các mã H1-H4, M1-M4 của prompt
    [Fact]
    public void PairCheckV4_ForbidsRuleCodesInExplanation() =>
        Assert.Contains("Không ghi mã quy tắc (H1-H4, M1-M4)", PairCheckPrompt.Load("v4").System);

    // Lớp ít bài: đoạn chỉ có ở hai bài đang xét vẫn vượt 30% (2/6), không được coi là phổ biến
    [Fact]
    public void PairCheckV4_SnippetOnlyInThePair_IsNotCommon() =>
        Assert.Contains("Đoạn chỉ có ở Bài A và Bài B thì KHÔNG phải đoạn phổ biến", PairCheckPrompt.Load("v4").System);

    // v4 = v2 giữ nguyên mọi dòng luật, chỉ thêm 3 luật (code vô nghĩa, đếm tần suất trước khi lấy làm bằng chứng, lớp ít bài)
    // và đổi phần định dạng trả lời (thêm matched_lines_b)
    [Fact]
    public void PairCheckV4_IsV2WithRulesAddedAndLinesB()
    {
        var v2 = PairCheckPrompt.Load("v2");
        var v4 = PairCheckPrompt.Load("v4");
        const string format = "ĐỊNH DẠNG TRẢ LỜI";
        var v4Rules = v4.System[..v4.System.IndexOf(format)].Split('\n');

        // v4 ghi mã ngẫu nhiên ở user.txt thay vì system.txt để phần hướng dẫn dùng lại được bộ đệm
        Assert.Equal(v2.User, v4.User.Replace("MÃ của lượt này: {NONCE}.\r\n", "").Replace("MÃ của lượt này: {NONCE}.\n", ""));
        Assert.DoesNotContain("{NONCE}", v4.System);
        var next = 0;
        foreach (var line in v2.System[..v2.System.IndexOf(format)].Split('\n'))
        {
            // Hai dòng về mã ngẫu nhiên v4 cố ý viết khác
            if (line.Contains("{NONCE}")) continue;
            next = Array.IndexOf(v4Rules, line, next) + 1;
            Assert.True(next > 0, $"v4 thiếu dòng của v2: {line}");
        }
        Assert.Contains("Code vô nghĩa chỉ có ở MỘT bài", v4.System);
        Assert.Contains("Đoạn chưa kiểm tra tần suất thì không được dùng làm bằng chứng", v4.System);
        Assert.Contains("\"matched_lines_b\"", v4.System[v4.System.IndexOf(format)..]);
    }

    // v5 = v4 giữ nguyên luật chọn mức, chỉ bỏ điểm thuật toán và thêm phần chấm phần trăm
    [Fact]
    public void PairCheckV5_KeepsEveryV4Rule()
    {
        var v4 = PairCheckPrompt.Load("v4");
        var v5 = PairCheckPrompt.Load("v5");
        const string format = "ĐỊNH DẠNG TRẢ LỜI";

        var missing = v4.System[..v4.System.IndexOf(format)].Split('\n').Except(v5.System.Split('\n'));

        Assert.StartsWith("- Bạn được biết thêm điểm tương đồng Lớp 1", Assert.Single(missing));
        Assert.Equal(v4.User.Replace(" Điểm tương đồng Lớp 1: {SIMILARITY}%.", ""), v5.User);
    }

    // Bài ngắn toàn hàm quen thuộc, chỉ đổi tên: thiếu quy tắc này thì cùng một cặp lúc ra high, lúc ra low
    [Fact]
    public void PairCheckV5_JudgesTheWholeChainOfFunctions() =>
        Assert.Contains("xét cả chuỗi, không xét rời từng hàm", PairCheckPrompt.Load("v5").System);

    [Fact]
    public void PairCheckV2_DoesNotAskForLinesB() => Assert.False(PairCheckPrompt.Load("v2").HasLinesB);

    [Theory]
    [InlineData("v1", false)]
    [InlineData("v2", false)]
    [InlineData("v3", true)]
    [InlineData("v4", true)]
    [InlineData("v5", true)]
    public void EveryPairCheckVersion_Loads(string version, bool hasLinesB)
    {
        var prompt = PairCheckPrompt.Load(version);

        Assert.Contains("risk_level", prompt.System);
        Assert.Contains("{CODE_A}", prompt.User);
        Assert.Contains("{CODE_B}", prompt.User);
        Assert.Equal(hasLinesB, prompt.HasLinesB);
    }

    // v1 là bản thô để so sánh trong thực nghiệm: không thẻ bảo vệ, không nhắc công cụ
    [Fact]
    public void PairCheckV1_IsRaw_WithoutNonceOrTools()
    {
        var v1 = PairCheckPrompt.Load("v1");

        Assert.DoesNotContain("{NONCE}", v1.System + v1.User);
        Assert.DoesNotContain("công cụ", v1.System + v1.User);
    }

    [Fact]
    public void TemplateDetection_LoadsSystemAndUser()
    {
        Assert.Contains("{NONCE}", PromptLibrary.Load("TemplateDetection/system.txt"));
        Assert.Contains("{CANDIDATES}", PromptLibrary.Load("TemplateDetection/user.txt"));
    }

    [Fact]
    public void UnknownPrompt_Throws()
    {
        Assert.Throws<FileNotFoundException>(() => PairCheckPrompt.Load("v99"));
    }
}
