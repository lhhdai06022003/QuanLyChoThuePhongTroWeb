using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Domain.Entities;

namespace QuanLyChoThuePhongTroWeb.Application.Features.ChiNhanhs.Persistence
{
    public interface IChiNhanhStore
    {
        Task<IReadOnlyList<ChiNhanh>> GetAllActiveAsync(CancellationToken cancellationToken = default);
        Task<ChiNhanh?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<bool> ExistsMaAsync(string maChiNhanh, int excludeId = 0, CancellationToken cancellationToken = default);
        // Chi nhánh đã xóa mềm còn giữ mã này (chỉ mục duy nhất tính cả dòng đã xóa).
        Task<ChiNhanh?> GetDeletedByMaAsync(string maChiNhanh, CancellationToken cancellationToken = default);
        Task<bool> HasActiveContractsAsync(int chiNhanhId, CancellationToken cancellationToken = default);
        // Có phòng đang được giữ cho khách đã nộp đủ tiền giữ chỗ.
        Task<bool> HasActiveReservationsAsync(int chiNhanhId, CancellationToken cancellationToken = default);
        void Add(ChiNhanh chiNhanh);
        void Update(ChiNhanh chiNhanh);
    }
}
