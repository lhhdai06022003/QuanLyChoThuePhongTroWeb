using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.DTOs;

namespace QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Services
{
    // Thao tác chỉ dành cho hóa đơn nháp: xóa, và tính lại theo dữ liệu hiện tại.
    public interface IInvoiceDraftService
    {
        Task<ServiceResult> XoaAsync(int actorId, int hoaDonId, CancellationToken ct = default);
        Task<ServiceResult<InvoiceRecalcPreview>> XemTruocTinhLaiAsync(int actorId, int hoaDonId, CancellationToken ct = default);
        Task<ServiceResult> TinhLaiAsync(int actorId, int hoaDonId, InvoiceRecalcReq req, CancellationToken ct = default);
    }
}
