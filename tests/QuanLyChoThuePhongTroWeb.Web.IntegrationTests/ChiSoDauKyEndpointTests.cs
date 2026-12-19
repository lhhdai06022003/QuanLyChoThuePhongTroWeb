using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyChoThuePhongTroWeb.Application.Common.Enums;
using QuanLyChoThuePhongTroWeb.Application.Features.DienNuocs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.Services;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests
{
    // HTTP của "Bắt đầu theo dõi từ kỳ này" (docs/features/chi-so-dau-ky): phòng có hợp đồng từ trước nhưng chưa có kỳ điện nước nào.
    [Collection(WebTestCollection.Name)]
    public class ChiSoDauKyEndpointTests
    {
        private const string Password = "Password123!";

        private readonly CustomWebApplicationFactory _factory;

        public ChiSoDauKyEndpointTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private sealed record Seed(ChiNhanh Branch, PhongTro Room, HopDong Contract, string StaffUsername, string OtherStaffUsername);

        // Hợp đồng bắt đầu từ tháng 01/2026, chưa có kỳ điện nước nào: kỳ 10/2026 bị khóa vì kỳ 09 chưa chốt.
        private async Task<Seed> SeedAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var users = scope.ServiceProvider.GetRequiredService<INguoiDungService>();
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var branch = new ChiNhanh { TenChiNhanh = $"CN_DK_{suffix}", MaChiNhanh = TestCodes.MaChiNhanh("K"), DiaChi = "A", SoDienThoai = "0900000077", MoTa = "M" };
            var other = new ChiNhanh { TenChiNhanh = $"CN_DKO_{suffix}", MaChiNhanh = TestCodes.MaChiNhanh("L"), DiaChi = "B", SoDienThoai = "0900000078", MoTa = "M" };
            db.ChiNhanhs.AddRange(branch, other);
            await db.SaveChangesAsync();

            var dien = new DichVu { TenDichVu = $"Dien {suffix}", DonVi = "kWh", LoaiDichVu = LoaiDichVu.Dien };
            var nuoc = new DichVu { TenDichVu = $"Nuoc {suffix}", DonVi = "m3", LoaiDichVu = LoaiDichVu.Nuoc };
            db.DichVus.AddRange(dien, nuoc);
            await db.SaveChangesAsync();
            db.DichVuChiNhanhs.AddRange(
                new DichVuChiNhanh { ChiNhanhId = branch.ChiNhanhId, DichVuId = dien.DichVuId, GiaDichVu = 3800m },
                new DichVuChiNhanh { ChiNhanhId = branch.ChiNhanhId, DichVuId = nuoc.DichVuId, GiaDichVu = 18000m });
            await db.SaveChangesAsync();

            var room = new PhongTro { ChiNhanhId = branch.ChiNhanhId, SoPhong = $"K101_{suffix}", GiaThue = 3_000_000m, DienTich = 20, MoTa = "M" };
            var tenant = new NguoiThue { HoVaTen = $"Khach DK {suffix}", SoDienThoai = $"08{suffix[..8]}", CCCD = $"K{suffix}", Email = $"dk_{suffix}@test.com" };
            db.AddRange(room, tenant);
            await db.SaveChangesAsync();
            var contract = new HopDong
            {
                MaHopDong = $"HDK_{suffix}", PhongTroId = room.PhongTroId, NguoiThueId = tenant.NguoiThueId,
                ThoiDiemBatDau = new DateTime(2025, 12, 31, 17, 0, 0, DateTimeKind.Utc),
                TrangThaiHopDong = TrangThaiHopDong.DangHoatDong, TienThuePhong = 3_000_000m, TienCocPhong = 3_000_000m
            };
            db.HopDongs.Add(contract);
            await db.SaveChangesAsync();

            var staff = $"dk_staff_{suffix}";
            var otherStaff = $"dk_other_{suffix}";
            await users.AddAsync(new CreateNguoiDungReq { TenDangNhap = staff, MatKhau = Password, Role = AppRole.NhanVien });
            await users.AddAsync(new CreateNguoiDungReq { TenDangNhap = otherStaff, MatKhau = Password, Role = AppRole.NhanVien });
            foreach (var (username, branchId) in new[] { (staff, branch.ChiNhanhId), (otherStaff, other.ChiNhanhId) })
            {
                var user = await db.NguoiDungs.FirstAsync(u => u.TenDangNhap == username);
                db.NhanVienChiNhanhs.Add(new NhanVienChiNhanh
                {
                    NguoiDungId = user.NguoiDungId, ChiNhanhId = branchId, NguoiPhanCongId = user.NguoiDungId,
                    NgayPhanCong = DateTime.UtcNow.AddDays(-1), IsActive = true
                });
            }
            await db.SaveChangesAsync();

            return new Seed(branch, room, contract, staff, otherStaff);
        }

        private static string ExtractAntiForgeryToken(string html)
        {
            var match = Regex.Match(html, @"name=""__RequestVerificationToken""\s+type=""hidden""\s+value=""([^""]+)""");
            if (!match.Success)
            {
                match = Regex.Match(html, @"value=""([^""]+)""\s+name=""__RequestVerificationToken""");
            }

            return match.Success ? match.Groups[1].Value : string.Empty;
        }

        private async Task<(HttpClient Client, string Csrf)> LoginAsync(string username)
        {
            var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
            var loginPage = await client.GetAsync("/QuanLyNhaTro/DangNhap");
            var csrf = ExtractAntiForgeryToken(await loginPage.Content.ReadAsStringAsync());
            var response = await client.PostAsync("/QuanLyNhaTro/DangNhap", new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("__RequestVerificationToken", csrf),
                new KeyValuePair<string, string>("TenDangNhap", username),
                new KeyValuePair<string, string>("MatKhau", Password)
            }));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            var page = await client.GetAsync("/QuanLyNhaTro/YeuCauSuCo");
            var authCsrf = ExtractAntiForgeryToken(await page.Content.ReadAsStringAsync());
            return (client, string.IsNullOrWhiteSpace(authCsrf) ? csrf : authCsrf);
        }

        private static HttpRequestMessage Post(string url, string csrf, object body)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
            request.Headers.Add("RequestVerificationToken", csrf);
            return request;
        }

        private static ChotDienNuocReq Request(Seed seed, bool batDau) => new()
        {
            ChiNhanhId = seed.Branch.ChiNhanhId,
            Thang = 10,
            Nam = 2026,
            DanhSachPhong = new List<DienNuocPhongReq>
            {
                new()
                {
                    PhongTroId = seed.Room.PhongTroId,
                    DienMode = MeterReadingSubmissionMode.Manual,
                    NuocMode = MeterReadingSubmissionMode.Manual,
                    ChiSoDienMoi = 2401m,
                    ChiSoNuocMoi = 418m,
                    LyDoNhapThuCongDien = "Ghi trực tiếp",
                    LyDoNhapThuCongNuoc = "Ghi trực tiếp",
                    BatDauTheoDoi = batDau,
                    ChiSoDienDauKy = 2316m,
                    ChiSoNuocDauKy = 412m
                }
            }
        };

        private async Task<DichVuDienNuocCuaPhong?> PeriodAsync(int phongTroId)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            return await db.DichVuDienNuocCuaPhongs.AsNoTracking()
                .SingleOrDefaultAsync(p => p.PhongTroId == phongTroId && p.Thang == 10 && p.Nam == 2026 && !p.IsDeleted);
        }

        private static async Task<JsonElement> RowAsync(HttpClient client, Seed seed)
        {
            var response = await client.GetAsync($"/DienNuoc/GetDanhSachPhongs?chiNhanhId={seed.Branch.ChiNhanhId}&thang=10&nam=2026");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var rows = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
            return rows.EnumerateArray().Single(r => r.GetProperty("phongTroId").GetInt32() == seed.Room.PhongTroId);
        }

        [Fact]
        public async Task Staff_StartTracking_ApprovesWithStartReadings_AndDraftInvoiceUsesRealConsumption()
        {
            var seed = await SeedAsync();
            var (client, csrf) = await LoginAsync(seed.StaffUsername);

            var before = await RowAsync(client, seed);
            Assert.True(before.GetProperty("isLocked").GetBoolean());
            Assert.True(before.GetProperty("khoaViKyTruoc").GetBoolean());
            Assert.True(before.GetProperty("coTheBatDauTheoDoi").GetBoolean());

            var response = await client.SendAsync(Post("/DienNuoc/SaveChotDienNuoc", csrf, Request(seed, batDau: true)));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var period = await PeriodAsync(seed.Room.PhongTroId);
            Assert.NotNull(period);
            Assert.Equal(TrangThaiGhiNhan.DaDuyet, period!.TrangThaiGhiNhan);
            Assert.Equal((2316m, 2401m), (period.ChiSoDienCu, period.ChiSoDienMoi));
            Assert.Equal((412m, 418m), (period.ChiSoNuocCu, period.ChiSoNuocMoi));
            Assert.Contains("[Bắt đầu theo dõi: điện 2.316, nước 412]", period.GhiChuDuyet);

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var invoice = await db.HoaDons.AsNoTracking().Include(h => h.ChiTietHoaDonDichVus)
                    .SingleAsync(h => h.HopDongId == seed.Contract.HopDongId && h.Thang == 10 && h.Nam == 2026 && !h.IsDeleted);
                Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, invoice.TrangThaiPhatHanh);
                var dien = invoice.ChiTietHoaDonDichVus.Single(c => c.TenDichVu.Contains("điện", StringComparison.OrdinalIgnoreCase));
                var nuoc = invoice.ChiTietHoaDonDichVus.Single(c => c.TenDichVu.Contains("nước", StringComparison.OrdinalIgnoreCase));
                Assert.Equal((85m, 85m * 3800m), (dien.SoLuong, dien.TongTien));
                Assert.Equal((6m, 6m * 18000m), (nuoc.SoLuong, nuoc.TongTien));
            }

            var after = await RowAsync(client, seed);
            Assert.False(after.GetProperty("isLocked").GetBoolean());
            Assert.True(after.GetProperty("laKyBatDau").GetBoolean());
            Assert.Equal(2316m, after.GetProperty("chiSoDienCu").GetDecimal());
        }

        [Fact]
        public async Task Staff_WithoutTick_IsStillBlockedByPreviousPeriod_AndNothingIsApproved()
        {
            var seed = await SeedAsync();
            var (client, csrf) = await LoginAsync(seed.StaffUsername);

            var response = await client.SendAsync(Post("/DienNuoc/SaveChotDienNuoc", csrf, Request(seed, batDau: false)));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("09/2026", await response.Content.ReadAsStringAsync());
            var period = await PeriodAsync(seed.Room.PhongTroId);
            Assert.True(period == null || period.TrangThaiGhiNhan != TrangThaiGhiNhan.DaDuyet);
        }

        [Fact]
        public async Task StaffOfAnotherBranch_CannotStartTracking_AndNothingIsWritten()
        {
            var seed = await SeedAsync();
            var (client, csrf) = await LoginAsync(seed.OtherStaffUsername);

            var response = await client.SendAsync(Post("/DienNuoc/SaveChotDienNuoc", csrf, Request(seed, batDau: true)));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("không có quyền", await response.Content.ReadAsStringAsync());
            Assert.Null(await PeriodAsync(seed.Room.PhongTroId));
        }
    }
}
