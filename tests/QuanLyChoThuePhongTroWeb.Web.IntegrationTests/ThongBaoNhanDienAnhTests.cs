using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests
{
    // Soát tĩnh: ảnh đồng hồ lưu được nhưng máy không đọc được số thì không báo "Thành công"; Select2 tự nhận con trỏ khi mở.
    public class ThongBaoNhanDienAnhTests
    {
        [Fact]
        public void ModalAnh_TaiLenVaThuLai_BaoTheoKetQuaNhanDien()
        {
            var js = ViewSource.Read("wwwroot", "js", "anh-chi-so-modal.js");

            Assert.Contains("baoKetQuaNhanDien(res, 'Tải ảnh và nhận diện thành công.')", js);
            Assert.Contains("baoKetQuaNhanDien(res, 'Thử nhận diện lại thành công.')", js);
            Assert.DoesNotContain("showSuccess(res.message || 'Tải ảnh và nhận diện thành công.')", js);
            Assert.Contains("anh.trangThai !== 3 && anh.trangThai !== 4", js);
        }

        [Fact]
        public void KhachThue_AnhKhongDocDuoc_HienCanhBao()
        {
            var js = ViewSource.Read("wwwroot", "js", "khachthue-chi-so-dien-nuoc.js");

            Assert.Contains("res.data.mauTrangThai === 'orange'", js);
            Assert.Contains("Ảnh đã được gửi nhưng máy chưa đọc được chỉ số.", js);
        }

        [Fact]
        public void ModalAnh_KhongHienMaHeThongTrongGhiChu()
        {
            var js = ViewSource.Read("wwwroot", "js", "anh-chi-so-modal.js");

            Assert.Contains("escapeHtml(boMaHeThong(img.ghiChuXacNhan))", js);
            Assert.Contains("boMaHeThong(res.ghiChuXacNhan)", js);
        }

        [Fact]
        public void KhachThue_NhanTrongDanhSachAnh_DuocXuongDong()
        {
            var css = ViewSource.Read("wwwroot", "css", "diennuoc.css").Replace("\r\n", "\n");
            var dau = css.IndexOf(".kt-page .kt-img-card .status {", System.StringComparison.Ordinal);

            Assert.True(dau > css.IndexOf(".kt-page .kt-meter .status {", System.StringComparison.Ordinal));
            Assert.Contains("white-space: normal", css[dau..css.IndexOf('}', dau)]);
        }

        [Fact]
        public void Select2_MoDanhSach_DuaConTroVaoOTim()
        {
            Assert.Contains("'select2:open'", ViewSource.Read("wwwroot", "js", "site.js"));
        }
    }
}
