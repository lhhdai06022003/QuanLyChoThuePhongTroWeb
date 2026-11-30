using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using QuanLyChoThuePhongTroWeb.Application.Features.GuestAssistant;

namespace QuanLyChoThuePhongTroWeb.Web.Helpers
{
    // Gắn lên action gọi trợ lý AI công khai (Gemini) để áp hai lớp giới hạn bên dưới.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class GuestAssistantRateLimitAttribute : Attribute;

    // Trợ lý AI cho cả khách chưa đăng nhập nên phải chặn gọi liên tục để giữ quota Gemini.
    // Lớp 1: mỗi tài khoản (hoặc mỗi IP khi chưa đăng nhập) 6 lượt/phút.
    // Lớp 2: cả hệ thống 30 lượt/phút, vẫn giữ quota khi nhiều khách bị thấy chung một IP (Docker, proxy).
    // Lượt bị chặn ở lớp 1 không trừ vào lớp 2, nên một người gửi dồn không làm hết lượt của người khác.
    //
    // Lớp 3 (đăng ký tài khoản khách, POST /dang-ky-khach): mỗi IP 5 lần trong 15 phút, chống tạo tài khoản hàng loạt.
    // Chỉ tính lượt gửi form, không tính lượt mở trang. Sau proxy (Azure) cần ASPNETCORE_FORWARDEDHEADERS_ENABLED=true,
    // nếu không mọi khách chung IP của proxy.
    public static class GuestAssistantRateLimiting
    {
        public const int PermitsPerVisitor = 6;
        public const int PermitsPerMinuteTotal = 30;
        public const int RegistrationsPerIp = 5;
        public static readonly TimeSpan RegistrationWindow = TimeSpan.FromMinutes(15);
        public const string RegistrationPath = "/dang-ky-khach";

        public static IServiceCollection AddGuestAssistantRateLimiting(this IServiceCollection services) =>
            services.AddRateLimiter(options =>
            {
                options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                    PartitionedRateLimiter.Create<HttpContext, string>(context => IsGuestAssistant(context)
                        ? RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => PerMinute(PermitsPerVisitor))
                        : RateLimitPartition.GetNoLimiter(string.Empty)),
                    PartitionedRateLimiter.Create<HttpContext, string>(context => IsGuestAssistant(context)
                        ? RateLimitPartition.GetFixedWindowLimiter("total", _ => PerMinute(PermitsPerMinuteTotal))
                        : RateLimitPartition.GetNoLimiter(string.Empty)),
                    PartitionedRateLimiter.Create<HttpContext, string>(context => IsGuestRegistration(context)
                        ? RateLimitPartition.GetFixedWindowLimiter(
                            "dang-ky:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
                            _ => Window(RegistrationsPerIp, RegistrationWindow))
                        : RateLimitPartition.GetNoLimiter(string.Empty)));
                options.OnRejected = async (context, ct) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    if (IsGuestRegistration(context.HttpContext))
                    {
                        context.HttpContext.Response.Headers.RetryAfter = ((int)RegistrationWindow.TotalSeconds).ToString();
                        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                        await context.HttpContext.Response.WriteAsync(
                            "Bạn đã đăng ký quá nhiều lần. Vui lòng thử lại sau khoảng 15 phút.", ct);
                        return;
                    }

                    context.HttpContext.Response.Headers.RetryAfter = "60";
                    await context.HttpContext.Response.WriteAsJsonAsync(GuestAssistantReply.Fail(
                        "Bạn hỏi hơi nhanh. Vui lòng thử lại sau khoảng một phút.", "RATE_LIMITED"), ct);
                };
            });

        // IP lấy từ kết nối trực tiếp; chỉ tin X-Forwarded-For khi đã cấu hình reverse proxy (xem AI_TIM_PHONG.md).
        public static string PartitionKey(HttpContext context) =>
            context.User.Identity?.IsAuthenticated == true &&
            context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 } userId
                ? "user:" + userId
                : "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        private static bool IsGuestAssistant(HttpContext context) =>
            context.GetEndpoint()?.Metadata.GetMetadata<GuestAssistantRateLimitAttribute>() is not null;

        private static bool IsGuestRegistration(HttpContext context) =>
            HttpMethods.IsPost(context.Request.Method) &&
            context.Request.Path.StartsWithSegments(RegistrationPath, StringComparison.OrdinalIgnoreCase);

        private static FixedWindowRateLimiterOptions PerMinute(int permits) => Window(permits, TimeSpan.FromMinutes(1));

        private static FixedWindowRateLimiterOptions Window(int permits, TimeSpan window) => new()
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true
        };
    }
}
