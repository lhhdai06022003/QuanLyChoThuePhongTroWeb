using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Features.DichVus.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.DichVus.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.NhanViens.Services;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Fixtures;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Features;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Persistence
{
    // Ngày bắt đầu dịch vụ điền sẵn và lời nhắc hóa đơn nháp chưa đổi (docs/features/tinh-lai-hoa-don-nhap).
    [Collection("PostgreSqlCollection")]
    public class DichVuNgayBatDauTests
    {
        private readonly PostgreSqlFixture _fx;
        public DichVuNgayBatDauTests(PostgreSqlFixture fx) { _fx = fx; }

        private static DateTime Vn(int y, int m, int d) => DateTime.SpecifyKind(new DateTime(y, m, d).AddHours(-7), DateTimeKind.Utc);
        private static DateTime NgayVn(DateTime utc) => utc.AddHours(7).Date;
        private static DateTime HomNayVn => NgayVn(DateTime.UtcNow);

        private sealed record BoiCanh(int AdminId, PhongTro Phong, HopDong HopDong, DichVuChiNhanh Gia, DichVuChiNhanh GiaKhac);

        private static DichVuService DichVus(ApplicationDbContext db) =>
            new(new DichVuStore(db), new EfUnitOfWork(db), new EmployeeAccessService(new EmployeeBranchStore(db)));

        private static async Task<BoiCanh> TaoAsync(ApplicationDbContext db, DateTime batDauHopDong)
        {
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("N");
            var admin = new NguoiDung { TenDangNhap = "nb" + Guid.NewGuid().ToString("N")[..10], MatKhauHash = "h", Role = Role.Admin, IsActive = true };
            db.NguoiDungs.Add(admin);
            var r = await s.RoomAsync(b, "N");
            var hd = await s.ContractAsync(r, await s.TenantAsync("N"), start: batDauHopDong);
            var gia = new List<DichVuChiNhanh>();
            foreach (var ten in new[] { "Rác ", "Giữ xe " })
            {
                var g = new DichVuChiNhanh { ChiNhanhId = b.ChiNhanhId, DichVu = new DichVu { TenDichVu = ten + s.Suffix, DonVi = "tháng" }, GiaDichVu = 20000m };
                db.DichVuChiNhanhs.Add(g);
                gia.Add(g);
            }
            await db.SaveChangesAsync();
            return new BoiCanh(admin.NguoiDungId, r, hd, gia[0], gia[1]);
        }

        private static async Task DangKyAsync(ApplicationDbContext db, BoiCanh c, DichVuChiNhanh g, DateTime batDau, DateTime? ketThuc = null)
        {
            db.DangKyDichVus.Add(new DangKyDichVu { PhongTroId = c.Phong.PhongTroId, DichVuChiNhanhId = g.DichVuChiNhanhId, SoLuong = 1, NgayBatDau = batDau, NgayKetThuc = ketThuc });
            await db.SaveChangesAsync();
        }

        private static async Task<DichVuChiNhanhWithDangKyRes> DongAsync(ApplicationDbContext db, BoiCanh c, DichVuChiNhanh g) =>
            (await DichVus(db).GetDichVuVaDangKyCuaPhongAsync(c.AdminId, c.Phong.PhongTroId))!.Single(x => x.DichVuChiNhanhId == g.DichVuChiNhanhId);

        private static Task<QuanLyChoThuePhongTroWeb.Application.Common.Models.ServiceResult> LuuAsync(ApplicationDbContext db, BoiCanh c, DateTime ngay) =>
            DichVus(db).LuuDangKyDichVuAsync(c.AdminId, new DangKyDichVuReq { PhongTroId = c.Phong.PhongTroId,
                DichVus = new List<DangKyDichVuItem> { new() { DichVuChiNhanhId = c.Gia.DichVuChiNhanhId, IsSelected = true, SoLuong = 1, NgayBatDau = ngay } } });

        private static async Task HoaDonAsync(ApplicationDbContext db, BoiCanh c, int thang, TrangThaiPhatHanhHoaDon trangThai, bool daXoa = false)
        {
            db.HoaDons.Add(new HoaDon { MaHoaDon = "HD-" + Guid.NewGuid().ToString("N")[..8], HopDongId = c.HopDong.HopDongId, Thang = thang, Nam = 2026, TongTien = 1000m, TrangThaiPhatHanh = trangThai, IsDeleted = daXoa });
            await db.SaveChangesAsync();
        }

        [Fact]
        public async Task PhongChuaDangKyDichVuNao_GoiYNgayBatDauHopDong()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, Vn(2026, 11, 1));

            var dong = await DongAsync(db, c, c.Gia);

            Assert.Equal(new DateTime(2026, 11, 1), NgayVn(dong.NgayBatDauGoiY));
            Assert.Equal(new DateTime(2026, 11, 1), NgayVn(dong.NgayVaoO!.Value));
        }

        [Fact]
        public async Task PhongDangCoDichVu_DangKyThem_GoiYHomNay()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, Vn(2026, 11, 1));
            await DangKyAsync(db, c, c.Gia, Vn(2026, 11, 1));

            Assert.Equal(HomNayVn, NgayVn((await DongAsync(db, c, c.GiaKhac)).NgayBatDauGoiY));
        }

        // Khách ngừng dịch vụ rồi đăng ký lại: gợi ý ngày vào ở sẽ tính trùng những ngày đã dùng.
        [Fact]
        public async Task KhachDaTungDangKy_RoiNgung_GoiYHomNay()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, Vn(2026, 11, 1));
            await DangKyAsync(db, c, c.Gia, Vn(2026, 11, 1), Vn(2026, 11, 20));

            Assert.Equal(HomNayVn, NgayVn((await DongAsync(db, c, c.Gia)).NgayBatDauGoiY));
        }

        [Fact]
        public async Task DangKyCuaKhachTruoc_KhongTinhLaDaDangKy()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, Vn(2026, 11, 1));
            await DangKyAsync(db, c, c.Gia, Vn(2026, 5, 1), Vn(2026, 10, 15));

            Assert.Equal(new DateTime(2026, 11, 1), NgayVn((await DongAsync(db, c, c.Gia)).NgayBatDauGoiY));
        }

        [Fact]
        public async Task DoiNgayDichVu_ConHoaDonNhap_NhacTinhLai()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, Vn(2026, 11, 1));
            await DangKyAsync(db, c, c.Gia, new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc));
            await HoaDonAsync(db, c, 12, TrangThaiPhatHanhHoaDon.Nhap);
            await HoaDonAsync(db, c, 11, TrangThaiPhatHanhHoaDon.DaGui);
            await HoaDonAsync(db, c, 10, TrangThaiPhatHanhHoaDon.Nhap, daXoa: true);

            var k = await LuuAsync(db, c, new DateTime(2026, 11, 1));

            Assert.True(k.Success, k.Message);
            var nhac = Assert.IsType<string>(k.Data);
            Assert.Contains("12/2026", nhac);
            Assert.DoesNotContain("11/2026", nhac);
            Assert.DoesNotContain("10/2026", nhac);
        }

        [Fact]
        public async Task LuuMaKhongDoiGi_KhongNhac()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, Vn(2026, 11, 1));
            await DangKyAsync(db, c, c.Gia, Vn(2026, 11, 1));
            await HoaDonAsync(db, c, 12, TrangThaiPhatHanhHoaDon.Nhap);

            var k = await LuuAsync(db, c, new DateTime(2026, 11, 1));

            Assert.True(k.Success, k.Message);
            Assert.Null(k.Data);
        }
    }
}
