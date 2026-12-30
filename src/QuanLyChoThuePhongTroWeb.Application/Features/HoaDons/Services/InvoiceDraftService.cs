using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Security;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Common.Security;
using QuanLyChoThuePhongTroWeb.Application.Features.DienNuocs.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Payments;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Services
{
    public class InvoiceDraftService : IInvoiceDraftService
    {
        private const string KhongTimThay = "Không tìm thấy hóa đơn.";
        private const string KhongPhaiNhap = "Hóa đơn không còn ở trạng thái nháp. Hóa đơn chờ duyệt phải được Admin trả lại trước.";

        private readonly IInvoiceIssuanceStore _issuanceStore;
        private readonly IHoaDonStore _hoaDonStore;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmployeeAccessService _access;
        private readonly IHoaDonCalculatorService _calculator;
        private readonly ILogger<InvoiceDraftService> _logger;

        public InvoiceDraftService(
            IInvoiceIssuanceStore issuanceStore,
            IHoaDonStore hoaDonStore,
            IUnitOfWork unitOfWork,
            IEmployeeAccessService access,
            IHoaDonCalculatorService calculator,
            ILogger<InvoiceDraftService> logger)
        {
            _issuanceStore = issuanceStore;
            _hoaDonStore = hoaDonStore;
            _unitOfWork = unitOfWork;
            _access = access;
            _calculator = calculator;
            _logger = logger;
        }

        public Task<ServiceResult> XoaAsync(int actorId, int hoaDonId, CancellationToken ct = default)
        {
            return ChayAsync(actorId, hoaDonId, EmployeeActionCodes.InvoiceCancel, "Bạn không có quyền xóa hóa đơn tại chi nhánh này.", async (hoaDon, _) =>
            {
                hoaDon.XoaBanNhap(actorId, DateTime.UtcNow);
                await _unitOfWork.SaveChangesAsync(ct);
                return ServiceResult.Ok("Đã xóa bản nháp.");
            }, ct);
        }

        public async Task<ServiceResult<InvoiceRecalcPreview>> XemTruocTinhLaiAsync(int actorId, int hoaDonId, CancellationToken ct = default)
        {
            var result = await ChayAsync(actorId, hoaDonId, EmployeeActionCodes.InvoiceDraft, KhongCoQuyenSua, async (hoaDon, chiNhanhId) =>
            {
                var (loi, kq) = await TinhAsync(hoaDon, chiNhanhId, ct);
                return loi != null ? ServiceResult.Fail(loi) : ServiceResult.Ok(data: kq!.XemTruoc(hoaDon));
            }, ct);

            return result.Success
                ? ServiceResult<InvoiceRecalcPreview>.Ok((InvoiceRecalcPreview)result.Data!)
                : ServiceResult<InvoiceRecalcPreview>.FailFrom(result);
        }

        public Task<ServiceResult> TinhLaiAsync(int actorId, int hoaDonId, InvoiceRecalcReq req, CancellationToken ct = default)
        {
            return ChayAsync(actorId, hoaDonId, EmployeeActionCodes.InvoiceDraft, KhongCoQuyenSua, async (hoaDon, chiNhanhId) =>
            {
                var (loi, kq) = await TinhAsync(hoaDon, chiNhanhId, ct);
                if (loi != null) return ServiceResult.Fail(loi);

                var bo = kq!.TuThem.Where(d => req.BoDongIds.Contains(d.ChiTietHoaDonId)).ToList();
                var tongMoi = kq.TongHeThong + kq.TuThem.Except(bo).Sum(d => d.TongTien);
                if (tongMoi != req.TongTienDaXem)
                {
                    return ServiceResult.Fail("Dữ liệu vừa thay đổi. Hãy bấm Tính lại lần nữa để xem số mới.");
                }

                // Sửa tại chỗ dòng ghép được để giữ thứ tự: dòng điện/nước đầu tiên luôn là dòng theo đồng hồ.
                foreach (var (cu, moi) in kq.HeThong)
                {
                    if (moi == null) continue;
                    if (cu == null)
                    {
                        moi.HoaDonId = hoaDon.HoaDonId;
                        hoaDon.ChiTietHoaDonDichVus.Add(moi);
                        continue;
                    }

                    cu.TenDichVu = moi.TenDichVu;
                    cu.DonGia = moi.DonGia;
                    cu.SoLuong = moi.SoLuong;
                    cu.TongTien = moi.TongTien;
                }

                _hoaDonStore.RemoveChiTietHoaDons(kq.HeThong.Where(d => d.Moi == null).Select(d => d.Cu!).Concat(bo).ToList());
                hoaDon.DichVuDienNuocCuaPhongId = kq.KyId;
                hoaDon.TinhLaiBanNhap(actorId, tongMoi, $"Tính lại bản nháp: {InvoicePaymentPolicy.FormatVnd(hoaDon.TongTien)}đ → {InvoicePaymentPolicy.FormatVnd(tongMoi)}đ", DateTime.UtcNow);
                await _unitOfWork.SaveChangesAsync(ct);
                return ServiceResult.Ok("Đã tính lại hóa đơn nháp.");
            }, ct);
        }

        private const string KhongCoQuyenSua = "Bạn không có quyền sửa hóa đơn nháp tại chi nhánh này.";

        // Kiểm quyền, khóa kỳ rồi hóa đơn (cùng thứ tự với luồng chốt số), chỉ chạy khi hóa đơn còn nháp và chưa thu tiền.
        private async Task<ServiceResult> ChayAsync(int actorId, int hoaDonId, string quyen, string loiQuyen,
            Func<HoaDon, int, Task<ServiceResult>> xuLy, CancellationToken ct)
        {
            if (actorId <= 0) return ServiceResult.Fail("Người thực hiện không hợp lệ.");

            var target = await _issuanceStore.GetInvoiceLockTargetsAsync(hoaDonId, ct);
            if (target == null) return ServiceResult.NotFound(KhongTimThay);

            var (kyId, chiNhanhId) = target.Value;
            if (!await _access.CanPerformAsync(actorId, chiNhanhId, quyen, ct)) return ServiceResult.Forbidden(loiQuyen);

            await using var tx = await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                if (kyId.HasValue) await _issuanceStore.LockMeterPeriodAsync(kyId.Value, ct);

                var hoaDon = await _issuanceStore.GetInvoiceForUpdateAsync(hoaDonId, ct);
                var result = hoaDon == null ? ServiceResult.NotFound(KhongTimThay)
                    : hoaDon.TrangThaiPhatHanh != TrangThaiPhatHanhHoaDon.Nhap || hoaDon.TrangThaiHoaDon != TrangThaiHoaDon.ChuaThanhToan ? ServiceResult.Fail(KhongPhaiNhap)
                    : await xuLy(hoaDon, chiNhanhId);

                if (result.Success) await tx.CommitAsync(ct);
                else await tx.RollbackAsync(ct);
                return result;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await tx.RollbackAsync(CancellationToken.None);
                _logger.LogError(ex, "Lỗi khi xử lý hóa đơn nháp {HoaDonId}", hoaDonId);
                return ServiceResult.Fail("Không xử lý được hóa đơn nháp. Vui lòng thử lại.");
            }
        }

        private async Task<(string? Loi, KetQuaTinhLai? KetQua)> TinhAsync(HoaDon hoaDon, int chiNhanhId, CancellationToken ct)
        {
            var phongIds = new[] { hoaDon.HopDong.PhongTroId };
            var (batDauUtc, thangSauUtc) = MeterPeriodPolicy.MonthRangeUtc(new MeterPeriod(hoaDon.Thang, hoaDon.Nam));
            var ketThucUtc = thangSauUtc.AddSeconds(-1);

            var hopDongs = await _hoaDonStore.GetValidContractsForBillingAsync(chiNhanhId, phongIds, batDauUtc, ketThucUtc, ct);
            var hd = hopDongs.FirstOrDefault(h => h.HopDongId == hoaDon.HopDongId);
            var tienPhong = hd == null ? default : _calculator.TinhTienPhong(hd.TienThuePhong, hd.ThoiDiemBatDau, hd.ThoiDiemKetThuc, hoaDon.Thang, hoaDon.Nam);
            if (hd == null || tienPhong.SoNgayO <= 0)
            {
                return ($"Hợp đồng không có ngày ở nào trong tháng {hoaDon.Thang}/{hoaDon.Nam}. Hãy xóa bản nháp này.", null);
            }

            var kyTheoPhong = (await _hoaDonStore.GetDichVuDienNuocByRoomIdsAsync(phongIds, hoaDon.Thang, hoaDon.Nam, ct)).ToDictionary(k => k.PhongTroId);
            if (!kyTheoPhong.TryGetValue(hd.PhongTroId, out var ky) || ky.TrangThaiGhiNhan != TrangThaiGhiNhan.DaDuyet)
            {
                return ($"Chỉ số điện nước tháng {hoaDon.Thang}/{hoaDon.Nam} của phòng chưa chốt nên chưa tính lại được.", null);
            }

            var hopDongIds = hopDongs.Select(h => h.HopDongId).ToList();
            var coHoaDonKhac = (await _hoaDonStore.GetExistingInvoiceContractIdsAsync(hopDongIds, hoaDon.Thang, hoaDon.Nam, ct))
                .Where(id => id != hd.HopDongId).ToHashSet();
            var daTinh = await PhanBoDienNuoc.TaiDaTinhAsync(_hoaDonStore, hopDongs, coHoaDonKhac, kyTheoPhong, ct, hoaDon.HoaDonId);
            var tongNgayO = PhanBoDienNuoc.TongNgayO(_calculator, hopDongs.Select(h => (h.ThoiDiemBatDau, h.ThoiDiemKetThuc)), hoaDon.Thang, hoaDon.Nam);

            var dichVus = await _hoaDonStore.GetDangKyDichVusForBillingAsync(phongIds, batDauUtc, ketThucUtc, ct);
            var suCos = await _issuanceStore.GetBillableIncidentsInPeriodAsync(phongIds, batDauUtc, thangSauUtc, ct);

            List<ChiTietHoaDon> dongMoi;
            try
            {
                dongMoi = InvoiceDraftLines.Dung(_calculator, hd, ky, tienPhong, tongNgayO, daTinh.GetValueOrDefault(hd.PhongTroId), dichVus, suCos);
            }
            catch (InvalidOperationException ex)
            {
                return (ex.Message, null);
            }

            return (null, KetQuaTinhLai.Ghep(ky.DichVuDienNuocCuaPhongId, hoaDon.ChiTietHoaDonDichVus, dongMoi));
        }

        // Kết quả ghép dòng đang lưu với dòng tính lại; chưa sửa gì trên hóa đơn.
        private sealed class KetQuaTinhLai
        {
            public int KyId { get; private init; }
            public List<(ChiTietHoaDon? Cu, ChiTietHoaDon? Moi)> HeThong { get; } = new();
            public List<ChiTietHoaDon> TuThem { get; } = new();
            public decimal TongHeThong => HeThong.Sum(d => d.Moi?.TongTien ?? 0m);

            public static KetQuaTinhLai Ghep(int kyId, IEnumerable<ChiTietHoaDon> dongCu, IEnumerable<ChiTietHoaDon> dongMoi)
            {
                var kq = new KetQuaTinhLai { KyId = kyId };
                var cuTheoKhoa = new Dictionary<string, Queue<ChiTietHoaDon>>(StringComparer.OrdinalIgnoreCase);
                var daGap = new HashSet<InvoiceLineKind>();
                foreach (var d in dongCu.Where(x => !x.IsDeleted).OrderBy(x => x.ChiTietHoaDonId))
                {
                    var khoa = InvoiceDraftLines.Khoa(d, daGap.Add);
                    if (khoa == null)
                    {
                        kq.TuThem.Add(d);
                        continue;
                    }

                    if (!cuTheoKhoa.TryGetValue(khoa, out var hang)) cuTheoKhoa[khoa] = hang = new Queue<ChiTietHoaDon>();
                    hang.Enqueue(d);
                }

                foreach (var m in dongMoi)
                {
                    var khoa = InvoiceDraftLines.Khoa(m, _ => true)!;
                    var cu = cuTheoKhoa.TryGetValue(khoa, out var hang) && hang.Count > 0 ? hang.Dequeue() : null;
                    kq.HeThong.Add((cu, m));
                }

                kq.HeThong.AddRange(cuTheoKhoa.Values.SelectMany(h => h).OrderBy(d => d.ChiTietHoaDonId).Select(d => ((ChiTietHoaDon?)d, (ChiTietHoaDon?)null)));
                return kq;
            }

            public InvoiceRecalcPreview XemTruoc(HoaDon hoaDon) => new()
            {
                HoaDonId = hoaDon.HoaDonId,
                MaHoaDon = hoaDon.MaHoaDon,
                SoPhong = hoaDon.HopDong.PhongTro?.SoPhong ?? string.Empty,
                Thang = hoaDon.Thang,
                Nam = hoaDon.Nam,
                TongCu = hoaDon.TongTien,
                TongMoi = TongHeThong + TuThem.Sum(d => d.TongTien),
                CoThayDoi = HeThong.Any(d => d.Cu == null || d.Moi == null || d.Cu.TongTien != d.Moi.TongTien || d.Cu.DonGia != d.Moi.DonGia
                    || d.Cu.SoLuong != d.Moi.SoLuong || d.Cu.TenDichVu != d.Moi.TenDichVu),
                DongHeThong = HeThong.Select(d => new InvoiceRecalcRow(d.Cu?.TenDichVu, d.Cu?.TongTien, d.Moi?.TenDichVu, d.Moi?.TongTien)).ToList(),
                DongTuThem = TuThem.Select(d => new InvoiceRecalcManualRow(d.ChiTietHoaDonId, d.TenDichVu, d.TongTien, CoTheTrung(d.TenDichVu))).ToList()
            };

            // Dòng nhập tay trùng ý với khoản hệ thống vừa tính, ví dụ "Rác" khi dịch vụ "Rác" đã có dòng riêng.
            private bool CoTheTrung(string ten)
            {
                var t = TenGoc(ten);
                if (t.StartsWith("tiền phòng", StringComparison.Ordinal) || t.StartsWith("tiền thuê", StringComparison.Ordinal)) return true;
                return HeThong.Where(d => d.Moi != null).Select(d => TenGoc(d.Moi!.TenDichVu))
                    .Any(h => h.Length > 0 && t.Length > 0 && (h.Contains(t, StringComparison.Ordinal) || t.Contains(h, StringComparison.Ordinal)));
            }

            private static string TenGoc(string ten)
            {
                var i = ten.IndexOf('(');
                return (i >= 0 ? ten[..i] : ten).Trim().ToLowerInvariant();
            }
        }
    }
}
