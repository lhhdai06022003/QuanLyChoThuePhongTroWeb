using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests
{
    public class GhiDienNuocTests
    {
        private static string IndexView() =>
            ViewSource.Read("Areas", "QuanLyNhaTro", "Views", "DienNuoc", "Index.cshtml");

        [Fact]
        public void Index_NapBaFileJsDungThuTu()
        {
            var html = IndexView();
            var iTrangThai = html.IndexOf("<script src=\"~/js/dien-nuoc-trang-thai.js\" asp-append-version=\"true\"></script>", StringComparison.Ordinal);
            var iKho = html.IndexOf("<script src=\"~/js/dien-nuoc-kho.js\" asp-append-version=\"true\"></script>", StringComparison.Ordinal);
            var iBang = html.IndexOf("<script src=\"~/js/chot-dien-nuoc.js\" asp-append-version=\"true\"></script>", StringComparison.Ordinal);

            Assert.True(iTrangThai >= 0, "Thiếu dien-nuoc-trang-thai.js");
            Assert.True(iKho > iTrangThai, "dien-nuoc-kho.js phải nạp sau dien-nuoc-trang-thai.js");
            Assert.True(iBang > iKho, "chot-dien-nuoc.js phải nạp sau dien-nuoc-kho.js");
        }

        [Fact]
        public void Index_BoChotTatCaVaCotChon()
        {
            var html = ViewSource.ReadWithOwnScript("Areas", "QuanLyNhaTro", "Views", "DienNuoc", "Index.cshtml");
            Assert.DoesNotContain("btnSaveData", html);
            Assert.DoesNotContain("dnSelectAll", html);
            Assert.DoesNotContain(">STT<", html);
        }

        [Fact]
        public void Index_CoDuNutLoc()
        {
            var html = IndexView();
            foreach (var loc in new[] { "tat-ca", "chua-ghi", "cho-duyet-anh", "cho-chot", "bat-thuong", "da-chot", "da-khoa" })
            {
                Assert.Contains($"data-loc=\"{loc}\"", html);
            }
        }

        [Fact]
        public void ManDienNuoc_KhongDungDataTables()
        {
            var js = ViewSource.Read("wwwroot", "js", "chot-dien-nuoc.js");
            Assert.DoesNotContain(".DataTable(", js);
        }

        [Fact]
        public void KhongLuuTenKhachVaoNhap()
        {
            var js = ViewSource.Read("wwwroot", "js", "dien-nuoc-kho.js");
            Assert.DoesNotContain("tenNguoiDaiDien", js);
        }

        private static string View(string ten) =>
            ViewSource.Read("Areas", "QuanLyNhaTro", "Views", "DienNuoc", ten);

        [Fact]
        public void Index_NhungDiGhiSoVaDuyetAnh()
        {
            var html = IndexView();
            Assert.Contains("<partial name=\"_DiGhiSo\" />", html);
            Assert.Contains("<partial name=\"_DuyetAnh\" />", html);
            Assert.Contains("id=\"btnDiGhi\"", html);
            Assert.Contains("id=\"btnDuyetAnh\"", html);
        }

        // data-bs-focus="false" để gõ được trong hộp thoại SweetAlert mở chồng lên;
        // không có lớp fade vì nút Quay lại của trình duyệt phải đóng được ngay, kể cả lúc modal đang mở.
        [Theory]
        [InlineData("_DiGhiSo.cshtml", "modalDiGhi")]
        [InlineData("_DuyetAnh.cshtml", "modalDuyetAnh")]
        public void CheDoGhiSo_LaModalToanManHinh(string view, string id)
        {
            var html = View(view);
            Assert.Contains("modal-fullscreen", html);
            var the = Regex.Match(html, $"<div class=\"modal\" id=\"{id}\"[^>]*>");
            Assert.True(the.Success, $"Thiếu khung #{id}");
            Assert.Contains("data-bs-focus=\"false\"", the.Value);
            Assert.Contains("data-bs-keyboard=\"false\"", the.Value);
        }

        [Fact]
        public void DiGhiSo_DungLyDoMacDinh()
        {
            var js = ViewSource.Read("wwwroot", "js", "dien-nuoc-di-ghi.js");
            Assert.Contains("'Nhân viên ghi số trực tiếp tại phòng'", js);
        }

        [Fact]
        public void DuyetAnh_KhongTrungIdVoiModalAnh()
        {
            var ids = new[] { "Index.cshtml", "_DiGhiSo.cshtml", "_DuyetAnh.cshtml", "_AnhChiSoModal.cshtml" }
                .SelectMany(v => Regex.Matches(View(v), "\\sid=\"([^\"@]+)\"").Select(m => m.Groups[1].Value))
                .ToList();
            var trung = ids.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.True(trung.Count == 0, "Id bị trùng: " + string.Join(", ", trung));
        }
    }
}
