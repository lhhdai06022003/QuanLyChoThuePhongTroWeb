using System.Threading;
using System.Threading.Tasks;

namespace QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence
{
    // Kiểm nhanh kết nối cơ sở dữ liệu cho endpoint /healthz (Azure App Service Health check).
    public interface IDatabaseHealthProbe
    {
        Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
    }
}
