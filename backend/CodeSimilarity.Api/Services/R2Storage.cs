using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace CodeSimilarity.Api.Services;

/// <summary>Cấu hình Cloudflare R2 (mục "R2" trong appsettings).</summary>
public class R2Options
{
    public string AccountId { get; set; } = "";
    public string AccessKeyId { get; set; } = "";
    public string SecretAccessKey { get; set; } = "";
    public string Bucket { get; set; } = "";
    /// <summary>Ngừng lưu file khi bucket sắp vượt mức này (mặc định 9GB, gói miễn phí của R2 là 10GB).</summary>
    public long MaxBytes { get; set; } = 9_000_000_000;

    public bool IsConfigured => new[] { AccountId, AccessKeyId, SecretAccessKey, Bucket }.All(v => !string.IsNullOrWhiteSpace(v));
}

/// <summary>Lưu file lên Cloudflare R2 và đọc lại (dùng giao thức tương thích S3). httpFactory chỉ dùng khi test, để không gọi mạng.</summary>
public sealed class R2Storage(R2Options options, HttpClientFactory? httpFactory = null) : IDisposable
{
    private readonly AmazonS3Client _client = new(
        new BasicAWSCredentials(options.AccessKeyId, options.SecretAccessKey),
        new AmazonS3Config
        {
            ServiceURL = $"https://{options.AccountId}.r2.cloudflarestorage.com",
            AuthenticationRegion = "auto",
            Timeout = TimeSpan.FromSeconds(15),
            MaxErrorRetry = 1,
            HttpClientFactory = httpFactory,
            // SDK bản 4 mặc định đính thêm checksum theo kiểu R2 không nhận, chỉ bật khi bắt buộc
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        });

    public async Task UploadAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = options.Bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false,
            // R2 chưa hỗ trợ kiểu ký từng khúc của AWS SDK, thiếu hai dòng này là upload lỗi
            DisablePayloadSigning = true,
            DisableDefaultChecksumValidation = true,
        }, ct);
    }

    /// <summary>Mở file để đọc dần, null = không có file. Người gọi phải đóng stream.</summary>
    public async Task<(Stream Content, long Length)?> OpenReadAsync(string key, CancellationToken ct)
    {
        try
        {
            var file = await _client.GetObjectAsync(new GetObjectRequest { BucketName = options.Bucket, Key = key }, ct);
            return (file.ResponseStream, file.ContentLength);
        }
        catch (AmazonS3Exception ex) when (ex.ErrorCode == "NoSuchKey")
        {
            return null;
        }
    }

    /// <summary>Lưu thêm file cỡ này thì bucket có vượt mức MaxBytes không.</summary>
    public async Task<bool> WouldExceedLimitAsync(long newBytes, CancellationToken ct)
    {
        // R2 không trả sẵn tổng dung lượng qua giao thức S3 nên cộng từng file, mỗi lần gọi được tối đa 1000 file
        var request = new ListObjectsV2Request { BucketName = options.Bucket };
        var used = 0L;
        ListObjectsV2Response page;
        do
        {
            page = await _client.ListObjectsV2Async(request, ct);
            used += page.S3Objects?.Sum(o => o.Size ?? 0) ?? 0;
            request.ContinuationToken = page.NextContinuationToken;
        } while (page.IsTruncated == true);

        return used + newBytes > options.MaxBytes;
    }

    /// <summary>Gọi thử bucket để biết khóa và tên bucket có đúng không.</summary>
    public Task CheckAsync(CancellationToken ct = default) =>
        _client.ListObjectsV2Async(new ListObjectsV2Request { BucketName = options.Bucket, MaxKeys = 1 }, ct);

    public void Dispose() => _client.Dispose();
}
