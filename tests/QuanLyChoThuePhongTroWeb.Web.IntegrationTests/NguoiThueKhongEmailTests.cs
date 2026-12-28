using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.Services;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests
{
    // Người thuê không dùng email (công nhân...) vẫn thêm, sửa và ký hợp đồng được.
    [Collection(WebTestCollection.Name)]
    public class NguoiThueKhongEmailTests
    {
        private readonly CustomWebApplicationFactory _factory;

        public NguoiThueKhongEmailTests(CustomWebApplicationFactory factory) => _factory = factory;

        private static string So(int n) => string.Concat(Enumerable.Range(0, n).Select(_ => Random.Shared.Next(10)));

        private static Task<HttpResponseMessage> Gui(HttpClient client, string token, HttpMethod method, string url, object body)
        {
            var req = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
            req.Headers.Add("RequestVerificationToken", token);
            return client.SendAsync(req);
        }

        private async Task<NguoiThue> Doc(string cccd)
        {
            using var scope = _factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().NguoiThues.AsNoTracking().SingleAsync(x => x.CCCD == cccd);
        }

        [Fact]
        public async Task KhongEmail_ThemNhieuNguoi_SuaVaKyHopDongDuoc()
        {
            var world = await BranchScopeKit.SeedAsync(_factory);
            var (client, token) = await BranchScopeKit.LoginAsync(_factory, world.Admin);

            var cccds = new[] { So(12), So(12), So(12) };
            // Form gửi chuỗi rỗng; bỏ hẳn trường hoặc gửi null cũng phải được.
            object[] emails = { "", "   ", null! };
            for (var i = 0; i < cccds.Length; i++)
            {
                var them = await Gui(client, token, HttpMethod.Post, "/NguoiThue/Create",
                    new { hoVaTen = "Công nhân " + i, email = emails[i], soDienThoai = "09" + So(8), cccd = cccds[i], queQuan = "Bến Tre" });
                Assert.True(them.StatusCode == HttpStatusCode.OK, $"Người {i}: {await them.Content.ReadAsStringAsync()}");
            }

            var nguoi = await Doc(cccds[0]);
            Assert.Equal(("", "Bến Tre"), (nguoi.Email, nguoi.QueQuan));

            // Màn sửa đọc quê quán từ đúng trường này.
            var json = await client.GetFromJsonAsync<JsonElement>("/NguoiThue/GetById/" + nguoi.NguoiThueId);
            Assert.Equal("Bến Tre", json.GetProperty("queQuan").GetString());

            var sua = await Gui(client, token, HttpMethod.Put, "/NguoiThue/Update/" + nguoi.NguoiThueId,
                new { nguoiThueId = nguoi.NguoiThueId, hoVaTen = "Đã sửa", email = "", soDienThoai = nguoi.SoDienThoai, cccd = nguoi.CCCD, queQuan = json.GetProperty("queQuan").GetString() });
            Assert.True(sua.StatusCode == HttpStatusCode.OK, await sua.Content.ReadAsStringAsync());
            nguoi = await Doc(cccds[0]);
            Assert.Equal(("Đã sửa", "", "Bến Tre"), (nguoi.HoVaTen, nguoi.Email, nguoi.QueQuan));

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var adminId = await db.NguoiDungs.Where(u => u.TenDangNhap == world.Admin).Select(u => u.NguoiDungId).SingleAsync();
            var phong = new PhongTro { ChiNhanhId = world.BranchA, SoPhong = "K" + So(6), GiaThue = 1m, DienTich = 10, SoNguoiToiDa = 2, MoTa = "x", TrangThai = TrangThaiPhong.Trong };
            db.PhongTros.Add(phong);
            await db.SaveChangesAsync();
            var ky = await scope.ServiceProvider.GetRequiredService<IHopDongService>().CreateAsync(adminId,
                new HopDongReq { PhongTroId = phong.PhongTroId, NguoiThueId = nguoi.NguoiThueId, ThoiDiemBatDau = DateTime.UtcNow, TienThuePhong = 1m, TienCocPhong = 1m });
            Assert.True(ky.Success, ky.Message);

            // Khách đăng nhập bằng số điện thoại và 6 số cuối CCCD, bị đưa tới màn đổi mật khẩu.
            var khach = BranchScopeKit.NewClient(_factory);
            var trang = await khach.GetAsync("/QuanLyNhaTro/DangNhap");
            var dangNhap = await khach.PostAsync("/QuanLyNhaTro/DangNhap", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = BranchScopeKit.Token(await trang.Content.ReadAsStringAsync()),
                ["TenDangNhap"] = nguoi.SoDienThoai,
                ["MatKhau"] = nguoi.CCCD[^6..]
            }));
            Assert.Equal(HttpStatusCode.Redirect, dangNhap.StatusCode);
            Assert.StartsWith("/KhachThue/HoSo", dangNhap.Headers.Location?.ToString());
            var hoaDon = await khach.GetAsync("/KhachThue/HoaDon");
            Assert.Equal(dangNhap.Headers.Location, hoaDon.Headers.Location);
        }

        [Fact]
        public async Task CoEmail_VanKiemDinhDangVaTrung()
        {
            var world = await BranchScopeKit.SeedAsync(_factory);
            var (client, token) = await BranchScopeKit.LoginAsync(_factory, world.Admin);
            var email = "t" + So(10) + "@test.com";

            Task<HttpResponseMessage> Them(string e) => Gui(client, token, HttpMethod.Post, "/NguoiThue/Create",
                new { hoVaTen = "A", email = e, soDienThoai = "09" + So(8), cccd = So(12) });

            Assert.Equal(HttpStatusCode.BadRequest, (await Them("khong-phai-email")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Them(email)).StatusCode);
            var trung = await Them(email);
            Assert.Equal(HttpStatusCode.BadRequest, trung.StatusCode);
            Assert.Contains("đã tồn tại", (await trung.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString());
        }
    }
}
