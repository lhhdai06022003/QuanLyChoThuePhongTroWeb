using System;
using System.Security.Cryptography;
using System.Text;

namespace QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.Services
{
    // Dấu phiên gắn vào cookie lúc đăng nhập, suy từ hash mật khẩu hiện tại (không cần cột mới).
    // Đổi hoặc đặt lại mật khẩu thì hash đổi, dấu trong cookie cũ không còn khớp: mọi phiên cũ bị đăng xuất.
    public static class SessionStamp
    {
        public static string From(string? matKhauHash)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(matKhauHash ?? string.Empty));
            return Convert.ToHexString(bytes, 0, 16);
        }

        public static bool Matches(string? stampInCookie, string? matKhauHash)
        {
            if (string.IsNullOrEmpty(stampInCookie))
            {
                return false;
            }

            var expected = Encoding.ASCII.GetBytes(From(matKhauHash));
            var actual = Encoding.ASCII.GetBytes(stampInCookie);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
    }
}
