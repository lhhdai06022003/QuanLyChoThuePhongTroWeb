using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace QuanLyChoThuePhongTroWeb.Web.Helpers
{
    // Ép đổi mật khẩu bằng claim trong cookie (spec bảo mật xác thực §2.2): gắn lúc đăng nhập, gỡ khi đổi mật khẩu xong.
    public static class ForcedPasswordChange
    {
        public const string ClaimType = "BatBuocDoiMatKhau";

        // Dấu phiên theo mật khẩu hiện tại (Application SessionStamp); Program.cs kiểm mỗi request.
        public const string SessionStampClaimType = "DauPhien";

        public const string ManagerChangeUrl = "/QuanLyNhaTro/DoiMatKhau";
        public const string TenantChangeUrl = "/KhachThue/HoSo?doiMatKhau=1";

        public static bool IsRequired(ClaimsPrincipal? user) =>
            user?.Identity?.IsAuthenticated == true && user.HasClaim(c => c.Type == ClaimType && c.Value == "1");

        // Trang đổi mật khẩu theo cổng của người dùng.
        public static string ChangeUrl(ClaimsPrincipal user) =>
            user.IsInRole("KhachThue") ? TenantChangeUrl : ManagerChangeUrl;

        // Sau khi đổi mật khẩu: phát hành lại cookie của chính phiên này với dấu phiên mới, bỏ claim ép đổi,
        // giữ nguyên IsPersistent và hạn của phiên ghi nhớ. Các phiên khác vẫn mang dấu cũ nên bị đăng xuất.
        public static async Task ReissueAfterPasswordChangeAsync(HttpContext httpContext, string dauPhienMoi)
        {
            var auth = await httpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            if (!auth.Succeeded || auth.Principal?.Identity is not ClaimsIdentity oldIdentity)
            {
                return;
            }

            var claims = oldIdentity.Claims
                .Where(c => c.Type != ClaimType && c.Type != SessionStampClaimType)
                .Append(new Claim(SessionStampClaimType, dauPhienMoi));

            var identity = new ClaimsIdentity(
                claims,
                oldIdentity.AuthenticationType ?? CookieAuthenticationDefaults.AuthenticationScheme,
                oldIdentity.NameClaimType,
                oldIdentity.RoleClaimType);

            var isPersistent = auth.Properties?.IsPersistent == true;
            var props = new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                ExpiresUtc = isPersistent ? auth.Properties!.ExpiresUtc : null
            };

            await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), props);
        }
    }
}
