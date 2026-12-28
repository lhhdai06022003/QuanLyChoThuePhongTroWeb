using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QuanLyChoThuePhongTroWeb.Application.Common.Enums;
using QuanLyChoThuePhongTroWeb.Application.Features.ChiNhanhs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.ChiNhanhs.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.DichVus.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.DichVus.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.DienNuocs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.NhanViens.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.PhongTros.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.PhongTros.Services;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.Security;
using QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Fixtures;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Features;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Persistence
{
    // Hồi quy cho đợt rà soát logic 28/12/2026 (nhánh feature/sua-loi-logic): hóa đơn, điện nước, hợp đồng, dịch vụ, chi nhánh.
    [Collection("PostgreSqlCollection")]
    public class SuaLoiLogicTests
    {
        private readonly PostgreSqlFixture _fx;
        public SuaLoiLogicTests(PostgreSqlFixture fx) { _fx = fx; }

        private static DateTime Vn(int y, int m, int d, int h = 0, int mi = 0, int s = 0) =>
            DateTime.SpecifyKind(new DateTime(y, m, d, h, mi, s).AddHours(-7), DateTimeKind.Utc);

        private static async Task<NguoiDung> Admin(ApplicationDbContext db)
        {
            var a = new NguoiDung { TenDangNhap = "zz" + Guid.NewGuid().ToString("N")[..10], MatKhauHash = "h", Role = Role.Admin, IsActive = true };
            db.NguoiDungs.Add(a);
            await db.SaveChangesAsync();
            return a;
        }

        private static InvoiceIssuanceService Issuance(ApplicationDbContext db) => new(
            new InvoiceIssuanceStore(db), new HoaDonStore(db), new EfUnitOfWork(db),
            new EmployeeAccessService(new EmployeeBranchStore(db)), new HoaDonCalculatorService(), NullLogger<InvoiceIssuanceService>.Instance);

        private static HopDongService HopDongs(ApplicationDbContext db) => new(new HopDongStore(db), new EfUnitOfWork(db),
            new AspNetPasswordService(new PasswordHasher<NguoiDung>()), new EmployeeAccessService(new EmployeeBranchStore(db)), new NguoiThueStore(db));

        private static async Task<DichVuDienNuocCuaPhong> Ky(ApplicationDbContext db, PhongTro r, int thang, int nam)
        {
            var p = new DichVuDienNuocCuaPhong { PhongTroId = r.PhongTroId, Thang = thang, Nam = nam, TrangThaiGhiNhan = TrangThaiGhiNhan.DaDuyet,
                ChiSoDienCu = 100, ChiSoDienMoi = 200, DonGiaDien = 3500m, ChiSoNuocCu = 50, ChiSoNuocMoi = 60, DonGiaNuoc = 15000m };
            db.DichVuDienNuocCuaPhongs.Add(p);
            await db.SaveChangesAsync();
            return p;
        }

        [Fact]
        public async Task XacNhanAnhCuHon_SauKhiAnhMoiDaChinhThuc()
        {
            int adminId, id1, id2;
            await using (var db = _fx.CreateDbContext())
            {
                var s = new DebtTestSeeder(db);
                var r = await s.RoomAsync(await s.BranchAsync("Z"), "Z");
                adminId = (await Admin(db)).NguoiDungId;
                var p = new DichVuDienNuocCuaPhong { PhongTroId = r.PhongTroId, Thang = 9, Nam = 2026, ChiSoDienCu = 100, ChiSoDienMoi = 100, ChiSoNuocCu = 50, ChiSoNuocMoi = 50, DonGiaDien = 3000, DonGiaNuoc = 15000 };
                db.DichVuDienNuocCuaPhongs.Add(p);
                await db.SaveChangesAsync();
                var a = new AnhChiSoDongHo { DichVuDienNuocCuaPhongId = p.DichVuDienNuocCuaPhongId, LoaiDongHo = LoaiDongHo.Dien, Url = "u1", TrangThaiXuLy = TrangThaiXuLyAnhChiSo.DocDuoc, GiaTriAIGoiY = 150 };
                db.AnhChiSoDongHos.Add(a); await db.SaveChangesAsync();
                var b = new AnhChiSoDongHo { DichVuDienNuocCuaPhongId = p.DichVuDienNuocCuaPhongId, LoaiDongHo = LoaiDongHo.Dien, Url = "u2", TrangThaiXuLy = TrangThaiXuLyAnhChiSo.DocDuoc, GiaTriAIGoiY = 160 };
                db.AnhChiSoDongHos.Add(b); await db.SaveChangesAsync();
                id1 = a.AnhChiSoDongHoId; id2 = b.AnhChiSoDongHoId;
            }
            await using (var db = _fx.CreateDbContext())
            {
                var k = await MeterImageStoreTests.CreateWorkflowService(db).ConfirmImageAsync(new ConfirmMeterImageRequest { AnhChiSoDongHoId = id2, GiaTriXacNhan = 160, GhiChu = "x" }, adminId);
                Assert.True(k.Success, "Bước chuẩn bị: " + k.Message);
            }
            await using (var db = _fx.CreateDbContext())
            {
                var k = await MeterImageStoreTests.CreateWorkflowService(db).ConfirmImageAsync(new ConfirmMeterImageRequest { AnhChiSoDongHoId = id1, GiaTriXacNhan = 150, GhiChu = "x" }, adminId);
                Assert.True(k.Success, "Xác nhận ảnh cũ hơn: " + k.Message);
            }
        }

        [Fact]
        public async Task DonGiaDien_KhongLayNhamDichVuCoChuDien()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z");
            foreach (var (ten, gia) in new[] { ("Bảo trì điện thoại " + s.Suffix, 50000m), ("Tiền điện " + s.Suffix, 3500m), ("Nước uống bình " + s.Suffix, 60000m), ("Tiền nước " + s.Suffix, 15000m) })
            {
                var dv = new DichVu { TenDichVu = ten, DonVi = "x" };
                db.DichVus.Add(dv); await db.SaveChangesAsync();
                db.DichVuChiNhanhs.Add(new DichVuChiNhanh { ChiNhanhId = b.ChiNhanhId, DichVuId = dv.DichVuId, GiaDichVu = gia }); await db.SaveChangesAsync();
            }
            var st = new MeterImageStore(db);
            var dien = await st.GetServicePriceAsync("điện", b.ChiNhanhId);
            var nuoc = await st.GetServicePriceAsync("nước", b.ChiNhanhId);
            Assert.True(dien == 3500m && nuoc == 15000m, $"điện={dien}, nước={nuoc}");
        }

        [Fact]
        public async Task XoaBangGia_RoiThemLai()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db);
            var dv = new DichVu { TenDichVu = "Rác " + s.Suffix, DonVi = "tháng" }; db.DichVus.Add(dv); await db.SaveChangesAsync();
            var svc = new DichVuService(new DichVuStore(db), new EfUnitOfWork(db), new EmployeeAccessService(new EmployeeBranchStore(db)));
            var req = new DichVuChiNhanhReq { ChiNhanhId = b.ChiNhanhId, DichVuId = dv.DichVuId, GiaDichVu = 20000 };
            Assert.True((await svc.CreateDichVuChiNhanhAsync(ad.NguoiDungId, req)).Success);
            var id = await db.DichVuChiNhanhs.Where(x => x.DichVuId == dv.DichVuId).Select(x => x.DichVuChiNhanhId).SingleAsync();
            Assert.True((await svc.DeleteDichVuChiNhanhAsync(ad.NguoiDungId, id)).Success);
            var ex = await Record.ExceptionAsync(async () => Assert.True((await svc.CreateDichVuChiNhanhAsync(ad.NguoiDungId, req)).Success));
            Assert.True(ex == null, "Thêm lại bảng giá đã xóa: " + ex?.GetType().Name + " / " + ex?.InnerException?.Message);
        }

        private static DichVuService DichVus(ApplicationDbContext db) =>
            new(new DichVuStore(db), new EfUnitOfWork(db), new EmployeeAccessService(new EmployeeBranchStore(db)));

        private static async Task<DichVuChiNhanh> BangGia(ApplicationDbContext db, ChiNhanh b, string ten, decimal gia)
        {
            var dv = new DichVu { TenDichVu = ten, DonVi = "tháng" };
            db.DichVus.Add(dv);
            await db.SaveChangesAsync();
            var g = new DichVuChiNhanh { ChiNhanhId = b.ChiNhanhId, DichVuId = dv.DichVuId, GiaDichVu = gia };
            db.DichVuChiNhanhs.Add(g);
            await db.SaveChangesAsync();
            return g;
        }

        private static async Task<List<ChiTietHoaDon>> LapHoaDon(ApplicationDbContext db, ChiNhanh b, PhongTro r, int adminId, int thang, int nam, int hopDongId)
        {
            var k = await Issuance(db).CreateDraftsAsync(new CreateInvoiceDraftsRequest { ChiNhanhId = b.ChiNhanhId, Thang = thang, Nam = nam, PhongTroIds = new[] { r.PhongTroId } }, adminId);
            Assert.True(k.Success, k.Message);
            return await Dong(db, hopDongId, thang, nam);
        }

        private static Task<List<ChiTietHoaDon>> Dong(ApplicationDbContext db, int hopDongId, int thang, int nam) =>
            db.ChiTietHoaDons.AsNoTracking().Where(c => c.HoaDon.HopDongId == hopDongId && c.HoaDon.Thang == thang && c.HoaDon.Nam == nam && !c.HoaDon.IsDeleted && !c.IsDeleted).ToListAsync();

        private static decimal Tien(List<ChiTietHoaDon> dong, string dau) => dong.Where(d => d.TenDichVu.StartsWith(dau)).Sum(d => d.TongTien);

        // Xóa bảng giá thì đóng đăng ký của các phòng: những ngày đã dùng vẫn tính, các tháng sau không còn tính.
        [Fact]
        public async Task XoaBangGia_DongDangKyCuaPhong_ThangSauKhongTinh()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            var hd = await s.ContractAsync(r, await s.TenantAsync("Z"), start: Vn(2026, 1, 1));
            var sau = DateTime.UtcNow.AddHours(7).AddMonths(1);
            await Ky(db, r, sau.Month, sau.Year);
            var g = await BangGia(db, b, "Giữ xe " + s.Suffix, 100000m);
            db.DangKyDichVus.Add(new DangKyDichVu { PhongTroId = r.PhongTroId, DichVuChiNhanhId = g.DichVuChiNhanhId, SoLuong = 1, NgayBatDau = Vn(2026, 1, 1) });
            await db.SaveChangesAsync();

            Assert.True((await DichVus(db).DeleteDichVuChiNhanhAsync(ad.NguoiDungId, g.DichVuChiNhanhId)).Success);

            Assert.NotNull((await db.DangKyDichVus.AsNoTracking().SingleAsync(d => d.PhongTroId == r.PhongTroId)).NgayKetThuc);
            var dong = await LapHoaDon(db, b, r, ad.NguoiDungId, sau.Month, sau.Year, hd.HopDongId);
            Assert.Equal(0m, Tien(dong, "Giữ xe"));
        }

        // Dữ liệu cũ: bảng giá đã xóa trước khi có bản sửa nên đăng ký vẫn mở. Không tính, kể cả sau khi thêm lại bảng giá.
        [Fact]
        public async Task BangGiaDaXoaTuTruoc_DangKyConMo_KhongTinhTien_KeCaSauKhiThemLai()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            var hd = await s.ContractAsync(r, await s.TenantAsync("Z"), start: Vn(2026, 1, 1));
            await Ky(db, r, 9, 2026); await Ky(db, r, 10, 2026);
            var g = await BangGia(db, b, "Giữ xe " + s.Suffix, 100000m);
            db.DangKyDichVus.Add(new DangKyDichVu { PhongTroId = r.PhongTroId, DichVuChiNhanhId = g.DichVuChiNhanhId, SoLuong = 1, NgayBatDau = Vn(2026, 1, 1) });
            g.IsDeleted = true;
            g.NgayCapNhat = Vn(2026, 8, 15);
            await db.SaveChangesAsync();

            Assert.Equal(0m, Tien(await LapHoaDon(db, b, r, ad.NguoiDungId, 9, 2026, hd.HopDongId), "Giữ xe"));

            Assert.True((await DichVus(db).CreateDichVuChiNhanhAsync(ad.NguoiDungId, new DichVuChiNhanhReq { ChiNhanhId = b.ChiNhanhId, DichVuId = g.DichVuId, GiaDichVu = 120000m })).Success);
            Assert.Equal(0m, Tien(await LapHoaDon(db, b, r, ad.NguoiDungId, 10, 2026, hd.HopDongId), "Giữ xe"));
        }

        [Fact]
        public async Task DoiSoLuongDichVu_GiuNgayCuTrenForm_ApDungTuHomNay()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            var g = await BangGia(db, b, "Nước bình " + s.Suffix, 50000m);
            var ngayCu = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            db.DangKyDichVus.Add(new DangKyDichVu { PhongTroId = r.PhongTroId, DichVuChiNhanhId = g.DichVuChiNhanhId, SoLuong = 1, NgayBatDau = ngayCu });
            await db.SaveChangesAsync();

            var k = await DichVus(db).LuuDangKyDichVuAsync(ad.NguoiDungId, new DangKyDichVuReq { PhongTroId = r.PhongTroId,
                DichVus = new List<DangKyDichVuItem> { new() { DichVuChiNhanhId = g.DichVuChiNhanhId, IsSelected = true, SoLuong = 3, NgayBatDau = new DateTime(2026, 1, 1) } } });

            Assert.True(k.Success, k.Message);
            var rows = await db.DangKyDichVus.AsNoTracking().Where(d => d.PhongTroId == r.PhongTroId).OrderBy(d => d.DangKyDichVuId).ToListAsync();
            var homNay = DateTime.UtcNow.AddHours(7).Date;
            Assert.Equal(2, rows.Count);
            Assert.Equal((1, ngayCu.Date, homNay.AddDays(-1)), (rows[0].SoLuong, rows[0].NgayBatDau.AddHours(7).Date, rows[0].NgayKetThuc!.Value.AddHours(7).Date));
            Assert.Equal((3, homNay), (rows[1].SoLuong, rows[1].NgayBatDau.AddHours(7).Date));
            Assert.Null(rows[1].NgayKetThuc);
        }

        // Đăng ký mới bắt đầu hôm nay thì sửa thẳng số lượng, không tách dòng (tránh dòng kết thúc trước ngày bắt đầu).
        [Fact]
        public async Task DoiSoLuongDichVu_DangKyBatDauHomNay_SuaThang()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            var g = await BangGia(db, b, "Nước bình " + s.Suffix, 50000m);
            var homNay = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7).Date, DateTimeKind.Utc);
            db.DangKyDichVus.Add(new DangKyDichVu { PhongTroId = r.PhongTroId, DichVuChiNhanhId = g.DichVuChiNhanhId, SoLuong = 1, NgayBatDau = homNay });
            await db.SaveChangesAsync();

            var k = await DichVus(db).LuuDangKyDichVuAsync(ad.NguoiDungId, new DangKyDichVuReq { PhongTroId = r.PhongTroId,
                DichVus = new List<DangKyDichVuItem> { new() { DichVuChiNhanhId = g.DichVuChiNhanhId, IsSelected = true, SoLuong = 2, NgayBatDau = homNay } } });

            Assert.True(k.Success, k.Message);
            var row = await db.DangKyDichVus.AsNoTracking().SingleAsync(d => d.PhongTroId == r.PhongTroId);
            Assert.Equal((2, homNay.Date), (row.SoLuong, row.NgayBatDau.AddHours(7).Date));
            Assert.Null(row.NgayKetThuc);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task TraPhongNgay1_LapDuocHoaDon(bool luuCuoiNgay)
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z"); var t = await s.TenantAsync("Z");
            var ketThuc = luuCuoiNgay ? Vn(2026, 9, 1, 23, 59, 59) : new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
            var c = await s.ContractAsync(r, t, start: Vn(2026, 1, 1), end: ketThuc); await Ky(db, r, 9, 2026);
            var chan = ThanhLyCalculator.TimLyDoChan(c.TrangThaiHopDong, c.ThoiDiemKetThuc, 0m, c.HopDongId, Array.Empty<ThanhLyHoaDonInput>());
            var k = await Issuance(db).CreateDraftsAsync(new CreateInvoiceDraftsRequest { ChiNhanhId = b.ChiNhanhId, Thang = 9, Nam = 2026, PhongTroIds = new[] { r.PhongTroId } }, ad.NguoiDungId);
            Assert.True(k.Success && k.Data!.CreatedCount == 1, $"Tạo được {k.Data?.CreatedCount} hóa đơn, số mục {k.Data?.Items.Count}; thanh lý bị chặn: {string.Join(" ", chan)}");
        }

        [Fact]
        public async Task HopDongThuong_PhongDaCoNguoiKhacDatCoc()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z"); var t = await s.TenantAsync("Z");
            r.TrangThai = TrangThaiPhong.Trong; r.SoNguoiToiDa = 3;
            await GiuCho(db, r, s.Suffix);
            var k = await HopDongs(db).CreateAsync(ad.NguoiDungId, new HopDongReq { PhongTroId = r.PhongTroId, NguoiThueId = t.NguoiThueId, ThoiDiemBatDau = DateTime.UtcNow, TienThuePhong = 1000000, TienCocPhong = 0 });
            Assert.False(k.Success, "Tạo được hợp đồng cho người khác trên phòng đang có khách đã đặt cọc.");
        }

        [Fact]
        public async Task XoaChiNhanh_ConHopDongHoatDong()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var r = await s.RoomAsync(b, "Z"); await s.ContractAsync(r, await s.TenantAsync("Z"));
            var k = await new ChiNhanhService(new ChiNhanhStore(db), new EfUnitOfWork(db), NullLogger<ChiNhanhService>.Instance).XoaChiNhanh(b.ChiNhanhId);
            Assert.False(k.IsSuccess, "Xóa được chi nhánh còn hợp đồng hoạt động: " + k.Message);
        }

        [Fact]
        public async Task TaoLaiMaChiNhanhDaXoa()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z");
            var svc = new ChiNhanhService(new ChiNhanhStore(db), new EfUnitOfWork(db), NullLogger<ChiNhanhService>.Instance);
            b.MaChiNhanh = b.MaChiNhanh.ToUpper(); await db.SaveChangesAsync();
            Assert.True((await svc.XoaChiNhanh(b.ChiNhanhId)).IsSuccess);
            var k = await svc.ThemChiNhanhMoi(new ChiNhanhReq { MaChiNhanh = b.MaChiNhanh, TenChiNhanh = "Lại", DiaChi = "x", SoDienThoai = "0900000000", MoTa = "x" });
            Assert.True(k.IsSuccess, "Tạo lại mã đã xóa: " + k.Message);
        }

        [Fact]
        public async Task HopDongMoi_ChongNgayVoiHopDongCu()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z"); var cu = await s.TenantAsync("Z"); var moi = await s.TenantAsync("Y");
            r.SoNguoiToiDa = 3; await db.SaveChangesAsync();
            await s.ContractAsync(r, cu, start: Vn(2026, 1, 1), end: Vn(2026, 9, 20, 23, 59, 59), status: TrangThaiHopDong.DaKetThuc);
            var k = await HopDongs(db).CreateAsync(ad.NguoiDungId, new HopDongReq { PhongTroId = r.PhongTroId, NguoiThueId = moi.NguoiThueId, ThoiDiemBatDau = new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), TienThuePhong = 3000000, TienCocPhong = 0 });
            Assert.False(k.Success, "Tạo được hợp đồng từ 10/09 khi hợp đồng cũ của phòng tới 20/09.");
        }

        [Fact]
        public async Task VaoGiuaThang_TienDienTheoSoThucDung()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            await s.ContractAsync(r, await s.TenantAsync("Z"), start: Vn(2026, 9, 16)); await Ky(db, r, 9, 2026);
            var k = await Issuance(db).CreateDraftsAsync(new CreateInvoiceDraftsRequest { ChiNhanhId = b.ChiNhanhId, Thang = 9, Nam = 2026, PhongTroIds = new[] { r.PhongTroId } }, ad.NguoiDungId);
            var hdId = k.Data!.Items.Single().HoaDonId;
            var dien = await db.ChiTietHoaDons.Where(c => c.HoaDonId == hdId && c.TenDichVu.StartsWith("Tiền điện")).Select(c => new { c.TenDichVu, c.TongTien }).SingleAsync();
            Assert.True(dien.TongTien == 350000m, $"{dien.TenDichVu} = {dien.TongTien} (đồng hồ chạy 100 kWh x 3500 = 350000)");
        }

        [Fact]
        public async Task SuaNgayKetThuc_KhiDaCoHoaDonThangDo()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z"); var t = await s.TenantAsync("Z");
            var c = await s.ContractAsync(r, t, start: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), end: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc));
            await s.InvoiceAsync(c, TrangThaiPhatHanhHoaDon.DaGui, TrangThaiHoaDon.ChuaThanhToan, 3000000, null, month: 9, year: 2026);
            var k = await HopDongs(db).UpdateAsync(ad.NguoiDungId, c.HopDongId, new HopDongReq { HopDongId = c.HopDongId, PhongTroId = r.PhongTroId, NguoiThueId = t.NguoiThueId, ThoiDiemBatDau = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), ThoiDiemKetThuc = new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), TienThuePhong = 1, TienCocPhong = 1 });
            Assert.False(k.Success, "Form sửa đổi được ngày kết thúc về 10/09 dù đã có hóa đơn T9 tính trọn tháng.");
        }

        [Fact]
        public async Task LocNgayBatDau_ThayHopDongGiaHan()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            await s.ContractAsync(r, await s.TenantAsync("Z"), start: Vn(2026, 12, 1), end: Vn(2027, 11, 30, 23, 59, 59));
            var k = await HopDongs(db).DanhSachHopDongSideAsync(ad.NguoiDungId, new HopDongFilterReq { Draw = 1, Start = 0, Length = 10, ChiNhanhId = b.ChiNhanhId, StartDate = new DateTime(2026, 12, 1), EndDate = new DateTime(2026, 12, 31) });
            Assert.True(k.data.Count() == 1, $"Lọc 01/12-31/12 thấy {k.data.Count()} hợp đồng gia hạn bắt đầu 01/12.");
        }

        // Hai hợp đồng trong tháng: chia theo số ngày ở của từng hợp đồng trên tổng ngày có người ở, tổng luôn đủ số đồng hồ.
        [Fact]
        public async Task HaiHopDongTrongThang_ChiaTheoNgayO_TongDuSoDongHo()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            var cu = await s.ContractAsync(r, await s.TenantAsync("Z"), start: Vn(2026, 1, 1), end: Vn(2026, 9, 10, 23, 59, 59), status: TrangThaiHopDong.DaKetThuc);
            var moi = await s.ContractAsync(r, await s.TenantAsync("Y"), start: Vn(2026, 9, 16));
            var ky = await Ky(db, r, 9, 2026);

            var dongMoi = await LapHoaDon(db, b, r, ad.NguoiDungId, 9, 2026, moi.HopDongId);
            var dongCu = await Dong(db, cu.HopDongId, 9, 2026);
            Assert.Equal((140000m, 210000m), (Tien(dongCu, "Tiền điện"), Tien(dongMoi, "Tiền điện")));
            Assert.Equal((60000m, 90000m), (Tien(dongCu, "Tiền nước"), Tien(dongMoi, "Tiền nước")));

            // Sửa số khi cả hai hóa đơn còn nháp: vẫn chia như vậy và vẫn đủ 160 kWh.
            await using (var tx = await db.Database.BeginTransactionAsync())
            {
                var k = await MeterImageStoreTests.CreateWorkflowService(db).AdjustReadingsInCurrentTransactionAsync(
                    new MeterAdjustmentRequest { DichVuDienNuocCuaPhongId = ky.DichVuDienNuocCuaPhongId, ChiSoDienMoi = 260, ChiSoNuocMoi = 60, LyDo = "x" }, ad.NguoiDungId);
                Assert.True(k.Success, k.Message);
                await db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            Assert.Equal((224000m, 336000m), (Tien(await Dong(db, cu.HopDongId, 9, 2026), "Tiền điện"), Tien(await Dong(db, moi.HopDongId, 9, 2026), "Tiền điện")));
        }

        // Khách cũ trả phòng, hóa đơn đã gửi tính đủ số đồng hồ. Khách mới vào cùng tháng không bị tính lại phần đó.
        [Fact]
        public async Task KhachMoiVaoCungThang_KhongTinhLaiPhanDaTinhChoKhachCu()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            var cu = await s.ContractAsync(r, await s.TenantAsync("Z"), start: Vn(2026, 1, 1), end: Vn(2026, 9, 10, 23, 59, 59));
            await Ky(db, r, 9, 2026);
            Assert.Equal(350000m, Tien(await LapHoaDon(db, b, r, ad.NguoiDungId, 9, 2026, cu.HopDongId), "Tiền điện"));
            await db.HoaDons.Where(h => h.HopDongId == cu.HopDongId).ExecuteUpdateAsync(u => u.SetProperty(h => h.TrangThaiPhatHanh, TrangThaiPhatHanhHoaDon.DaGui));
            cu.TrangThaiHopDong = TrangThaiHopDong.DaKetThuc;
            var moi = await s.ContractAsync(r, await s.TenantAsync("Y"), start: Vn(2026, 9, 16));
            moi.TienThuePhong = 3000000m;
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var dongMoi = await LapHoaDon(db, b, r, ad.NguoiDungId, 9, 2026, moi.HopDongId);
            Assert.Equal(0m, Tien(dongMoi, "Tiền điện"));
            Assert.Equal(0m, Tien(dongMoi, "Tiền nước"));
            Assert.Equal(1500000m, Tien(dongMoi, "Tiền thuê phòng"));
        }

        [Fact]
        public async Task TraPhongNgay1_LapTuDongCungThayHopDong()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var r = await s.RoomAsync(b, "Z");
            var c = await s.ContractAsync(r, await s.TenantAsync("Z"), start: Vn(2026, 1, 1), end: Vn(2026, 9, 1, 23, 59, 59));
            await Ky(db, r, 9, 2026);
            var lichSu = new MeterConsumptionHistoryStore(db);
            var store = new AutoInvoiceStore(db, lichSu);
            var key = new RoomPeriodKey(r.PhongTroId, 9, 2026);
            Assert.Equal(c.HopDongId, Assert.Single((await store.GetRoomContextAsync(r.PhongTroId, 9, 2026, 6))!.HopDongHieuLuc).HopDongId);
            Assert.Equal(c.HopDongId, Assert.Single((await store.GetRoomContextsAsync(new[] { key }, 6))[key].HopDongHieuLuc).HopDongId);
            Assert.Equal(c.HopDongId, (await lichSu.GetAsync(r.PhongTroId, 9, 2026, 6)).HopDongId);
        }

        private static async Task GiuCho(ApplicationDbContext db, PhongTro r, string suffix, TrangThaiYeuCauGiuCho trangThai = TrangThaiYeuCauGiuCho.DangGiuCho)
        {
            var u = new NguoiDung { TenDangNhap = "kv" + suffix, MatKhauHash = "h", Role = Role.KhachVangLai, IsActive = true };
            db.NguoiDungs.Add(u);
            await db.SaveChangesAsync();
            var kv = new KhachVangLai { NguoiDungId = u.NguoiDungId, HoTen = "Khách cọc", SoDienThoai = "0900000009", Email = suffix + "@k.vn" };
            db.KhachVangLais.Add(kv);
            await db.SaveChangesAsync();
            db.YeuCauGiuChos.Add(new YeuCauGiuCho { KhachVangLaiId = kv.KhachVangLaiId, PhongTroId = r.PhongTroId, SoTienGiuCho = 500000, TrangThai = trangThai, HanKyHopDong = DateTime.UtcNow.AddDays(1) });
            await db.SaveChangesAsync();
        }

        [Fact]
        public async Task HopDongThuong_GiuChoDaHuy_VanTaoDuoc()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z"); var t = await s.TenantAsync("Z");
            r.TrangThai = TrangThaiPhong.Trong; r.SoNguoiToiDa = 3;
            await GiuCho(db, r, s.Suffix, TrangThaiYeuCauGiuCho.DaHuy);
            var k = await HopDongs(db).CreateAsync(ad.NguoiDungId, new HopDongReq { PhongTroId = r.PhongTroId, NguoiThueId = t.NguoiThueId, ThoiDiemBatDau = DateTime.UtcNow, TienThuePhong = 1000000, TienCocPhong = 0 });
            Assert.True(k.Success, k.Message);
        }

        // Trả phòng buổi sáng, khách mới vào buổi chiều cùng ngày là bình thường nên vẫn cho.
        [Fact]
        public async Task HopDongMoi_BatDauDungNgayHopDongCuKetThuc_VanTaoDuoc()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z"); var cu = await s.TenantAsync("Z"); var moi = await s.TenantAsync("Y");
            r.SoNguoiToiDa = 3; await db.SaveChangesAsync();
            await s.ContractAsync(r, cu, start: Vn(2026, 1, 1), end: Vn(2026, 9, 20, 23, 59, 59), status: TrangThaiHopDong.DaKetThuc);
            var k = await HopDongs(db).CreateAsync(ad.NguoiDungId, new HopDongReq { PhongTroId = r.PhongTroId, NguoiThueId = moi.NguoiThueId, ThoiDiemBatDau = new DateTime(2026, 9, 20, 0, 0, 0, DateTimeKind.Utc), TienThuePhong = 3000000, TienCocPhong = 0 });
            Assert.True(k.Success, k.Message);
        }

        [Fact]
        public async Task SuaHopDong_KhongDoiNgayKetThuc_KhiDaCoHoaDon_VanLuuDuoc()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z"); var t = await s.TenantAsync("Z");
            // Ngày kết thúc lưu 23:59:59 giờ VN (màn trả phòng), form gửi lại cùng ngày ở 00:00Z.
            var c = await s.ContractAsync(r, t, start: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), end: Vn(2026, 9, 30, 23, 59, 59));
            await s.InvoiceAsync(c, TrangThaiPhatHanhHoaDon.DaGui, TrangThaiHoaDon.ChuaThanhToan, 3000000, null, month: 9, year: 2026);
            var k = await HopDongs(db).UpdateAsync(ad.NguoiDungId, c.HopDongId, new HopDongReq { HopDongId = c.HopDongId, PhongTroId = r.PhongTroId, NguoiThueId = t.NguoiThueId, ThoiDiemBatDau = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), ThoiDiemKetThuc = new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc), TienThuePhong = 1, TienCocPhong = 1 });
            Assert.True(k.Success, k.Message);
        }

        [Fact]
        public async Task XoaChiNhanhHoacPhong_ConKhachDangGiuCho_BiChan()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db); var r = await s.RoomAsync(b, "Z");
            r.TrangThai = TrangThaiPhong.Trong;
            await GiuCho(db, r, s.Suffix);

            var cn = await new ChiNhanhService(new ChiNhanhStore(db), new EfUnitOfWork(db), NullLogger<ChiNhanhService>.Instance).XoaChiNhanh(b.ChiNhanhId);
            Assert.False(cn.IsSuccess, cn.Message);
            Assert.Contains("giữ chỗ", cn.Message);

            var phong = new PhongTroService(new PhongTroStore(db), new EfUnitOfWork(db), new EmployeeAccessService(new EmployeeBranchStore(db)));
            var xoa = await phong.XoaPhongTroAsync(ad.NguoiDungId, r.PhongTroId);
            Assert.False(xoa.Success, xoa.Message);
            Assert.Contains("giữ chỗ", xoa.Message);

            var baoTri = await phong.CapNhatPhongTroAsync(ad.NguoiDungId, new PhongTroReq { PhongTroId = r.PhongTroId, ChiNhanhId = b.ChiNhanhId, SoPhong = r.SoPhong, GiaThue = 1, DienTich = 1, SoNguoiToiDa = 1, TrangThai = AppTrangThaiPhong.BaoTri });
            Assert.False(baoTri.Success, baoTri.Message);
            Assert.Contains("giữ chỗ", baoTri.Message);
        }

        [Fact]
        public async Task SuaBangGia_TrungDongDaXoa_BaoLoiDeHieu()
        {
            await using var db = _fx.CreateDbContext();
            var s = new DebtTestSeeder(db);
            var b = await s.BranchAsync("Z"); var ad = await Admin(db);
            var xoa = await BangGia(db, b, "Rác " + s.Suffix, 20000m);
            var con = await BangGia(db, b, "Wifi " + s.Suffix, 20000m);
            Assert.True((await DichVus(db).DeleteDichVuChiNhanhAsync(ad.NguoiDungId, xoa.DichVuChiNhanhId)).Success);

            var k = await DichVus(db).UpdateDichVuChiNhanhAsync(ad.NguoiDungId, con.DichVuChiNhanhId, new DichVuChiNhanhReq { ChiNhanhId = b.ChiNhanhId, DichVuId = xoa.DichVuId, GiaDichVu = 1m });
            Assert.False(k.Success);
            Assert.Contains("đã xóa", k.Message);
        }
    }
}
