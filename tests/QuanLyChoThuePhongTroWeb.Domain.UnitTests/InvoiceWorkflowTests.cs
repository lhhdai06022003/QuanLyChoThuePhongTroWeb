using System;
using System.Linq;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Domain.UnitTests
{
    public class InvoiceWorkflowTests
    {
        private static readonly DateTime LucXoa = new(2026, 12, 29, 3, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void XoaBanNhap_DanhDauXoa_GiuTrangThaiNhap_GhiLichSu()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };

            hoaDon.XoaBanNhap(5, LucXoa);

            Assert.True(hoaDon.IsDeleted);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, hoaDon.TrangThaiPhatHanh);
            var lichSu = Assert.Single(hoaDon.LichSuTrangThaiHoaDons);
            Assert.Equal((5, LucXoa), (lichSu.NguoiThucHienId, lichSu.NgayThucHien));
            Assert.Throws<InvalidOperationException>(() => hoaDon.XoaBanNhap(5, LucXoa));
        }

        [Theory]
        [InlineData(TrangThaiPhatHanhHoaDon.ChoDuyet, TrangThaiHoaDon.ChuaThanhToan)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaGui, TrangThaiHoaDon.ChuaThanhToan)]
        [InlineData(TrangThaiPhatHanhHoaDon.Nhap, TrangThaiHoaDon.DaThanhToan)]
        public void XoaVaTinhLai_ChiChoBanNhapChuaThu(TrangThaiPhatHanhHoaDon phatHanh, TrangThaiHoaDon thanhToan)
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = phatHanh, TrangThaiHoaDon = thanhToan };

            Assert.Throws<InvalidOperationException>(() => hoaDon.XoaBanNhap(5, LucXoa));
            Assert.Throws<InvalidOperationException>(() => hoaDon.TinhLaiBanNhap(5, 1m, "x", LucXoa));
            Assert.Equal((false, 1_000_000m), (hoaDon.IsDeleted, hoaDon.TongTien));
        }

        [Fact]
        public void HoaDon_DefaultValues_AreCorrect()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };

            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, hoaDon.TrangThaiPhatHanh);
            Assert.Equal(TrangThaiHoaDon.ChuaThanhToan, hoaDon.TrangThaiHoaDon);
            Assert.False(hoaDon.ChoPhepThanhToanMotPhan);
            Assert.Null(hoaDon.SoTienThanhToanToiThieu);
        }

        [Fact]
        public void HoaDon_FullHappyPath_Nhap_To_ChoDuyet_To_DaChot_To_DaGui_Succeeds()
        {
            var hoaDon = new HoaDon { TongTien = 2_000_000m };

            // 1. Nhap -> ChoDuyet
            hoaDon.GuiDuyet(nguoiThucHienId: 10, lyDo: "Nhân viên gửi duyệt nháp");
            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, hoaDon.TrangThaiPhatHanh);

            // 2. ChoDuyet -> DaChot
            hoaDon.ChotHoaDon(nguoiChotId: 5, lyDo: "Admin chốt hóa đơn");
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaChot, hoaDon.TrangThaiPhatHanh);
            Assert.Equal(5, hoaDon.NguoiChotId);
            Assert.NotNull(hoaDon.NgayChot);

            // 3. DaChot -> DaGui
            var guiNow = DateTime.UtcNow;
            hoaDon.GuiHoaDon(5, guiNow, guiNow.AddDays(7), guiNow.AddHours(24), "Công bố lên cổng khách thuê");
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaGui, hoaDon.TrangThaiPhatHanh);
            Assert.NotNull(hoaDon.NgayGui);

            Assert.Equal(3, hoaDon.LichSuTrangThaiHoaDons.Count);
            var historyList = hoaDon.LichSuTrangThaiHoaDons.ToList();

            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, historyList[0].TrangThaiPhatHanhCu);
            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, historyList[0].TrangThaiPhatHanhMoi);
            Assert.Equal(10, historyList[0].NguoiThucHienId);

            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, historyList[1].TrangThaiPhatHanhCu);
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaChot, historyList[1].TrangThaiPhatHanhMoi);
            Assert.Equal(5, historyList[1].NguoiThucHienId);

            Assert.Equal(TrangThaiPhatHanhHoaDon.DaChot, historyList[2].TrangThaiPhatHanhCu);
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaGui, historyList[2].TrangThaiPhatHanhMoi);
            Assert.Equal(5, historyList[2].NguoiThucHienId);
        }

        [Fact]
        public void HoaDon_TraLai_FromChoDuyet_ToNhap_WithReason_Succeeds()
        {
            var hoaDon = new HoaDon { TongTien = 1_500_000m };
            hoaDon.GuiDuyet(nguoiThucHienId: 10);

            hoaDon.TraLai(nguoiThucHienId: 1, lyDo: "Chỉ số nước chưa khớp ảnh đồng hồ");

            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, hoaDon.TrangThaiPhatHanh);
            Assert.Equal(2, hoaDon.LichSuTrangThaiHoaDons.Count);

            var traLaiHistory = hoaDon.LichSuTrangThaiHoaDons.Last();
            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, traLaiHistory.TrangThaiPhatHanhCu);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, traLaiHistory.TrangThaiPhatHanhMoi);
            Assert.Equal("Chỉ số nước chưa khớp ảnh đồng hồ", traLaiHistory.LyDo);
            Assert.Equal(1, traLaiHistory.NguoiThucHienId);
        }

        [Fact]
        public void HoaDon_TraLai_WithoutReason_Or_NotFromChoDuyet_ThrowsException()
        {
            var hoaDon = new HoaDon { TongTien = 1_500_000m };

            // Từ Nhap không thể trả lại
            Assert.Throws<InvalidOperationException>(() => hoaDon.TraLai(1, "Lý do hợp lệ"));

            hoaDon.GuiDuyet(10);

            // Lý do rỗng hoặc null bị từ chối
            Assert.Throws<ArgumentException>(() => hoaDon.TraLai(1, ""));
            Assert.Throws<ArgumentException>(() => hoaDon.TraLai(1, "   "));
        }

        [Fact]
        public void HoaDon_ChotThangTuNhap_Or_ChotLap_ThrowsInvalidOperationException()
        {
            var hoaDon = new HoaDon { TongTien = 2_000_000m };

            // Chốt thẳng từ Nháp bị từ chối
            var exNhap = Assert.Throws<InvalidOperationException>(() => hoaDon.ChotHoaDon(nguoiChotId: 5));
            Assert.Contains("chờ duyệt", exNhap.Message, StringComparison.OrdinalIgnoreCase);

            hoaDon.GuiDuyet(10);
            hoaDon.ChotHoaDon(5);
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaChot, hoaDon.TrangThaiPhatHanh);

            // Chốt lặp khi đã chốt bị từ chối
            Assert.Throws<InvalidOperationException>(() => hoaDon.ChotHoaDon(5));
        }

        [Fact]
        public void HoaDon_GuiHoaDon_NotFromDaChot_Or_GuiLap_ThrowsInvalidOperationException()
        {
            var hoaDon = new HoaDon { TongTien = 2_000_000m };

            // Từ Nháp không thể gửi
            Assert.Throws<InvalidOperationException>(() => hoaDon.GuiHoaDon(1, DateTime.UtcNow, DateTime.UtcNow.AddDays(7), DateTime.UtcNow.AddHours(24)));

            hoaDon.GuiDuyet(10);
            // Từ Chờ duyệt không thể gửi
            Assert.Throws<InvalidOperationException>(() => hoaDon.GuiHoaDon(1, DateTime.UtcNow, DateTime.UtcNow.AddDays(7), DateTime.UtcNow.AddHours(24)));

            hoaDon.ChotHoaDon(1);
            hoaDon.GuiHoaDon(1, DateTime.UtcNow, DateTime.UtcNow.AddDays(7), DateTime.UtcNow.AddHours(24));
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaGui, hoaDon.TrangThaiPhatHanh);

            // Gửi lặp khi đã gửi bị từ chối
            Assert.Throws<InvalidOperationException>(() => hoaDon.GuiHoaDon(1, DateTime.UtcNow, DateTime.UtcNow.AddDays(7), DateTime.UtcNow.AddHours(24)));
        }

        [Fact]
        public void HoaDon_DaHuy_IsTerminalState_CannotTransitionToAnyState_AndMarksIsDeleted()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };
            hoaDon.GuiDuyet(10);
            hoaDon.ChotHoaDon(1);

            hoaDon.HuyHoaDon(nguoiHuyId: 1, lyDo: "Khách hủy hợp đồng");

            Assert.Equal(TrangThaiPhatHanhHoaDon.DaHuy, hoaDon.TrangThaiPhatHanh);
            Assert.True(hoaDon.IsDeleted);

            // Đã hủy là trạng thái cuối: không thể chuyển sang bất kỳ trạng thái nào
            Assert.Throws<InvalidOperationException>(() => hoaDon.GuiDuyet(10));
            Assert.Throws<InvalidOperationException>(() => hoaDon.TraLai(1, "Lý do"));
            Assert.Throws<InvalidOperationException>(() => hoaDon.ChotHoaDon(1));
            Assert.Throws<InvalidOperationException>(() => hoaDon.GuiHoaDon(1, DateTime.UtcNow, DateTime.UtcNow.AddDays(7), DateTime.UtcNow.AddHours(24)));
            Assert.Throws<InvalidOperationException>(() => hoaDon.HuyHoaDon(1, "Hủy lần hai"));
        }

        [Fact]
        public void HoaDon_HuyHoaDon_OnlyAllowedWhenDaChotOrDaGui_AndNotFullyPaid()
        {
            // 1. Nhap không thể hủy
            var hoaDonNhap = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.Nhap };
            var exNhap = Assert.Throws<InvalidOperationException>(() => hoaDonNhap.HuyHoaDon(1, "Hủy nháp"));
            Assert.Contains("đã chốt hoặc đã gửi", exNhap.Message);

            // 2. ChoDuyet không thể hủy
            var hoaDonChoDuyet = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.ChoDuyet };
            var exChoDuyet = Assert.Throws<InvalidOperationException>(() => hoaDonChoDuyet.HuyHoaDon(1, "Hủy chờ duyệt"));
            Assert.Contains("đã chốt hoặc đã gửi", exChoDuyet.Message);

            // 3. DaChot có thể hủy
            var hoaDonDaChot = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaChot };
            hoaDonDaChot.HuyHoaDon(1, "Hủy hóa đơn đã chốt");
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaHuy, hoaDonDaChot.TrangThaiPhatHanh);
            Assert.True(hoaDonDaChot.IsDeleted);

            // 4. DaGui có thể hủy
            var hoaDonDaGui = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaGui };
            hoaDonDaGui.HuyHoaDon(1, "Hủy hóa đơn đã gửi");
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaHuy, hoaDonDaGui.TrangThaiPhatHanh);
            Assert.True(hoaDonDaGui.IsDeleted);

            // 5. DaThanhToan không thể hủy dù ở DaChot hay DaGui
            var hoaDonDaThanhToan = new HoaDon
            {
                TongTien = 1_000_000m,
                TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaGui,
                TrangThaiHoaDon = TrangThaiHoaDon.DaThanhToan
            };
            var exDaThanhToan = Assert.Throws<InvalidOperationException>(() => hoaDonDaThanhToan.HuyHoaDon(1, "Hủy đã thanh toán"));
            Assert.Contains("đã thanh toán đầy đủ", exDaThanhToan.Message);
        }

        [Fact]
        public void HoaDon_CannotRequestPayment_IfNotDaGui()
        {
            // Luật mới (đợt 2B): chỉ hóa đơn DaGui mới được tạo yêu cầu thanh toán, DaChot không còn được phép.
            var hoaDonNhap = new HoaDon
            {
                TongTien = 1_000_000m,
                TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.Nhap
            };

            var ex = Assert.Throws<InvalidOperationException>(() => hoaDonNhap.KiemTraDuDieuKienYeuCauThanhToan());
            Assert.Contains("đã gửi cho khách thuê", ex.Message, StringComparison.OrdinalIgnoreCase);

            hoaDonNhap.GuiDuyet(10);
            hoaDonNhap.ChotHoaDon(nguoiChotId: 1);

            // DaChot vẫn bị từ chối theo luật mới
            var exDaChot = Assert.Throws<InvalidOperationException>(() => hoaDonNhap.KiemTraDuDieuKienYeuCauThanhToan());
            Assert.Contains("đã gửi cho khách thuê", exDaChot.Message, StringComparison.OrdinalIgnoreCase);

            var guiNow = DateTime.UtcNow;
            hoaDonNhap.GuiHoaDon(1, guiNow, guiNow.AddDays(7), guiNow.AddHours(24));
            Assert.True(hoaDonNhap.KiemTraDuDieuKienYeuCauThanhToan());
        }

        [Fact]
        public void GuiHoaDon_FromDaChot_SetsDaGuiNgayGuiHanAndSingleHistory()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };
            hoaDon.GuiDuyet(10);
            hoaDon.ChotHoaDon(1);

            var nowUtc = DateTime.UtcNow;
            var han = nowUtc.AddDays(7);
            hoaDon.GuiHoaDon(5, nowUtc, han, nowUtc.AddHours(24), "Công bố lên cổng khách thuê");

            Assert.Equal(TrangThaiPhatHanhHoaDon.DaGui, hoaDon.TrangThaiPhatHanh);
            Assert.Equal(nowUtc, hoaDon.NgayGui);
            Assert.Equal(nowUtc, hoaDon.NgayCapNhat);
            Assert.Equal(han, hoaDon.HanThanhToan);

            var guiHistory = hoaDon.LichSuTrangThaiHoaDons.Single(h => h.TrangThaiPhatHanhMoi == TrangThaiPhatHanhHoaDon.DaGui);
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaChot, guiHistory.TrangThaiPhatHanhCu);
            Assert.Equal(5, guiHistory.NguoiThucHienId);
            Assert.Equal(nowUtc, guiHistory.NgayThucHien);
            Assert.Equal(1, hoaDon.LichSuTrangThaiHoaDons.Count(h => h.TrangThaiPhatHanhMoi == TrangThaiPhatHanhHoaDon.DaGui));
        }

        [Fact]
        public void GuiHoaDon_KeepsExistingHanThanhToan()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };
            hoaDon.GuiDuyet(10);
            hoaDon.ChotHoaDon(1);

            var existingHan = DateTime.UtcNow.AddDays(20);
            hoaDon.HanThanhToan = existingHan;

            var nowUtc = DateTime.UtcNow;
            hoaDon.GuiHoaDon(5, nowUtc, nowUtc.AddDays(7), nowUtc.AddHours(24));

            Assert.Equal(existingHan, hoaDon.HanThanhToan);
        }

        private static HoaDon MakeDaChotHoaDon()
        {
            var hd = new HoaDon { TongTien = 1_000_000m };
            hd.GuiDuyet(10);
            hd.ChotHoaDon(1);
            return hd;
        }

        [Fact]
        public void GuiHoaDon_DatHanPhanHoi()
        {
            var hoaDon = MakeDaChotHoaDon();
            var now = DateTime.UtcNow;
            var hanPhanHoi = now.AddHours(48);

            hoaDon.GuiHoaDon(5, now, now.AddDays(7), hanPhanHoi);

            Assert.Equal(hanPhanHoi, hoaDon.HanPhanHoi);
        }

        [Fact]
        public void GuiHoaDon_HanPhanHoiKhongQuaHanThanhToan()
        {
            var hoaDon = MakeDaChotHoaDon();
            var now = DateTime.UtcNow;
            var hanThanhToan = now.AddDays(2);

            hoaDon.GuiHoaDon(5, now, hanThanhToan, now.AddHours(168));

            Assert.Equal(hanThanhToan, hoaDon.HanPhanHoi);
        }

        [Fact]
        public void GuiHoaDon_HanPhanHoiKhongHopLe_NemLoi()
        {
            var now = DateTime.UtcNow;

            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChotHoaDon().GuiHoaDon(1, now, now.AddDays(7), now));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChotHoaDon().GuiHoaDon(1, now, now.AddDays(7), now.AddHours(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChotHoaDon().GuiHoaDon(1, now, now.AddDays(7), DateTime.SpecifyKind(now.AddHours(24), DateTimeKind.Local)));
        }

        [Theory]
        [InlineData(TrangThaiPhatHanhHoaDon.Nhap)]
        [InlineData(TrangThaiPhatHanhHoaDon.ChoDuyet)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaGui)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaHuy)]
        public void GuiHoaDon_NotFromDaChot_ThrowsInvalidOperationException(TrangThaiPhatHanhHoaDon status)
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = status };
            var nowUtc = DateTime.UtcNow;

            Assert.Throws<InvalidOperationException>(() => hoaDon.GuiHoaDon(1, nowUtc, nowUtc.AddDays(7), nowUtc.AddHours(24)));
        }

        [Fact]
        public void GuiHoaDon_InvalidArguments_ThrowsArgumentOutOfRangeException()
        {
            var now = DateTime.UtcNow;

            HoaDon MakeDaChot()
            {
                var hd = new HoaDon { TongTien = 1_000_000m };
                hd.GuiDuyet(10);
                hd.ChotHoaDon(1);
                return hd;
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChot().GuiHoaDon(0, now, now.AddDays(7), now.AddHours(24)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChot().GuiHoaDon(-1, now, now.AddDays(7), now.AddHours(24)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChot().GuiHoaDon(1, DateTime.SpecifyKind(now, DateTimeKind.Local), now.AddDays(7), now.AddHours(24)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChot().GuiHoaDon(1, DateTime.SpecifyKind(now, DateTimeKind.Unspecified), now.AddDays(7), now.AddHours(24)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChot().GuiHoaDon(1, now, now, now.AddHours(24)));
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeDaChot().GuiHoaDon(1, now, now.AddSeconds(-1), now.AddHours(24)));
        }

        [Theory]
        [InlineData(TrangThaiPhatHanhHoaDon.Nhap)]
        [InlineData(TrangThaiPhatHanhHoaDon.ChoDuyet)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaChot)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaHuy)]
        public void KiemTraDuDieuKienYeuCauThanhToan_Rejects_WhenNotDaGui(TrangThaiPhatHanhHoaDon status)
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = status };

            var ex = Assert.Throws<InvalidOperationException>(() => hoaDon.KiemTraDuDieuKienYeuCauThanhToan());
            Assert.Contains("Chỉ hóa đơn đã gửi cho khách thuê mới được tạo yêu cầu thanh toán.", ex.Message);
        }

        [Fact]
        public void KiemTraDuDieuKienYeuCauThanhToan_Rejects_WhenDaGuiButIsDeleted()
        {
            var hoaDon = new HoaDon
            {
                TongTien = 1_000_000m,
                TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaGui,
                IsDeleted = true
            };

            var ex = Assert.Throws<InvalidOperationException>(() => hoaDon.KiemTraDuDieuKienYeuCauThanhToan());
            Assert.Contains("Chỉ hóa đơn đã gửi cho khách thuê mới được tạo yêu cầu thanh toán.", ex.Message);
        }

        [Fact]
        public void KiemTraDuDieuKienYeuCauThanhToan_Rejects_WhenDaGuiAndDaThanhToan()
        {
            var hoaDon = new HoaDon
            {
                TongTien = 1_000_000m,
                TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaGui,
                TrangThaiHoaDon = TrangThaiHoaDon.DaThanhToan
            };

            var ex = Assert.Throws<InvalidOperationException>(() => hoaDon.KiemTraDuDieuKienYeuCauThanhToan());
            Assert.Contains("đã được thanh toán hoàn tất", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData(TrangThaiHoaDon.ChuaThanhToan)]
        [InlineData(TrangThaiHoaDon.ThanhToanMotPhan)]
        public void KiemTraDuDieuKienYeuCauThanhToan_DaGuiUnpaidOrPartial_ReturnsTrue(TrangThaiHoaDon trangThaiThanhToan)
        {
            var hoaDon = new HoaDon
            {
                TongTien = 1_000_000m,
                TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaGui,
                TrangThaiHoaDon = trangThaiThanhToan
            };

            Assert.True(hoaDon.KiemTraDuDieuKienYeuCauThanhToan());
        }

        [Fact]
        public void HoaDon_ConfigurePartialPayment_ValidatesMinimumAmount()
        {
            var hoaDon = new HoaDon { TongTien = 5_000_000m };

            // Bật nhưng số tiền <= 0 -> Lỗi
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                hoaDon.CauHinhThanhToanMotPhan(choPhep: true, soTienToiThieu: 0m));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                hoaDon.CauHinhThanhToanMotPhan(choPhep: true, soTienToiThieu: -100_000m));

            // Bật nhưng số tiền > tổng hóa đơn -> Lỗi
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                hoaDon.CauHinhThanhToanMotPhan(choPhep: true, soTienToiThieu: 5_000_001m));

            // Hợp lệ
            hoaDon.CauHinhThanhToanMotPhan(choPhep: true, soTienToiThieu: 2_000_000m);
            Assert.True(hoaDon.ChoPhepThanhToanMotPhan);
            Assert.Equal(2_000_000m, hoaDon.SoTienThanhToanToiThieu);

            // Tắt
            hoaDon.CauHinhThanhToanMotPhan(choPhep: false, soTienToiThieu: null);
            Assert.False(hoaDon.ChoPhepThanhToanMotPhan);
            Assert.Null(hoaDon.SoTienThanhToanToiThieu);
        }

        [Fact]
        public void HoaDon_KhoiTaoNhap_AddsSingleHistoryRow_FromNullToNhap()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };

            hoaDon.KhoiTaoNhap(5);

            Assert.Single(hoaDon.LichSuTrangThaiHoaDons);
            var history = hoaDon.LichSuTrangThaiHoaDons.Single();
            Assert.Null(history.TrangThaiPhatHanhCu);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, history.TrangThaiPhatHanhMoi);
            Assert.Equal(TrangThaiHoaDon.ChuaThanhToan, history.TrangThaiThanhToanCu);
            Assert.Equal(TrangThaiHoaDon.ChuaThanhToan, history.TrangThaiThanhToanMoi);
            Assert.Equal(5, history.NguoiThucHienId);
            Assert.Equal("Tạo hóa đơn nháp", history.LyDo);
        }

        [Fact]
        public void HoaDon_KhoiTaoNhap_Throws_WhenCalledTwice_OrNotNhap_OrInvalidActor()
        {
            var hoaDon1 = new HoaDon { TongTien = 1_000_000m };
            hoaDon1.KhoiTaoNhap(5);
            Assert.Throws<InvalidOperationException>(() => hoaDon1.KhoiTaoNhap(5));

            var hoaDon2 = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.ChoDuyet };
            Assert.Throws<InvalidOperationException>(() => hoaDon2.KhoiTaoNhap(5));

            var hoaDon3 = new HoaDon { TongTien = 1_000_000m };
            Assert.Throws<ArgumentOutOfRangeException>(() => hoaDon3.KhoiTaoNhap(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => hoaDon3.KhoiTaoNhap(-1));
        }

        [Fact]
        public void HoaDon_HuyHoaDon_Throws_WhenPartiallyPaid()
        {
            var hoaDon = new HoaDon
            {
                TongTien = 2_000_000m,
                TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaChot,
                TrangThaiHoaDon = TrangThaiHoaDon.ThanhToanMotPhan
            };

            var ex = Assert.Throws<InvalidOperationException>(() => hoaDon.HuyHoaDon(1, "Hủy hóa đơn"));
            Assert.Contains("thanh toán", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        private static readonly DateTime MocNow = new(2026, 10, 10, 3, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void HoaDon_GuiDuyet_DoesNotSetHanPhanHoi()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };

            hoaDon.GuiDuyet(3, "Nhân viên gửi duyệt");

            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, hoaDon.TrangThaiPhatHanh);
            Assert.Null(hoaDon.HanPhanHoi);
        }

        [Fact]
        public void HoaDon_GuiDuyet_ClearsExistingHanPhanHoi()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m, HanPhanHoi = MocNow.AddHours(24) };

            hoaDon.GuiDuyet(3, "Nhân viên gửi duyệt");

            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, hoaDon.TrangThaiPhatHanh);
            Assert.Null(hoaDon.HanPhanHoi);
        }

        [Fact]
        public void HoaDon_MoLaiDeDieuChinh_FromChoDuyetWithHan_GoesBackToNhapKeepingHan()
        {
            // Hóa đơn ChoDuyet còn hạn phản hồi từ luồng cũ.
            var han = MocNow.AddHours(24);
            var hoaDon = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.ChoDuyet, HanPhanHoi = han };
            var later = MocNow.AddHours(2);

            hoaDon.MoLaiDeDieuChinh(9, later, "[DIEU_CHINH] lý do");

            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, hoaDon.TrangThaiPhatHanh);
            Assert.Equal(han, hoaDon.HanPhanHoi);
            Assert.Equal(later, hoaDon.NgayCapNhat);
            var history = Assert.Single(hoaDon.LichSuTrangThaiHoaDons);
            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, history.TrangThaiPhatHanhCu);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, history.TrangThaiPhatHanhMoi);
            Assert.Equal(TrangThaiHoaDon.ChuaThanhToan, history.TrangThaiThanhToanCu);
            Assert.Equal(TrangThaiHoaDon.ChuaThanhToan, history.TrangThaiThanhToanMoi);
            Assert.Equal(9, history.NguoiThucHienId);
            Assert.Equal(later, history.NgayThucHien);
            Assert.Equal("[DIEU_CHINH] lý do", history.LyDo);
        }

        [Fact]
        public void HoaDon_MoLaiDeDieuChinh_FromChoDuyetWithoutHan_GoesBackToNhap()
        {
            // Hóa đơn lập tay (không có hạn phản hồi) cũng mở lại được.
            var hoaDon = new HoaDon { TongTien = 1_000_000m };
            hoaDon.GuiDuyet(3, "Nhân viên gửi duyệt");

            hoaDon.MoLaiDeDieuChinh(9, MocNow, "[DIEU_CHINH] lý do");

            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, hoaDon.TrangThaiPhatHanh);
            Assert.Null(hoaDon.HanPhanHoi);
        }

        [Fact]
        public void MoLaiTuDaChot_VeNhap_XoaNguoiChot()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };
            hoaDon.GuiDuyet(3, "Nhân viên gửi duyệt");
            hoaDon.ChotHoaDon(1, "Quản trị viên chốt");
            Assert.Equal(1, hoaDon.NguoiChotId);
            Assert.NotNull(hoaDon.NgayChot);

            hoaDon.MoLaiDeDieuChinh(1, MocNow, "[DIEU_CHINH] lý do");

            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, hoaDon.TrangThaiPhatHanh);
            Assert.Null(hoaDon.NguoiChotId);
            Assert.Null(hoaDon.NgayChot);
            Assert.Equal(MocNow, hoaDon.NgayCapNhat);
            var history = hoaDon.LichSuTrangThaiHoaDons.Last();
            Assert.Equal(TrangThaiPhatHanhHoaDon.DaChot, history.TrangThaiPhatHanhCu);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, history.TrangThaiPhatHanhMoi);
            Assert.Equal("[DIEU_CHINH] lý do", history.LyDo);
        }

        [Fact]
        public void MoLaiTuNhap_NemLoi()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m };

            var ex = Assert.Throws<InvalidOperationException>(() => hoaDon.MoLaiDeDieuChinh(9, MocNow, "lý do"));

            Assert.Equal("Chỉ hóa đơn chờ duyệt hoặc đã chốt mới có thể mở lại để điều chỉnh.", ex.Message);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, hoaDon.TrangThaiPhatHanh);
            Assert.Empty(hoaDon.LichSuTrangThaiHoaDons);
        }

        [Theory]
        [InlineData(TrangThaiPhatHanhHoaDon.DaGui)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaHuy)]
        public void HoaDon_MoLaiDeDieuChinh_Throws_WhenNotChoDuyetOrDaChot(TrangThaiPhatHanhHoaDon status)
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = status, HanPhanHoi = MocNow.AddHours(24) };

            Assert.Throws<InvalidOperationException>(() => hoaDon.MoLaiDeDieuChinh(9, MocNow, "lý do"));
            Assert.Equal(status, hoaDon.TrangThaiPhatHanh);
        }

        [Fact]
        public void HoaDon_MoLaiDeDieuChinh_Throws_WhenArgumentsInvalid()
        {
            var hoaDon = new HoaDon { TongTien = 1_000_000m, TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.ChoDuyet, HanPhanHoi = MocNow.AddHours(24) };

            Assert.Throws<ArgumentOutOfRangeException>(() => hoaDon.MoLaiDeDieuChinh(0, MocNow, "lý do"));
            Assert.Throws<ArgumentOutOfRangeException>(() => hoaDon.MoLaiDeDieuChinh(-1, MocNow, "lý do"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                hoaDon.MoLaiDeDieuChinh(9, DateTime.SpecifyKind(MocNow, DateTimeKind.Unspecified), "lý do"));
            Assert.Throws<ArgumentException>(() => hoaDon.MoLaiDeDieuChinh(9, MocNow, " "));
            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, hoaDon.TrangThaiPhatHanh);
        }

        [Fact]
        public void HoaDon_KhoiTaoNhap_UsesCustomReason_AndDefaultsToTaoHoaDonNhap()
        {
            var macDinh = new HoaDon();
            macDinh.KhoiTaoNhap(5);
            Assert.Equal("Tạo hóa đơn nháp", Assert.Single(macDinh.LichSuTrangThaiHoaDons).LyDo);

            var tuyChinh = new HoaDon();
            tuyChinh.KhoiTaoNhap(5, "[DIEU_CHINH] Tạo hóa đơn thay thế sau điều chỉnh");
            Assert.Equal("[DIEU_CHINH] Tạo hóa đơn thay thế sau điều chỉnh", Assert.Single(tuyChinh.LichSuTrangThaiHoaDons).LyDo);

            Assert.Throws<ArgumentException>(() => new HoaDon().KhoiTaoNhap(5, " "));
        }
    }
}
