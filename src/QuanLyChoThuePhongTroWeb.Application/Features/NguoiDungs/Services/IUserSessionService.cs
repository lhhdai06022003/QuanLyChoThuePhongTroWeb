using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Common.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.Services
{
    public interface IUserSessionService
    {
        // dauPhien: giá trị claim dấu phiên trong cookie; thiếu hoặc lệch mật khẩu hiện tại thì phiên không hợp lệ.
        Task<bool> IsSessionValidAsync(int nguoiDungId, AppRole role, string? dauPhien, CancellationToken cancellationToken = default);

        // Dấu phiên theo mật khẩu hiện tại, dùng để phát hành lại cookie của chính phiên vừa đổi mật khẩu.
        Task<string?> GetCurrentStampAsync(int nguoiDungId, CancellationToken cancellationToken = default);
    }
}
