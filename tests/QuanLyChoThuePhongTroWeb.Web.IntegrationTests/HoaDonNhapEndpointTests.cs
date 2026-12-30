using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests
{
    // HTTP của xóa và tính lại hóa đơn nháp, và lời nhắc khi đổi dịch vụ mà phòng còn bản nháp.
    [Collection(WebTestCollection.Name)]
    public class HoaDonNhapEndpointTests
    {
        private readonly CustomWebApplicationFactory _factory;
        public HoaDonNhapEndpointTests(CustomWebApplicationFactory factory) { _factory = factory; }

        // Bản nháp tháng trước (hợp đồng mẫu bắt đầu hai tháng trước nên đủ ngày ở): tiền phòng 1.900.000 đang sai, đúng là 2.000.000.
        private async Task<(BranchScopeWorld W, int NhapA, int NhapB, int GiaA, DateTime Ky)> SeedAsync()
        {
            var w = await BranchScopeKit.SeedAsync(_factory);
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var ky = DateTime.UtcNow.AddHours(7).AddMonths(-1);
            var ids = new int[2];
            foreach (var (i, phong, hopDong) in new[] { (0, w.RoomA, w.ContractA), (1, w.RoomB, w.ContractB) })
            {
                var hd = new HoaDon
                {
                    MaHoaDon = "HDN-" + Guid.NewGuid().ToString("N")[..8], HopDongId = hopDong, Thang = ky.Month, Nam = ky.Year, TongTien = 1900000m,
                    DichVuDienNuocCuaPhong = new DichVuDienNuocCuaPhong { PhongTroId = phong, Thang = ky.Month, Nam = ky.Year, TrangThaiGhiNhan = TrangThaiGhiNhan.DaDuyet },
                    ChiTietHoaDonDichVus = { new ChiTietHoaDon { TenDichVu = "Tiền thuê phòng", DonGia = 1900000m, SoLuong = 1, TongTien = 1900000m } }
                };
                db.HoaDons.Add(hd);
                await db.SaveChangesAsync();
                ids[i] = hd.HoaDonId;
            }
            var gia = new DichVuChiNhanh { ChiNhanhId = w.BranchA, GiaDichVu = 20000m, DichVu = new DichVu { TenDichVu = "Rác " + Guid.NewGuid().ToString("N")[..8], DonVi = "tháng" } };
            db.DichVuChiNhanhs.Add(gia);
            await db.SaveChangesAsync();
            return (w, ids[0], ids[1], gia.DichVuChiNhanhId, ky);
        }

        private async Task<HoaDon> DocAsync(int id)
        {
            using var scope = _factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().HoaDons.AsNoTracking().SingleAsync(h => h.HoaDonId == id);
        }

        private static async Task<JsonElement> JsonAsync(HttpResponseMessage res) =>
            JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement;

        [Fact]
        public async Task NhanVien_TinhLaiRoiXoa_BanNhapCuaChiNhanhMinh()
        {
            var (w, id, _, _, _) = await SeedAsync();
            var (client, token) = await BranchScopeKit.LoginAsync(_factory, w.Staff);

            var xem = await client.GetAsync($"/HoaDon/TinhLai/{id}");
            Assert.Equal(HttpStatusCode.OK, xem.StatusCode);
            var data = await JsonAsync(xem);
            var tong = data.GetProperty("tongMoi").GetDecimal();
            Assert.True(data.GetProperty("coThayDoi").GetBoolean());
            Assert.NotEqual(1900000m, tong);

            var luu = await BranchScopeKit.SendJsonAsync(client, token, HttpMethod.Post, $"/HoaDon/TinhLai/{id}", new { boDongIds = Array.Empty<int>(), tongTienDaXem = tong });
            Assert.Equal(HttpStatusCode.OK, luu.StatusCode);
            Assert.Equal(tong, (await DocAsync(id)).TongTien);

            var xoa = await BranchScopeKit.SendJsonAsync(client, token, HttpMethod.Post, $"/HoaDon/XoaNhap/{id}", null);
            Assert.Equal(HttpStatusCode.OK, xoa.StatusCode);
            Assert.True((await DocAsync(id)).IsDeleted);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/HoaDon/TinhLai/{id}")).StatusCode);
        }

        [Fact]
        public async Task NhanVien_KhongDongDuocBanNhapChiNhanhKhac()
        {
            var (w, _, idB, _, _) = await SeedAsync();
            var (client, token) = await BranchScopeKit.LoginAsync(_factory, w.Staff);

            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/HoaDon/TinhLai/{idB}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await BranchScopeKit.SendJsonAsync(client, token, HttpMethod.Post, $"/HoaDon/TinhLai/{idB}", new { tongTienDaXem = 1 })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await BranchScopeKit.SendJsonAsync(client, token, HttpMethod.Post, $"/HoaDon/XoaNhap/{idB}", null)).StatusCode);
            Assert.False((await DocAsync(idB)).IsDeleted);
        }

        [Fact]
        public async Task XoaNhap_ThieuTokenChongGiaMao_BiChan()
        {
            var (w, id, _, _, _) = await SeedAsync();
            var (client, _) = await BranchScopeKit.LoginAsync(_factory, w.Staff);

            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/HoaDon/XoaNhap/{id}", null)).StatusCode);
            Assert.False((await DocAsync(id)).IsDeleted);
        }

        [Fact]
        public async Task LuuDichVu_ConBanNhap_TraLoiNhac_VaGoiYNgayVaoO()
        {
            var (w, _, _, gia, ky) = await SeedAsync();
            var (client, token) = await BranchScopeKit.LoginAsync(_factory, w.Staff);

            var ds = await JsonAsync(await client.GetAsync($"/DangKyDichVu/GetByPhong?phongTroId={w.RoomA}"));
            var goiY = ds.EnumerateArray().Single().GetProperty("ngayBatDauGoiY").GetString()!.Split('T')[0];
            Assert.Equal(DateTime.UtcNow.AddMonths(-2).AddHours(7).ToString("yyyy-MM-dd"), goiY);

            var luu = await BranchScopeKit.SendJsonAsync(client, token, HttpMethod.Post, "/DangKyDichVu/Luu",
                new { phongTroId = w.RoomA, dichVus = new[] { new { dichVuChiNhanhId = gia, isSelected = true, soLuong = 1, ngayBatDau = goiY } } });
            Assert.Equal(HttpStatusCode.OK, luu.StatusCode);
            var kq = await JsonAsync(luu);
            Assert.True(kq.GetProperty("success").GetBoolean());
            Assert.Contains($"{ky.Month}/{ky.Year}", kq.GetProperty("nhacHoaDon").GetString());
        }
    }
}
