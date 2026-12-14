using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Common.Files;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;

namespace QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Services
{
    public interface IPhieuChiService
    {
        Task<ServiceResult<DataTableResponse<PhieuChiRowDto>>> GetDanhSachAsync(
            int actorId, DataTableRequest request, PhieuChiLocReq loc, CancellationToken ct = default);
        Task<ServiceResult<PhieuChiTongDto>> GetTongAsync(int actorId, PhieuChiLocReq loc, CancellationToken ct = default);
        Task<ServiceResult<PhieuChiChiTietDto>> GetChiTietAsync(int actorId, int phieuChiId, CancellationToken ct = default);
        Task<ServiceResult<IReadOnlyList<GoiYSuCoDto>>> GetGoiYSuCoAsync(int actorId, int chiNhanhId, CancellationToken ct = default);

        Task<ServiceResult<int>> TaoAsync(int actorId, PhieuChiReq request, UploadFile? anhChungTu, CancellationToken ct = default);
        Task<ServiceResult> SuaAsync(int actorId, int phieuChiId, PhieuChiReq request, string? lyDoSua, UploadFile? anhChungTu, CancellationToken ct = default);
        Task<ServiceResult> HuyAsync(int actorId, int phieuChiId, string? lyDoHuy, CancellationToken ct = default);
    }
}
