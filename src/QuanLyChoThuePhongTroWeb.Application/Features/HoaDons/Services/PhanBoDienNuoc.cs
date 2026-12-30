using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Common.Formatting;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Services
{
    // Chia số điện nước của một phòng cho các hợp đồng trong tháng. Đồng hồ đo số dùng thật nên một hợp đồng thì trả đủ,
    // kể cả vào hoặc ra giữa tháng; nhiều hợp đồng thì chia theo số ngày ở của từng hợp đồng trên tổng số ngày có người ở.
    public static class PhanBoDienNuoc
    {
        // Sai số do làm tròn số lượng 3 chữ số thập phân, không coi là vượt phần còn lại.
        private const decimal SaiSoLamTron = 0.001m;

        // Tổng số ngày ở trong tháng của mọi hợp đồng của phòng: mẫu số khi chia, thay cho số ngày trong tháng.
        public static int TongNgayO(IHoaDonCalculatorService calculator, IEnumerable<(DateTime BatDau, DateTime? KetThuc)> hopDongs, int thang, int nam)
        {
            return Math.Max(1, hopDongs.Sum(h => Math.Max(0, calculator.TinhTienPhong(0m, h.BatDau, h.KetThuc, thang, nam).SoNgayO)));
        }

        // Số điện, nước đã tính ở các hóa đơn còn hiệu lực của hợp đồng khác cùng phòng, cùng kỳ (khóa là PhongTroId).
        // Khách cũ trả phòng đã trả đủ số đồng hồ thì khách mới vào cùng tháng không bị tính lại phần đó.
        // boQuaHoaDonId: hóa đơn đang được tính lại, không coi số của chính nó là phần hợp đồng khác đã tính.
        public static async Task<IReadOnlyDictionary<int, (decimal Dien, decimal Nuoc)>> TaiDaTinhAsync(
            IHoaDonStore store,
            IReadOnlyList<HopDong> hopDongs,
            IReadOnlySet<int> hopDongCoHoaDon,
            IReadOnlyDictionary<int, DichVuDienNuocCuaPhong> kyTheoPhong,
            CancellationToken ct = default,
            int boQuaHoaDonId = 0)
        {
            var kyCanXem = hopDongs
                .GroupBy(h => h.PhongTroId)
                .Where(g => g.Count() > 1 && g.Any(h => hopDongCoHoaDon.Contains(h.HopDongId)) && kyTheoPhong.ContainsKey(g.Key))
                .Select(g => kyTheoPhong[g.Key])
                .ToList();
            var daTinh = new Dictionary<int, (decimal Dien, decimal Nuoc)>();
            if (kyCanXem.Count == 0)
            {
                return daTinh;
            }

            var hoaDons = await store.GetInvoicesByMeterReadingIdsAsync(kyCanXem.Select(k => k.DichVuDienNuocCuaPhongId).ToList(), ct);
            foreach (var ky in kyCanXem)
            {
                // Store trả cả bản đã hủy, đã xóa: không lọc thì hủy rồi lập lại sẽ trừ hai lần.
                var cungKy = hoaDons.Where(h => !h.IsDeleted && h.DichVuDienNuocCuaPhongId == ky.DichVuDienNuocCuaPhongId && h.HoaDonId != boQuaHoaDonId).ToList();
                daTinh[ky.PhongTroId] = (
                    cungKy.Sum(h => SoLuongDongDau(h, LoaiDichVu.Dien, "điện")),
                    cungKy.Sum(h => SoLuongDongDau(h, LoaiDichVu.Nuoc, "nước")));
            }

            return daTinh;
        }

        // Không tính quá phần đồng hồ chưa có hóa đơn nào tính.
        public static (decimal SoLuong, decimal SoTien, string DienGiai) GioiHan(
            (decimal SoLuong, decimal SoTien, string DienGiai) data, decimal tongTieuThu, decimal daTinh, decimal donGia, string tenDichVu)
        {
            var conLai = Math.Max(0m, tongTieuThu - daTinh);
            if (daTinh <= 0 || data.SoLuong <= conLai + SaiSoLamTron)
            {
                return data;
            }

            return (conLai, InvoiceMoney.RoundVnd(conLai * donGia), $"{tenDichVu} (phần còn lại {ChiSo.DinhDang(conLai)}, hợp đồng khác trong tháng đã tính {ChiSo.DinhDang(daTinh)})");
        }

        // Chỉ dòng đầu là dòng hệ thống theo đồng hồ; dòng cùng loại nhập tay (truy thu...) không phải số của kỳ này.
        private static decimal SoLuongDongDau(HoaDon hoaDon, LoaiDichVu loai, string tuKhoa)
        {
            return hoaDon.ChiTietHoaDonDichVus
                .Where(x => !x.IsDeleted && InvoiceMeterLine.IsMeterLine(x.DichVu?.LoaiDichVu, x.TenDichVu, loai, tuKhoa))
                .OrderBy(x => x.ChiTietHoaDonId)
                .Select(x => x.SoLuong)
                .FirstOrDefault();
        }
    }
}
