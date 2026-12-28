using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Features.DienNuocs.DTOs;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.Features.DienNuocs.Persistence
{
    // Thời hạn một hợp đồng (không tính hợp đồng đã hủy) có ở trong tháng đang xét.
    public sealed record MeterContractRange(int PhongTroId, int HopDongId, DateTime ThoiDiemBatDau, DateTime? ThoiDiemKetThuc);

    public interface IMeterImageStore
    {
        Task<int?> GetBranchIdByRoomAsync(int phongTroId, CancellationToken cancellationToken = default);
        // Chi nhánh của nhiều phòng trong một truy vấn; phòng không có hoặc đã xóa thì không có trong kết quả.
        Task<IReadOnlyDictionary<int, int>> GetBranchIdsByRoomsAsync(IReadOnlyList<int> roomIds, CancellationToken cancellationToken = default);
        Task<bool> HasActiveContractForTenantInPeriodAsync(int phongTroId, int tenantUserId, int thang, int nam, CancellationToken cancellationToken = default);
        Task<bool> HasContractInMonthAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        Task<MeterImageAccessContext?> GetImageAccessContextAsync(int imageId, CancellationToken cancellationToken = default);
        Task LockRoomsAsync(IEnumerable<int> roomIds, CancellationToken cancellationToken = default);

        // Số phòng (SoPhong) theo id để thông báo lỗi nói "Phòng 101" thay vì id nội bộ; phòng không có thì không có trong kết quả
        Task<IReadOnlyDictionary<int, string>> GetRoomNumbersAsync(IReadOnlyList<int> roomIds, CancellationToken cancellationToken = default);
        Task<DichVuDienNuocCuaPhong?> GetPeriodRecordAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        Task<DichVuDienNuocCuaPhong?> GetPeriodRecordWithLockAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        Task<DichVuDienNuocCuaPhong?> GetPeriodForUpdateAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        Task<DichVuDienNuocCuaPhong?> GetPeriodRecordByIdAsync(int periodRecordId, CancellationToken cancellationToken = default);
        Task<DichVuDienNuocCuaPhong?> GetPeriodRecordByIdWithLockAsync(int periodRecordId, CancellationToken cancellationToken = default);
        Task<DichVuDienNuocCuaPhong?> GetPeriodByIdForUpdateAsync(int periodRecordId, CancellationToken cancellationToken = default);
        Task<AnhChiSoDongHo?> GetImageByIdAsync(int imageId, CancellationToken cancellationToken = default);
        Task<AnhChiSoDongHo?> GetImageByIdWithLockAsync(int imageId, CancellationToken cancellationToken = default);
        Task<AnhChiSoDongHo?> GetImageForUpdateAsync(int imageId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AnhChiSoDongHo>> GetImagesByPeriodAndTypeAsync(int periodRecordId, LoaiDongHo loaiDongHo, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AnhChiSoDongHo>> GetImagesForUpdateAsync(int periodRecordId, LoaiDongHo loaiDongHo, CancellationToken cancellationToken = default);
        Task<AnhChiSoDongHo?> GetOfficialImageAsync(int periodRecordId, LoaiDongHo loaiDongHo, CancellationToken cancellationToken = default);
        // True khi có kỳ sau đã khóa kỳ này: kỳ sau đã DaDuyet hoặc đã có hóa đơn khác Nhap/DaHuy.
        // Kỳ sau chỉ là bản nháp (chưa duyệt, chưa có hóa đơn phát hành) không khóa kỳ này.
        Task<bool> HasSubsequentPeriodAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        // Các kỳ sau (chưa xóa) theo thứ tự tăng dần, đã khóa hàng để cập nhật chỉ số cũ dây chuyền.
        Task<IReadOnlyList<DichVuDienNuocCuaPhong>> GetSubsequentPeriodsForUpdateAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        Task<bool> HasNonDraftInvoiceAsync(int periodRecordId, CancellationToken cancellationToken = default);
        Task<bool> HasLockedInvoiceAsync(int periodRecordId, CancellationToken cancellationToken = default);

        // Duyệt chỉ số nhiều phòng: mỗi hàm dưới đây là một truy vấn cho cả danh sách, cùng điều kiện với bản từng phòng ở trên.
        // Kỳ chưa xóa của các phòng trong tháng, khóa FOR UPDATE theo PhongTroId tăng dần, kèm ảnh; khóa của từ điển là PhongTroId.
        Task<IReadOnlyDictionary<int, DichVuDienNuocCuaPhong>> GetPeriodsForUpdateAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default);
        // Ảnh chưa xóa (mọi loại đồng hồ) của các kỳ, khóa FOR UPDATE theo AnhChiSoDongHoId tăng dần.
        Task<IReadOnlyList<AnhChiSoDongHo>> GetImagesForUpdateByPeriodsAsync(IReadOnlyList<int> periodRecordIds, CancellationToken cancellationToken = default);
        // Phòng mà HasSubsequentPeriodAsync(phòng, thang, nam) trả true.
        Task<IReadOnlySet<int>> GetRoomsWithLockingSubsequentPeriodAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default);
        // Kỳ mà HasLockedInvoiceAsync(kỳ) trả true.
        Task<IReadOnlySet<int>> GetPeriodIdsWithLockedInvoiceAsync(IReadOnlyList<int> periodRecordIds, CancellationToken cancellationToken = default);
        // Phòng mà HasContractInMonthAsync(phòng, thang, nam) trả true.
        Task<IReadOnlySet<int>> GetRoomsWithContractInMonthAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default);
        // Hợp đồng của các phòng trong tháng (chưa xóa, chưa hủy), cùng điều kiện với IHoaDonStore.GetValidContractsForBillingAsync. AsNoTracking.
        Task<IReadOnlyList<MeterContractRange>> GetContractRangesInMonthAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default);
        // Phòng có ít nhất một kỳ chưa xóa (mọi trạng thái) trước (thang, nam); cùng điều kiện với GetNearestPreviousPeriodAsync.
        Task<IReadOnlySet<int>> GetRoomsWithEarlierPeriodAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default);
        // Như GetPeriodRecordAsync cho nhiều phòng (theo dõi thay đổi, kèm ảnh); khóa của từ điển là PhongTroId.
        Task<IReadOnlyDictionary<int, DichVuDienNuocCuaPhong>> GetPeriodRecordsAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default);
        Task<(decimal ChiSoDienMoi, decimal ChiSoNuocMoi)> GetNearestPreviousReadingAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        // Kỳ chưa xóa gần nhất trước (thang, nam) của phòng; null khi chưa có kỳ trước.
        Task<DichVuDienNuocCuaPhong?> GetNearestPreviousPeriodAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default);
        Task<decimal> GetServicePriceAsync(string serviceKeyword, int chiNhanhId, CancellationToken cancellationToken = default);
        Task AddPeriodRecordAsync(DichVuDienNuocCuaPhong record, CancellationToken cancellationToken = default);
        void UpdatePeriodRecord(DichVuDienNuocCuaPhong record);
        Task AddImageAsync(AnhChiSoDongHo image, CancellationToken cancellationToken = default);
        void UpdateImage(AnhChiSoDongHo image);
    }
}
