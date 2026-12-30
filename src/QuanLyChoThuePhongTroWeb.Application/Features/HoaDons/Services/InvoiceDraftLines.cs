using System;
using System.Collections.Generic;
using System.Linq;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Services
{
    // Các dòng khoản phí do hệ thống tính cho một hợp đồng trong tháng: tiền phòng, điện, nước, dịch vụ cố định, sự cố.
    // Dùng chung cho phát sinh hóa đơn và tính lại bản nháp để hai nơi luôn ra cùng số tiền.
    public static class InvoiceDraftLines
    {
        public const string TienPhongPrefix = "Tiền thuê phòng";

        // Ném InvalidOperationException khi chỉ số mới nhỏ hơn chỉ số cũ.
        public static List<ChiTietHoaDon> Dung(
            IHoaDonCalculatorService calculator,
            HopDong hd,
            DichVuDienNuocCuaPhong ky,
            (decimal SoTien, string DienGiai, int SoNgayO) tienPhong,
            int tongNgayO,
            (decimal Dien, decimal Nuoc) daTinh,
            IEnumerable<DangKyDichVu> dichVus,
            IEnumerable<YeuCauSuCo> suCos)
        {
            var dong = new List<ChiTietHoaDon>();

            if (tienPhong.SoTien > 0)
            {
                dong.Add(new ChiTietHoaDon
                {
                    TenDichVu = tienPhong.DienGiai,
                    DonGia = hd.TienThuePhong,
                    SoLuong = 1,
                    TongTien = tienPhong.SoTien,
                    DichVuId = null
                });
            }

            foreach (var (ten, cu, moi, donGia, daTinhKhac) in new[]
            {
                ("Tiền điện", ky.ChiSoDienCu, ky.ChiSoDienMoi, ky.DonGiaDien, daTinh.Dien),
                ("Tiền nước", ky.ChiSoNuocCu, ky.ChiSoNuocMoi, ky.DonGiaNuoc, daTinh.Nuoc)
            })
            {
                var data = calculator.TinhTienDienNuoc(moi, cu, donGia, ten, tienPhong.SoNgayO, tongNgayO);
                data = PhanBoDienNuoc.GioiHan(data, moi - cu, daTinhKhac, donGia, ten);
                if (data.SoTien > 0)
                {
                    dong.Add(new ChiTietHoaDon
                    {
                        TenDichVu = data.DienGiai,
                        DonGia = donGia,
                        SoLuong = decimal.Round(data.SoLuong, 3, MidpointRounding.AwayFromZero),
                        TongTien = data.SoTien,
                        DichVuId = null
                    });
                }
            }

            foreach (var dk in dichVus)
            {
                var gia = dk.DichVuChiNhanh;
                var dv = gia?.DichVu;
                if (gia == null || dv == null || MeterServiceClassifier.IsMeterBased(dv.LoaiDichVu, dv.TenDichVu, dv.DonVi))
                    continue;

                var data = calculator.TinhTienDichVuCoDinh(gia.GiaDichVu, dk.SoLuong, dv.TenDichVu, dk.NgayBatDau, dk.NgayKetThuc, ky.Thang, ky.Nam, hd.ThoiDiemBatDau, hd.ThoiDiemKetThuc);
                if (data.SoTien > 0)
                {
                    dong.Add(new ChiTietHoaDon
                    {
                        TenDichVu = data.DienGiai,
                        DonGia = gia.GiaDichVu,
                        SoLuong = dk.SoLuong,
                        TongTien = data.SoTien,
                        DichVuId = dv.DichVuId
                    });
                }
            }

            dong.AddRange(InvoiceIncidentLines.BuildIncidentLines(suCos.Where(sc => sc.NguoiThueId == hd.NguoiThueId)));
            return dong;
        }

        // Khóa để ghép dòng đang lưu với dòng tính lại; null là dòng người dùng tự thêm.
        // laDongDauCuaLoai: chỉ dòng điện/nước đầu tiên là dòng theo đồng hồ, dòng cùng loại sau đó (truy thu...) là nhập tay.
        public static string? Khoa(ChiTietHoaDon dong, Func<InvoiceLineKind, bool> laDongDauCuaLoai)
        {
            var ten = (dong.TenDichVu ?? string.Empty).Trim();
            // Dòng gắn dịch vụ mà chưa nạp dịch vụ thì không đoán theo tên: "Nước bình" không phải tiền nước theo đồng hồ.
            var loai = dong.DichVuId.HasValue && dong.DichVu == null ? InvoiceLineKind.Khac : InvoiceMeterLine.Classify(dong.DichVu?.LoaiDichVu, ten);
            if (loai != InvoiceLineKind.Khac)
            {
                return laDongDauCuaLoai(loai) ? loai.ToString() : null;
            }

            if (dong.DichVuId.HasValue) return "dv:" + dong.DichVuId.Value;
            if (ten.StartsWith(TienPhongPrefix, StringComparison.OrdinalIgnoreCase)) return "phong";
            return ten.StartsWith(InvoiceLineNames.SuCoPrefix, StringComparison.OrdinalIgnoreCase) ? "sc:" + ten : null;
        }
    }
}
