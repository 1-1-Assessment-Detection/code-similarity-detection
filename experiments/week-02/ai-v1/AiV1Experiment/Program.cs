// Điểm vào: nhận tham số CLI, gọi bộ điều phối và chuyển lỗi thành mã thoát.
using System.Text;
using AiV1Experiment;

Console.OutputEncoding = Encoding.UTF8;
Options options;
try { options = ArgumentParser.Parse(args); }
catch (ArgumentException)
{
    Console.Error.WriteLine("Tham số CLI không hợp lệ; dùng --help.");
    // Mã 2 ở điểm phân tích CLI báo sai cú pháp, trước khi bắt đầu thực nghiệm.
    return 2;
}
if (options.Help)
{
    Console.WriteLine("AiV1Experiment [--pairs CSV] [--only PAIR_ID] [--show-prompt PAIR_ID] [--run] [--out DIR] [--force]");
    return 0;
}
try { return await ExperimentRunner.ExecuteAsync(options, RepoPaths.FindRoot(), Console.Out); }
catch (ArgumentException error) when (error is not DecoderFallbackException)
{
    Console.Error.WriteLine($"Lỗi: {error.Message}");
    return 3;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or DecoderFallbackException)
{
    Console.Error.WriteLine("Không thể đọc đầu vào hoặc lưu kết quả; kiểm tra đường dẫn và quyền truy cập.");
    return 3;
}
catch (Exception)
{
    Console.Error.WriteLine("Không thể hoàn tất thực nghiệm (unexpected_error).");
    return 3;
}
