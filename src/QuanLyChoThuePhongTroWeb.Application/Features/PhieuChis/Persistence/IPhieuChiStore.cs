using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;

namespace QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Persistence
{
    public sealed record PhieuChiChiNhanhInfo(int ChiNhanhId, string MaChiNhanh);
    public sealed record PhieuChiPhongInfo(int PhongTroId, int ChiNhanhId);
    public sealed record PhieuChiSuCoInfo(int YeuCauSuCoId, int PhongTroId, int ChiNhanhId, TrangThaiSuCo TrangThai);

    // allowedBranchIds = null: Admin, không giới hạn; danh sách rỗng: không thấy gì.
    public interface IPhieuChiStore
    {
        // Trả null khi không có hoặc đã xóa mềm.
        Task<PhieuChiChiNhanhInfo?> GetChiNhanhAsync(int chiNhanhId, CancellationToken ct = default);
        Task<PhieuChiPhongInfo?> GetPhongAsync(int phongTroId, CancellationToken ct = default);
        Task<PhieuChiSuCoInfo?> GetSuCoAsync(int yeuCauSuCoId, CancellationToken ct = default);

        // Sự cố đã có phiếu chi chưa hủy.
        Task<bool> SuCoDaCoPhieuAsync(int yeuCauSuCoId, CancellationToken ct = default);

        Task<int> CountMaPhieuWithPrefixAsync(string prefix, CancellationToken ct = default);
        Task<bool> ExistsMaPhieuAsync(string maPhieu, CancellationToken ct = default);

        // Phiếu được theo dõi thay đổi; lưu qua IUnitOfWork.
        Task<PhieuChi?> GetForUpdateAsync(int phieuChiId, CancellationToken ct = default);
        void Add(PhieuChi phieuChi);

        Task<DataTableResponse<PhieuChiRowDto>> GetDanhSachAsync(
            DataTableRequest request, PhieuChiLoc loc, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default);
        Task<PhieuChiTongDto> GetTongAsync(PhieuChiLoc loc, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default);
        Task<PhieuChiChiTietDto?> GetChiTietAsync(int phieuChiId, CancellationToken ct = default);

        // chiNhanhId = 0: mọi chi nhánh trong phạm vi.
        Task<IReadOnlyList<GoiYSuCoDto>> GetGoiYSuCoAsync(
            int chiNhanhId, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default);
    }
}
