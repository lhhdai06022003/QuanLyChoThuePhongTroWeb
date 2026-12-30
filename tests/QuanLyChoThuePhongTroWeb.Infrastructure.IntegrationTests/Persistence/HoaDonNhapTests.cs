using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Features.DienNuocs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.NhanViens.Services;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Fixtures;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Features;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Persistence
{
    // Xóa và tính lại hóa đơn nháp (docs/features/tinh-lai-hoa-don-nhap). Kỳ dùng chung: tháng 12/2026, điện 100→138 x 3.000, nước 10→19 x 4.000.
    [Collection("PostgreSqlCollection")]
    public class HoaDonNhapTests
    {
        private readonly PostgreSqlFixture _fx;
        public HoaDonNhapTests(PostgreSqlFixture fx) { _fx = fx; }

        private static DateTime Vn(int y, int m, int d) => DateTime.SpecifyKind(new DateTime(y, m, d).AddHours(-7), DateTimeKind.Utc);

        private static InvoiceIssuanceService Issuance(ApplicationDbContext db) => new(
            new InvoiceIssuanceStore(db), new HoaDonStore(db), new EfUnitOfWork(db),
            new EmployeeAccessService(new EmployeeBranchStore(db)), new HoaDonCalculatorService(), NullLogger<InvoiceIssuanceService>.Instance);

        private static InvoiceDraftService Nhap(ApplicationDbContext db) => new(
            new InvoiceIssuanceStore(db), new HoaDonStore(db), new EfUnitOfWork(db),
            new EmployeeAccessService(new EmployeeBranchStore(db)), new HoaDonCalculatorService(), NullLogger<InvoiceDraftService>.Instance);

        private sealed record BoiCanh(DebtTestSeeder Seeder, int AdminId, ChiNhanh ChiNhanh, PhongTro Phong, HopDong HopDong, DichVuDienNuocCuaPhong Ky);

        private static async Task<BoiCanh> TaoAsync(ApplicationDbContext db, DateTime? ketThuc = null)
        {
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("NH");
            var admin = new NguoiDung { TenDangNhap = "nh" + Guid.NewGuid().ToString("N")[..10], MatKhauHash = "h", Role = Role.Admin, IsActive = true };
            db.NguoiDungs.Add(admin);
            var r = await s.RoomAsync(b, "NH");
            var hd = await s.ContractAsync(r, await s.TenantAsync("NH"), start: Vn(2026, 11, 1), end: ketThuc);
            hd.TienThuePhong = 1000000m;
            var ky = new DichVuDienNuocCuaPhong { PhongTroId = r.PhongTroId, Thang = 12, Nam = 2026, TrangThaiGhiNhan = TrangThaiGhiNhan.DaDuyet,
                ChiSoDienCu = 100, ChiSoDienMoi = 138, DonGiaDien = 3000m, ChiSoNuocCu = 10, ChiSoNuocMoi = 19, DonGiaNuoc = 4000m };
            db.DichVuDienNuocCuaPhongs.Add(ky);
            await db.SaveChangesAsync();
            return new BoiCanh(s, admin.NguoiDungId, b, r, hd, ky);
        }

        private static async Task<DangKyDichVu> DichVuAsync(ApplicationDbContext db, BoiCanh c, string ten, decimal gia, DateTime batDau)
        {
            var dk = new DangKyDichVu { PhongTroId = c.Phong.PhongTroId, SoLuong = 1, NgayBatDau = batDau,
                DichVuChiNhanh = new DichVuChiNhanh { ChiNhanhId = c.ChiNhanh.ChiNhanhId, GiaDichVu = gia, DichVu = new DichVu { TenDichVu = ten + " " + c.Seeder.Suffix, DonVi = "tháng" } } };
            db.DangKyDichVus.Add(dk);
            await db.SaveChangesAsync();
            return dk;
        }

        private static async Task<int> PhatSinhAsync(ApplicationDbContext db, BoiCanh c, int thang = 12)
        {
            var k = await Issuance(db).CreateDraftsAsync(new CreateInvoiceDraftsRequest { ChiNhanhId = c.ChiNhanh.ChiNhanhId, Thang = thang, Nam = 2026, PhongTroIds = new[] { c.Phong.PhongTroId } }, c.AdminId);
            Assert.True(k.Success, k.Message);
            return k.Data!.Items.Single(i => i.HopDongId == c.HopDong.HopDongId).HoaDonId!.Value;
        }

        private async Task<HoaDon> DocAsync(int id)
        {
            await using var db = _fx.CreateDbContext();
            return await db.HoaDons.AsNoTracking().Include(h => h.ChiTietHoaDonDichVus.Where(x => !x.IsDeleted)).Include(h => h.LichSuTrangThaiHoaDons).SingleAsync(h => h.HoaDonId == id);
        }

        private async Task<InvoiceRecalcPreview> XemAsync(BoiCanh c, int id)
        {
            await using var db = _fx.CreateDbContext();
            var k = await Nhap(db).XemTruocTinhLaiAsync(c.AdminId, id);
            Assert.True(k.Success, k.Message);
            return k.Data!;
        }

        private async Task<ServiceResult> TinhLaiAsync(BoiCanh c, int id, decimal tong, params int[] bo)
        {
            await using var db = _fx.CreateDbContext();
            return await Nhap(db).TinhLaiAsync(c.AdminId, id, new InvoiceRecalcReq { TongTienDaXem = tong, BoDongIds = bo.ToList() });
        }

        [Fact]
        public async Task VuaPhatSinh_TinhLaiKhongDoiGi()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            await DichVuAsync(db, c, "Nước bình", 60000m, Vn(2026, 11, 1));
            var id = await PhatSinhAsync(db, c);

            var xem = await XemAsync(c, id);

            Assert.False(xem.CoThayDoi);
            Assert.Empty(xem.DongTuThem);
            Assert.Equal((1210000m, 1210000m), (xem.TongCu, xem.TongMoi));
        }

        [Fact]
        public async Task SuaNgayDichVu_TinhLai_RaDuThang()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            var dk = await DichVuAsync(db, c, "Rác", 20000m, Vn(2026, 12, 29));
            var id = await PhatSinhAsync(db, c);
            Assert.Equal(1151935m, (await DocAsync(id)).TongTien);
            dk.NgayBatDau = Vn(2026, 11, 1);
            await db.SaveChangesAsync();

            var xem = await XemAsync(c, id);
            Assert.True(xem.CoThayDoi);
            Assert.Equal((1151935m, 1170000m), (xem.TongCu, xem.TongMoi));
            Assert.Equal((1935m, 20000m), xem.DongHeThong.Where(d => d.TenMoi!.StartsWith("Rác")).Select(d => (d.TienCu!.Value, d.TienMoi!.Value)).Single());
            Assert.Equal(1151935m, (await DocAsync(id)).TongTien);

            var k = await TinhLaiAsync(c, id, 1170000m);

            Assert.True(k.Success, k.Message);
            var sau = await DocAsync(id);
            Assert.Equal((1170000m, 1170000m), (sau.TongTien, sau.ChiTietHoaDonDichVus.Sum(x => x.TongTien)));
            Assert.Equal(4, sau.ChiTietHoaDonDichVus.Count);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, sau.TrangThaiPhatHanh);
            Assert.Contains(sau.LichSuTrangThaiHoaDons, l => l.LyDo!.StartsWith("Tính lại bản nháp") && l.NguoiThucHienId == c.AdminId);
        }

        [Fact]
        public async Task ThemDichVuMoi_VaNgungDichVuCu_CapNhatDung()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            var cu = await DichVuAsync(db, c, "Giữ xe", 100000m, Vn(2026, 11, 1));
            var id = await PhatSinhAsync(db, c);
            cu.NgayKetThuc = Vn(2026, 11, 20);
            await DichVuAsync(db, c, "Rác", 20000m, Vn(2026, 11, 1));

            var xem = await XemAsync(c, id);
            Assert.Single(xem.DongHeThong, d => d.TenMoi == null && d.TenCu!.StartsWith("Giữ xe"));
            Assert.Single(xem.DongHeThong, d => d.TenCu == null && d.TenMoi!.StartsWith("Rác"));

            Assert.True((await TinhLaiAsync(c, id, xem.TongMoi)).Success);
            var sau = await DocAsync(id);
            Assert.Equal(1170000m, sau.TongTien);
            Assert.DoesNotContain(sau.ChiTietHoaDonDichVus, x => x.TenDichVu.StartsWith("Giữ xe"));
        }

        [Fact]
        public async Task DongTuThem_GiuHoacBo_VaCanhBaoTrungTen()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            await DichVuAsync(db, c, "Rác", 20000m, Vn(2026, 11, 1));
            var id = await PhatSinhAsync(db, c);
            var rac = new ChiTietHoaDon { HoaDonId = id, TenDichVu = "Rác", DonGia = 20000m, SoLuong = 1, TongTien = 20000m };
            var truyThu = new ChiTietHoaDon { HoaDonId = id, TenDichVu = "Truy thu điện đồng hồ cũ", DonGia = 3000m, SoLuong = 10, TongTien = 30000m };
            var dienHanhLang = new ChiTietHoaDon { HoaDonId = id, TenDichVu = "Điện hành lang", DonGia = 5000m, SoLuong = 1, TongTien = 5000m };
            db.ChiTietHoaDons.AddRange(rac, truyThu, dienHanhLang);
            (await db.HoaDons.SingleAsync(h => h.HoaDonId == id)).TongTien += 55000m;
            await db.SaveChangesAsync();

            var xem = await XemAsync(c, id);
            Assert.Equal(1225000m, xem.TongMoi);
            Assert.Equal(new[] { ("Rác", true), ("Truy thu điện đồng hồ cũ", false), ("Điện hành lang", false) },
                xem.DongTuThem.OrderBy(d => d.ChiTietHoaDonId).Select(d => (d.Ten, d.CoTheTrung)));

            Assert.True((await TinhLaiAsync(c, id, 1205000m, rac.ChiTietHoaDonId)).Success);
            var sau = await DocAsync(id);
            Assert.Equal((1205000m, 1205000m), (sau.TongTien, sau.ChiTietHoaDonDichVus.Sum(x => x.TongTien)));
            Assert.Equal(2, sau.ChiTietHoaDonDichVus.Count(x => x.ChiTietHoaDonId == truyThu.ChiTietHoaDonId || x.ChiTietHoaDonId == dienHanhLang.ChiTietHoaDonId));
            Assert.Single(sau.ChiTietHoaDonDichVus, x => x.TenDichVu.StartsWith("Rác"));
        }

        [Fact]
        public async Task TongDaXemKhongConDung_KhongLuu()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            var id = await PhatSinhAsync(db, c);
            c.HopDong.TienThuePhong = 1500000m;
            await db.SaveChangesAsync();

            var k = await TinhLaiAsync(c, id, 1150000m);

            Assert.False(k.Success);
            Assert.Contains("vừa thay đổi", k.Message);
            Assert.Equal(1150000m, (await DocAsync(id)).TongTien);
        }

        // Khách cũ ra, khách mới vào cùng tháng: tính lại bản của một người không coi số của chính bản đó là "hợp đồng khác đã tính".
        [Fact]
        public async Task HaiHopDongTrongThang_TinhLaiKhongDoiSo()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, ketThuc: Vn(2026, 12, 10));
            c.HopDong.TrangThaiHopDong = TrangThaiHopDong.DaKetThuc;
            var sau = await c.Seeder.ContractAsync(c.Phong, await c.Seeder.TenantAsync("NH2"), start: Vn(2026, 12, 11));
            var id = await PhatSinhAsync(db, c);
            var idSau = await db.HoaDons.Where(h => h.HopDongId == sau.HopDongId && !h.IsDeleted).Select(h => h.HoaDonId).SingleAsync();

            Assert.False((await XemAsync(c, id)).CoThayDoi);
            Assert.False((await XemAsync(c, idSau)).CoThayDoi);
        }

        [Fact]
        public async Task XoaNhap_MatKhoiWeb_PhatSinhLaiGiuNguyenMa()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            var id = await PhatSinhAsync(db, c);
            var ma = (await DocAsync(id)).MaHoaDon;

            await using (var db2 = _fx.CreateDbContext())
            {
                var k = await Nhap(db2).XoaAsync(c.AdminId, id);
                Assert.True(k.Success, k.Message);
            }

            var xoa = await DocAsync(id);
            Assert.True(xoa.IsDeleted);
            Assert.Equal(TrangThaiPhatHanhHoaDon.Nhap, xoa.TrangThaiPhatHanh);
            Assert.Contains(xoa.LichSuTrangThaiHoaDons, l => l.LyDo == "Xóa bản nháp" && l.NguoiThucHienId == c.AdminId);
            foreach (var trangThai in new[] { -1, 0, 4 })
            {
                await using var db3 = _fx.CreateDbContext();
                var ds = await new InvoiceViewStore(db3).GetEmployeeListAsync(new DataTableRequest { Start = 0, Length = 10 }, new InvoiceListFilter { ChiNhanhId = c.ChiNhanh.ChiNhanhId, Thang = 12, Nam = 2026, TrangThaiPhatHanh = trangThai }, null);
                Assert.Empty(ds.data);
            }

            await using var db4 = _fx.CreateDbContext();
            var idMoi = await PhatSinhAsync(db4, c);
            Assert.NotEqual(id, idMoi);
            Assert.Equal(ma, (await DocAsync(idMoi)).MaHoaDon);
        }

        // Hai khách trong tháng: bản đã xóa mà vẫn bị coi là phần đã tính thì bản phát sinh lại mất tiền điện nước.
        [Fact]
        public async Task HaiHopDong_XoaRoiPhatSinhLai_RaDungSoCu()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db, ketThuc: Vn(2026, 12, 20));
            c.HopDong.TrangThaiHopDong = TrangThaiHopDong.DaKetThuc;
            var sau = await c.Seeder.ContractAsync(c.Phong, await c.Seeder.TenantAsync("NH3"), start: Vn(2026, 12, 21));
            var id = await PhatSinhAsync(db, c);
            var idSau = await db.HoaDons.Where(h => h.HopDongId == sau.HopDongId && !h.IsDeleted).Select(h => h.HoaDonId).SingleAsync();
            await using (var db2 = _fx.CreateDbContext()) Assert.True((await Nhap(db2).XoaAsync(c.AdminId, id)).Success);
            int idMoi;
            await using (var db3 = _fx.CreateDbContext()) idMoi = await PhatSinhAsync(db3, c);

            Assert.Equal((await DocAsync(id)).TongTien, (await DocAsync(idMoi)).TongTien);
            Assert.False((await XemAsync(c, idSau)).CoThayDoi);
        }

        [Fact]
        public async Task ChotLaiSoSauKhiXoaNhap_KhongDungToiBanDaXoa()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            c.HopDong.ThoiDiemBatDau = Vn(2026, 1, 1);
            c.Ky.Thang = 9; // đồng hồ của CreateWorkflowService chưa tới tháng 12
            await db.SaveChangesAsync();
            var id = await PhatSinhAsync(db, c, 9);
            await using (var db2 = _fx.CreateDbContext()) Assert.True((await Nhap(db2).XoaAsync(c.AdminId, id)).Success);

            await using (var db3 = _fx.CreateDbContext())
            {
                var k = await MeterImageStoreTests.CreateWorkflowService(db3).ApprovePeriodsAsync(new ApproveMeterPeriodsRequest { Thang = 9, Nam = 2026, DanhSachPhong = new List<ApproveMeterPeriodItem>
                {
                    new() { PhongTroId = c.Phong.PhongTroId, DienMode = MeterReadingSubmissionMode.Manual, NuocMode = MeterReadingSubmissionMode.Manual,
                        ChiSoDienMoiThuCong = 150, ChiSoNuocMoiThuCong = 20, LyDoDienThuCong = "x", LyDoNuocThuCong = "x" }
                } }, c.AdminId);
                Assert.True(k.Success, k.Message);
            }

            Assert.Equal(1150000m, (await DocAsync(id)).TongTien);
        }

        [Theory]
        [InlineData(TrangThaiPhatHanhHoaDon.ChoDuyet)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaChot)]
        [InlineData(TrangThaiPhatHanhHoaDon.DaGui)]
        public async Task KhongConNhap_KhongXoaKhongTinhLai(TrangThaiPhatHanhHoaDon trangThai)
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            var id = await PhatSinhAsync(db, c);
            (await db.HoaDons.SingleAsync(h => h.HoaDonId == id)).TrangThaiPhatHanh = trangThai;
            await db.SaveChangesAsync();

            Assert.False((await TinhLaiAsync(c, id, 1150000m)).Success);
            await using var db2 = _fx.CreateDbContext();
            Assert.False((await Nhap(db2).XoaAsync(c.AdminId, id)).Success);
            Assert.False((await DocAsync(id)).IsDeleted);
        }

        [Fact]
        public async Task NhanVienChiNhanhKhac_BiChan()
        {
            await using var db = _fx.CreateDbContext();
            var c = await TaoAsync(db);
            var id = await PhatSinhAsync(db, c);
            var khac = await c.Seeder.BranchAsync("KH");
            var nv = new NguoiDung { TenDangNhap = "nv" + Guid.NewGuid().ToString("N")[..10], MatKhauHash = "h", Role = Role.NhanVien, IsActive = true };
            db.NguoiDungs.Add(nv);
            await db.SaveChangesAsync();
            db.NhanVienChiNhanhs.Add(new NhanVienChiNhanh { NguoiDungId = nv.NguoiDungId, ChiNhanhId = khac.ChiNhanhId, NguoiPhanCongId = c.AdminId });
            await db.SaveChangesAsync();

            Assert.Equal(ServiceErrorKind.Forbidden, (await Nhap(db).XoaAsync(nv.NguoiDungId, id)).ErrorKind);
            Assert.Equal(ServiceErrorKind.Forbidden, (await Nhap(db).XemTruocTinhLaiAsync(nv.NguoiDungId, id)).ErrorKind);
            Assert.Equal(ServiceErrorKind.Forbidden, (await Nhap(db).TinhLaiAsync(nv.NguoiDungId, id, new InvoiceRecalcReq())).ErrorKind);
        }
    }
}
