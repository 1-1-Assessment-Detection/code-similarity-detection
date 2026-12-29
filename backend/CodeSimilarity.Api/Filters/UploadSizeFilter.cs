using CodeSimilarity.Api.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CodeSimilarity.Api.Filters;

// Đọc form trước bước gán tham số để trả đúng 413 khi request vượt giới hạn.
// Nếu để model binding đọc, lỗi này bị gộp chung thành 400 "Dữ liệu đầu vào không hợp lệ".
public class UploadSizeFilter : Attribute, IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        if (request.HasFormContentType)
        {
            try
            {
                await request.ReadFormAsync(context.HttpContext.RequestAborted);
            }
            catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
            {
                context.Result = new ObjectResult(new ErrorResponse("payload_too_large", "File tải lên vượt quá 20 MB."))
                {
                    StatusCode = StatusCodes.Status413PayloadTooLarge
                };
                return;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException)
            {
                // Form hỏng: để model binding trả 400 như cũ
            }
        }
        await next();
    }
}
