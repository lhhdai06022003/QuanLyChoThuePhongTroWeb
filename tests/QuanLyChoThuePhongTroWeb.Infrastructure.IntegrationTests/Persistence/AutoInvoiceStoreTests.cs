using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Fixtures;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Features;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Persistence
{
    [Collection("PostgreSqlCollection")]
    public class AutoInvoiceStoreTests
    {
        private const int Thang = 10;
        private const int Nam = 2026;

        private readonly PostgreSqlFixture _fixture;

        public AutoInvoiceStoreTests(PostgreSqlFixture fixture)
        {
            _fixture = fixture;
        }

        private static DateTime Utc(int y, int m, int d, int h = 0) => new(y, m, d, h, 0, 0, DateTimeKind.Utc);

        private static async Task<DichVuDienNuocCuaPhong> PeriodAsync(
            ApplicationDbContext db, PhongTro room, int thang, int nam,
            TrangThaiGhiNhan status = TrangThaiGhiNhan.Nhap, decimal dienCu = 100, decimal dienMoi = 100,
            decimal nuocCu = 50, decimal nuocMoi = 50, bool deleted = false)
        {
            var p = new DichVuDienNuocCuaPhong
            {
                PhongTroId = room.PhongTroId,
                Thang = thang,
                Nam = nam,
                ChiSoDienCu = dienCu,
                ChiSoDienMoi = dienMoi,
                DonGiaDien = 3500,
                ChiSoNuocCu = nuocCu,
                ChiSoNuocMoi = nuocMoi,
                DonGiaNuoc = 20000,
                TrangThaiGhiNhan = status,
                IsDeleted = deleted
            };
            db.DichVuDienNuocCuaPhongs.Add(p);
            await db.SaveChangesAsync();
            return p;
        }

        private static async Task<AnhChiSoDongHo> ImageAsync(
            ApplicationDbContext db, DichVuDienNuocCuaPhong period, LoaiDongHo loai, DateTime ngayGui,
            TrangThaiXuLyAnhChiSo status = TrangThaiXuLyAnhChiSo.DocDuoc, bool deleted = false, int? confirmedBy = null, decimal? confirmed = null)
        {
            var img = new AnhChiSoDongHo
            {
                DichVuDienNuocCuaPhongId = period.DichVuDienNuocCuaPhongId,
                LoaiDongHo = loai,
                Url = "https://example.test/x.jpg",
                PublicId = Guid.NewGuid().ToString("N"),
                NgayGui = ngayGui,
                TrangThaiXuLy = status,
                GiaTriAIGoiY = 120m,
                DoTinCay = 0.95,
                IsDeleted = deleted
            };
            if (confirmedBy.HasValue)
            {
                img.GiaTriXacNhan = confirmed ?? 120m;
                img.NguoiXacNhanId = confirmedBy;
                img.NgayXacNhan = ngayGui;
                img.DuocChonLamChiSoChinhThuc = true;
            }
            db.AnhChiSoDongHos.Add(img);
            await db.SaveChangesAsync();
            return img;
        }

        private static async Task<NguoiDung> UserAsync(ApplicationDbContext db, string tag, Role role = Role.NhanVien,
            bool active = true, bool deleted = false, int? nguoiThueId = null)
        {
            var u = new NguoiDung
            {
                TenDangNhap = $"{tag}_{Guid.NewGuid():N}"[..30],
                MatKhauHash = "x",
                Role = role,
                IsActive = active,
                IsDeleted = deleted,
                NguoiThueId = nguoiThueId
            };
            db.NguoiDungs.Add(u);
            await db.SaveChangesAsync();
            return u;
        }

        // Đọc theo lô phải cho đúng kết quả của đọc từng phòng ở mọi tình huống mà các test GetRoomContext bên dưới kiểm.
        [Fact]
        public async Task GetRoomContexts_Batch_MatchesSingleReads_ForEveryScenario()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("B");
            var other = await seeder.BranchAsync("O");
            var tenant = await seeder.TenantAsync("B");
            var keys = new System.Collections.Generic.List<Application.Features.HoaDons.Persistence.RoomPeriodKey>();
            void Key(PhongTro r, int thang = Thang, int nam = Nam) => keys.Add(new(r.PhongTroId, thang, nam));

            // Không có kỳ, không hợp đồng.
            var empty = await seeder.RoomAsync(branch, "BE");
            Key(empty);

            // Kỳ có ảnh (một ảnh đã xóa), thứ tự ảnh mới nhất trước.
            var withImages = await seeder.RoomAsync(other, "BI");
            var p = await PeriodAsync(db, withImages, Thang, Nam, TrangThaiGhiNhan.ChoDuyet, 100, 180, 10, 14);
            await ImageAsync(db, p, LoaiDongHo.Dien, Utc(2026, 10, 25));
            await ImageAsync(db, p, LoaiDongHo.Nuoc, Utc(2026, 10, 26));
            await ImageAsync(db, p, LoaiDongHo.Dien, Utc(2026, 10, 27), deleted: true);
            Key(withImages);

            // Chỉ có kỳ đã xóa.
            var deletedPeriod = await seeder.RoomAsync(branch, "BD");
            await PeriodAsync(db, deletedPeriod, Thang, Nam, TrangThaiGhiNhan.DaDuyet, deleted: true);
            Key(deletedPeriod);

            // Lịch sử của một hợp đồng, có tháng không trọn (06), nhiều kỳ hơn soKy; hỏi thêm kỳ 09 và kỳ 01/2027 (qua năm).
            var history = await seeder.RoomAsync(branch, "BH");
            await seeder.ContractAsync(history, tenant, Utc(2026, 6, 10, 17), null);
            await PeriodAsync(db, history, 6, 2026, TrangThaiGhiNhan.DaDuyet, 0, 5, 0, 1);
            await PeriodAsync(db, history, 7, 2026, TrangThaiGhiNhan.DaDuyet, 5, 30, 1, 3);
            await PeriodAsync(db, history, 8, 2026, TrangThaiGhiNhan.ChoDuyet, 30, 60, 3, 6);
            await PeriodAsync(db, history, 9, 2026, TrangThaiGhiNhan.DaDuyet, 60, 100, 6, 10);
            await PeriodAsync(db, history, Thang, Nam, TrangThaiGhiNhan.DaDuyet, 100, 777, 10, 77);
            Key(history);
            Key(history, 9, 2026);
            Key(history, 1, 2027);

            // Nhiều hợp đồng: hợp lệ, đã hủy, đã xóa, hết trước tháng, bắt đầu sau tháng, sát ranh giới giờ VN.
            var contracts = await seeder.RoomAsync(branch, "BC");
            await seeder.ContractAsync(contracts, await seeder.TenantAsync("C1"), Utc(2026, 1, 1), Utc(2026, 12, 31));
            await seeder.ContractAsync(contracts, await seeder.TenantAsync("C2"), Utc(2026, 1, 1), Utc(2026, 12, 31), TrangThaiHopDong.DaHuy);
            await seeder.ContractAsync(contracts, await seeder.TenantAsync("C3"), Utc(2026, 1, 1), Utc(2026, 12, 31), deleted: true);
            await seeder.ContractAsync(contracts, await seeder.TenantAsync("C4"), Utc(2026, 1, 1), Utc(2026, 9, 20));
            await seeder.ContractAsync(contracts, await seeder.TenantAsync("C5"), Utc(2026, 10, 31, 17), null);
            await seeder.ContractAsync(contracts, await seeder.TenantAsync("C6"), new DateTime(2026, 10, 31, 16, 30, 0, DateTimeKind.Utc), null);
            Key(contracts);
            Key(contracts, 11, 2026);

            // Hóa đơn: đã xóa của tháng, hóa đơn tháng khác, rồi hóa đơn của tháng.
            var invoiced = await seeder.RoomAsync(branch, "BV");
            var invoicedContract = await seeder.ContractAsync(invoiced, tenant);
            await seeder.InvoiceAsync(invoicedContract, TrangThaiPhatHanhHoaDon.DaHuy, TrangThaiHoaDon.ChuaThanhToan, 1m, null, deleted: true, month: Thang, year: Nam);
            await seeder.InvoiceAsync(invoicedContract, TrangThaiPhatHanhHoaDon.Nhap, TrangThaiHoaDon.ChuaThanhToan, 1m, null, month: 9, year: Nam);
            Key(invoiced);
            Key(invoiced, 9, Nam);

            // Kỳ trước: chưa có, đã duyệt, chờ duyệt, đã xóa; hợp đồng mới trong tháng; hợp đồng hết trước tháng trước.
            var prevMissing = await seeder.RoomAsync(branch, "KA");
            await seeder.ContractAsync(prevMissing, tenant, Utc(2026, 1, 1), null);
            var prevApproved = await seeder.RoomAsync(branch, "KB");
            await seeder.ContractAsync(prevApproved, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, prevApproved, 9, 2026, TrangThaiGhiNhan.DaDuyet);
            var prevPending = await seeder.RoomAsync(branch, "KC");
            await seeder.ContractAsync(prevPending, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, prevPending, 9, 2026, TrangThaiGhiNhan.ChoDuyet);
            var prevDeleted = await seeder.RoomAsync(branch, "KD");
            await seeder.ContractAsync(prevDeleted, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, prevDeleted, 9, 2026, TrangThaiGhiNhan.DaDuyet, deleted: true);
            var newContract = await seeder.RoomAsync(branch, "KE");
            await seeder.ContractAsync(newContract, tenant, Utc(2026, 10, 3), null);
            var endedBefore = await seeder.RoomAsync(branch, "KF");
            await seeder.ContractAsync(endedBefore, tenant, Utc(2026, 1, 1), Utc(2026, 8, 31));
            foreach (var r in new[] { prevMissing, prevApproved, prevPending, prevDeleted, newContract, endedBefore })
            {
                Key(r);
            }

            // Kỳ bắt đầu theo dõi: đã duyệt không có kỳ trước; nháp không có kỳ trước; đã duyệt có kỳ cũ hơn.
            var startApproved = await seeder.RoomAsync(branch, "KG");
            await seeder.ContractAsync(startApproved, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, startApproved, Thang, Nam, TrangThaiGhiNhan.DaDuyet, 2316, 2401, 412, 418);
            var startDraft = await seeder.RoomAsync(branch, "KH");
            await seeder.ContractAsync(startDraft, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, startDraft, Thang, Nam, TrangThaiGhiNhan.Nhap);
            var olderPeriod = await seeder.RoomAsync(branch, "KI");
            await seeder.ContractAsync(olderPeriod, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, olderPeriod, 8, 2026, TrangThaiGhiNhan.Nhap);
            await PeriodAsync(db, olderPeriod, Thang, Nam, TrangThaiGhiNhan.DaDuyet);
            foreach (var r in new[] { startApproved, startDraft, olderPeriod })
            {
                Key(r);
            }
            Key(startApproved, 11, 2026);

            // Phòng đã xóa, phòng không tồn tại, khóa trùng.
            var deletedRoom = await seeder.RoomAsync(branch, "BX");
            deletedRoom.IsDeleted = true;
            await db.SaveChangesAsync();
            Key(deletedRoom);
            keys.Add(new(int.MaxValue, Thang, Nam));
            Key(empty);

            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));
            foreach (var soKy in new[] { 0, 2, 6 })
            {
                var batch = await store.GetRoomContextsAsync(keys, soKy);
                foreach (var key in keys.Distinct())
                {
                    var single = await store.GetRoomContextAsync(key.PhongTroId, key.Thang, key.Nam, soKy);
                    if (single == null)
                    {
                        Assert.False(batch.ContainsKey(key), $"Khóa {key} phải vắng trong kết quả lô");
                        continue;
                    }

                    Assert.True(batch.TryGetValue(key, out var fromBatch), $"Thiếu khóa {key} trong kết quả lô");
                    Assert.Equal(System.Text.Json.JsonSerializer.Serialize(single), System.Text.Json.JsonSerializer.Serialize(fromBatch));
                }
            }

            Assert.Empty(await store.GetRoomContextsAsync(Array.Empty<Application.Features.HoaDons.Persistence.RoomPeriodKey>(), 3));

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_UnknownOrDeletedRoom_ReturnsNull()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("D");
            var room = await seeder.RoomAsync(branch, "D");
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            Assert.Null(await store.GetRoomContextAsync(int.MaxValue, Thang, Nam, 3));

            room.IsDeleted = true;
            await db.SaveChangesAsync();
            Assert.Null(await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3));

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_NoPeriod_ReportsNullPeriodAndBranchData()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("P");
            var room = await seeder.RoomAsync(branch, "P");
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var ctx = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3);

            Assert.NotNull(ctx);
            Assert.Null(ctx!.DichVuDienNuocCuaPhongId);
            Assert.Null(ctx.TrangThaiGhiNhan);
            Assert.Empty(ctx.Images);
            Assert.Equal(branch.ChiNhanhId, ctx.ChiNhanhId);
            Assert.Equal(room.SoPhong, ctx.SoPhong);
            Assert.Equal("0900000001", ctx.SoDienThoaiChiNhanh);
            Assert.Equal(branch.TenChiNhanh, ctx.TenChiNhanh);
            Assert.Equal(0m, ctx.DonGiaDien);
            Assert.Equal(0m, ctx.DonGiaNuoc);

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_ReturnsPeriodValuesAndImagesNewestFirst_ExcludingDeleted()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("I");
            var room = await seeder.RoomAsync(branch, "I");
            var period = await PeriodAsync(db, room, Thang, Nam, TrangThaiGhiNhan.ChoDuyet, 100, 130, 50, 60);
            var old = await ImageAsync(db, period, LoaiDongHo.Dien, Utc(2026, 10, 1, 1));
            var newest = await ImageAsync(db, period, LoaiDongHo.Dien, Utc(2026, 10, 2, 1));
            var sameTimeHigherId = await ImageAsync(db, period, LoaiDongHo.Nuoc, Utc(2026, 10, 2, 1));
            await ImageAsync(db, period, LoaiDongHo.Dien, Utc(2026, 10, 3, 1), deleted: true);
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var ctx = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3);

            Assert.Equal(period.DichVuDienNuocCuaPhongId, ctx!.DichVuDienNuocCuaPhongId);
            Assert.Equal(TrangThaiGhiNhan.ChoDuyet, ctx.TrangThaiGhiNhan);
            Assert.Equal(100m, ctx.ChiSoDienCu);
            Assert.Equal(130m, ctx.ChiSoDienMoi);
            Assert.Equal(50m, ctx.ChiSoNuocCu);
            Assert.Equal(60m, ctx.ChiSoNuocMoi);
            Assert.Equal(3500m, ctx.DonGiaDien);
            Assert.Equal(20000m, ctx.DonGiaNuoc);
            Assert.Equal(
                new[] { sameTimeHigherId.AnhChiSoDongHoId, newest.AnhChiSoDongHoId, old.AnhChiSoDongHoId },
                ctx.Images.Select(i => i.AnhChiSoDongHoId).ToArray());

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_DeletedPeriod_IsIgnored()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("E");
            var room = await seeder.RoomAsync(branch, "E");
            await PeriodAsync(db, room, Thang, Nam, deleted: true);
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var ctx = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3);

            Assert.Null(ctx!.DichVuDienNuocCuaPhongId);

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_LichSu_ComesFromSingleContractHistory_LimitedBySoKyLichSuToiDa()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("C");
            var room = await seeder.RoomAsync(branch, "C");
            var tenant = await seeder.TenantAsync("C");
            // 01/07/2026 00:00 giờ VN: các kỳ 07, 08, 09 trọn tháng trong hợp đồng.
            var contract = await seeder.ContractAsync(room, tenant, Utc(2026, 6, 30, 17), null);
            await PeriodAsync(db, room, 7, 2026, TrangThaiGhiNhan.DaDuyet, 10, 30, 1, 3);     // 20 / 2
            await PeriodAsync(db, room, 8, 2026, TrangThaiGhiNhan.DaDuyet, 30, 60, 3, 6);     // 30 / 3
            await PeriodAsync(db, room, 9, 2026, TrangThaiGhiNhan.DaDuyet, 60, 100, 6, 10);   // 40 / 4
            await PeriodAsync(db, room, Thang, Nam, TrangThaiGhiNhan.DaDuyet, 100, 777, 10, 77); // chính kỳ đang xét
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var ctx = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3);

            Assert.Equal(contract.HopDongId, ctx!.LichSu.HopDongId);
            Assert.Equal(31, ctx.LichSu.SoNgayPhu);
            Assert.Equal(31, ctx.LichSu.SoNgayCuaThang);
            Assert.Equal(new[] { 40m, 30m, 20m }, ctx.LichSu.CacKyTronThang.Select(c => c.Dien).ToArray());
            Assert.Equal(4m, ctx.LichSu.CacKyTronThang[0].Nuoc);

            var two = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 2);
            Assert.Equal(new[] { 40m, 30m }, two!.LichSu.CacKyTronThang.Select(c => c.Dien).ToArray());

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_LichSu_NoContract_IsEmptyWithoutContractId()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("Y");
            var room = await seeder.RoomAsync(branch, "Y");
            await PeriodAsync(db, room, 9, 2026, TrangThaiGhiNhan.DaDuyet, 0, 15, 0, 1);
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var ctx = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3);

            Assert.NotNull(ctx!.LichSu);
            Assert.Null(ctx.LichSu.HopDongId);
            Assert.Empty(ctx.LichSu.CacKyTronThang);

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_Contracts_ExcludesCancelledDeletedAndOutsideMonth()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("H");
            var room = await seeder.RoomAsync(branch, "H");
            var t1 = await seeder.TenantAsync("H1");
            var t2 = await seeder.TenantAsync("H2");
            var t3 = await seeder.TenantAsync("H3");
            var t4 = await seeder.TenantAsync("H4");
            var t5 = await seeder.TenantAsync("H5");

            var valid = await seeder.ContractAsync(room, t1, Utc(2026, 1, 1), Utc(2026, 12, 31));
            await seeder.ContractAsync(room, t2, Utc(2026, 1, 1), Utc(2026, 12, 31), TrangThaiHopDong.DaHuy);
            await seeder.ContractAsync(room, t3, Utc(2026, 1, 1), Utc(2026, 12, 31), deleted: true);
            await seeder.ContractAsync(room, t4, Utc(2026, 1, 1), Utc(2026, 9, 20));      // hết hạn trước tháng
            await seeder.ContractAsync(room, t5, Utc(2026, 11, 5), null);                 // bắt đầu sau tháng
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var ctx = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3);

            var contract = Assert.Single(ctx!.HopDongHieuLuc);
            Assert.Equal(valid.HopDongId, contract.HopDongId);
            Assert.Equal(t1.NguoiThueId, contract.NguoiThueId);

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_Contracts_UsesVietnamMonthBoundaries()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("V");
            var room = await seeder.RoomAsync(branch, "V");
            var t1 = await seeder.TenantAsync("V1");
            var t2 = await seeder.TenantAsync("V2");
            // 2026-10-31 17:30 UTC = 01/11/2026 00:30 giờ VN: đã thuộc tháng 11.
            await seeder.ContractAsync(room, t1, Utc(2026, 10, 31, 17), null);
            // 2026-10-31 16:30 UTC = 31/10/2026 23:30 giờ VN: còn thuộc tháng 10.
            var inMonth = await seeder.ContractAsync(room, t2, new DateTime(2026, 10, 31, 16, 30, 0, DateTimeKind.Utc), null);
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var ctx = await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3);

            Assert.Equal(new[] { inMonth.HopDongId }, ctx!.HopDongHieuLuc.Select(c => c.HopDongId).ToArray());

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_ActiveInvoice_IgnoresDeletedInvoicesAndOtherMonths()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("F");
            var room = await seeder.RoomAsync(branch, "F");
            var tenant = await seeder.TenantAsync("F");
            var contract = await seeder.ContractAsync(room, tenant);
            await seeder.InvoiceAsync(contract, TrangThaiPhatHanhHoaDon.DaHuy, TrangThaiHoaDon.ChuaThanhToan, 1m, null, deleted: true, month: Thang, year: Nam);
            await seeder.InvoiceAsync(contract, TrangThaiPhatHanhHoaDon.Nhap, TrangThaiHoaDon.ChuaThanhToan, 1m, null, month: 9, year: Nam);
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            Assert.False((await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3))!.CoHoaDonHoatDong);

            await seeder.InvoiceAsync(contract, TrangThaiPhatHanhHoaDon.Nhap, TrangThaiHoaDon.ChuaThanhToan, 1m, null, month: Thang, year: Nam);
            Assert.True((await store.GetRoomContextAsync(room.PhongTroId, Thang, Nam, 3))!.CoHoaDonHoatDong);

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task GetRoomContext_PreviousPeriodNotClosed_Scenarios()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("K");
            var tenant = await seeder.TenantAsync("K");
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            // Có hợp đồng tháng trước, chưa có bản ghi kỳ trước: chưa chốt.
            var roomA = await seeder.RoomAsync(branch, "KA");
            await seeder.ContractAsync(roomA, tenant, Utc(2026, 1, 1), null);
            Assert.True((await store.GetRoomContextAsync(roomA.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Kỳ trước đã duyệt: đã chốt.
            var roomB = await seeder.RoomAsync(branch, "KB");
            await seeder.ContractAsync(roomB, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, roomB, 9, 2026, TrangThaiGhiNhan.DaDuyet);
            Assert.False((await store.GetRoomContextAsync(roomB.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Kỳ trước mới ở trạng thái chờ duyệt: chưa chốt.
            var roomC = await seeder.RoomAsync(branch, "KC");
            await seeder.ContractAsync(roomC, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, roomC, 9, 2026, TrangThaiGhiNhan.ChoDuyet);
            Assert.True((await store.GetRoomContextAsync(roomC.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Kỳ trước bị xóa mềm coi như không có.
            var roomD = await seeder.RoomAsync(branch, "KD");
            await seeder.ContractAsync(roomD, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, roomD, 9, 2026, TrangThaiGhiNhan.DaDuyet, deleted: true);
            Assert.True((await store.GetRoomContextAsync(roomD.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Hợp đồng chỉ bắt đầu trong tháng này: không có kỳ trước cần chốt.
            var roomE = await seeder.RoomAsync(branch, "KE");
            await seeder.ContractAsync(roomE, tenant, Utc(2026, 10, 3), null);
            Assert.False((await store.GetRoomContextAsync(roomE.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Hợp đồng đã hủy ở tháng trước không bắt buộc kỳ trước.
            var roomF = await seeder.RoomAsync(branch, "KF");
            await seeder.ContractAsync(roomF, tenant, Utc(2026, 1, 1), Utc(2026, 8, 31));
            Assert.False((await store.GetRoomContextAsync(roomF.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Kỳ bắt đầu theo dõi đã chốt (không có kỳ nào trước nó): không cần kỳ trước (spec chi-so-dau-ky mục 4).
            var roomG = await seeder.RoomAsync(branch, "KG");
            await seeder.ContractAsync(roomG, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, roomG, Thang, Nam, TrangThaiGhiNhan.DaDuyet, 2316, 2401, 412, 418);
            Assert.False((await store.GetRoomContextAsync(roomG.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Kỳ sớm nhất mới là nháp (ví dụ khách vừa gửi ảnh): vẫn chặn cho tới khi người chốt duyệt.
            var roomH = await seeder.RoomAsync(branch, "KH");
            await seeder.ContractAsync(roomH, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, roomH, Thang, Nam, TrangThaiGhiNhan.Nhap);
            Assert.True((await store.GetRoomContextAsync(roomH.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Kỳ đã duyệt nhưng có kỳ cũ hơn (tháng 8, nháp) và kỳ trước còn thiếu: không phải kỳ bắt đầu, vẫn chặn.
            var roomI = await seeder.RoomAsync(branch, "KI");
            await seeder.ContractAsync(roomI, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, roomI, 8, 2026, TrangThaiGhiNhan.Nhap);
            await PeriodAsync(db, roomI, Thang, Nam, TrangThaiGhiNhan.DaDuyet);
            Assert.True((await store.GetRoomContextAsync(roomI.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            // Kỳ cũ hơn đã xóa mềm không tính: kỳ đã duyệt vẫn là kỳ bắt đầu.
            var roomJ = await seeder.RoomAsync(branch, "KJ");
            await seeder.ContractAsync(roomJ, tenant, Utc(2026, 1, 1), null);
            await PeriodAsync(db, roomJ, 8, 2026, TrangThaiGhiNhan.DaDuyet, deleted: true);
            await PeriodAsync(db, roomJ, Thang, Nam, TrangThaiGhiNhan.DaDuyet);
            Assert.False((await store.GetRoomContextAsync(roomJ.PhongTroId, Thang, Nam, 3))!.KyTruocChuaChot);

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task FindFallbackActor_PicksEarliestAssignment_TiesByLowestId_SkippingInvalid()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("A");
            var otherBranch = await seeder.BranchAsync("O");
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));
            var admin = await UserAsync(db, "adm", Role.Admin);

            Assert.Null(await store.FindFallbackActorAsync(branch.ChiNhanhId));

            var t0 = Utc(2026, 1, 1);
            async Task<NhanVienChiNhanh> Assign(NguoiDung user, ChiNhanh b, DateTime at, bool active = true, DateTime? revoked = null)
            {
                var a = new NhanVienChiNhanh
                {
                    NguoiDungId = user.NguoiDungId,
                    ChiNhanhId = b.ChiNhanhId,
                    NguoiPhanCongId = admin.NguoiDungId,
                    NgayPhanCong = at,
                    IsActive = active,
                    NgayThuHoi = revoked
                };
                db.NhanVienChiNhanhs.Add(a);
                await db.SaveChangesAsync();
                return a;
            }

            var revokedStaff = await UserAsync(db, "rev", Role.NhanVien);
            var inactiveAssign = await UserAsync(db, "ina", Role.NhanVien);
            var lockedStaff = await UserAsync(db, "lck", Role.NhanVien, active: false);
            var deletedStaff = await UserAsync(db, "dlt", Role.NhanVien, deleted: true);
            var adminStaff = await UserAsync(db, "adm2", Role.Admin);
            var otherBranchStaff = await UserAsync(db, "oth", Role.NhanVien);
            await Assign(revokedStaff, branch, t0.AddDays(-10), true, t0);
            await Assign(inactiveAssign, branch, t0.AddDays(-9), active: false);
            await Assign(lockedStaff, branch, t0.AddDays(-8));
            await Assign(deletedStaff, branch, t0.AddDays(-7));
            await Assign(adminStaff, branch, t0.AddDays(-6));
            await Assign(otherBranchStaff, otherBranch, t0.AddDays(-5));
            Assert.Null(await store.FindFallbackActorAsync(branch.ChiNhanhId));

            var later = await UserAsync(db, "lat", Role.NhanVien);
            var firstOfTie = await UserAsync(db, "ti1", Role.NhanVien);
            var secondOfTie = await UserAsync(db, "ti2", Role.NhanVien);
            await Assign(later, branch, t0.AddDays(5));
            await Assign(firstOfTie, branch, t0);
            await Assign(secondOfTie, branch, t0);

            Assert.Equal(firstOfTie.NguoiDungId, await store.FindFallbackActorAsync(branch.ChiNhanhId));

            await tx.RollbackAsync();
        }

        [Fact]
        public async Task DiscardPendingChanges_DetachesTrackedEntities()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("X");
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var tracked = new ChiNhanh { TenChiNhanh = "x", MaChiNhanh = "X" + Guid.NewGuid().ToString("N")[..8], DiaChi = "x", MoTa = "x", SoDienThoai = "1" };
            db.ChiNhanhs.Add(tracked);
            branch.TenChiNhanh = "Đã sửa nhưng chưa lưu";
            Assert.NotEmpty(db.ChangeTracker.Entries());

            store.DiscardPendingChanges();

            Assert.Empty(db.ChangeTracker.Entries());
            await db.SaveChangesAsync();
            Assert.False(await db.ChiNhanhs.AnyAsync(c => c.MaChiNhanh == tracked.MaChiNhanh));
            Assert.NotEqual("Đã sửa nhưng chưa lưu", (await db.ChiNhanhs.AsNoTracking().SingleAsync(c => c.ChiNhanhId == branch.ChiNhanhId)).TenChiNhanh);

            await tx.RollbackAsync();
        }


        // ---------- Truy vấn điều chỉnh ----------

        private static async Task<HoaDon> InvoiceWithHanAsync(
            ApplicationDbContext db, DebtTestSeeder seeder, HopDong contract, DateTime? han,
            TrangThaiPhatHanhHoaDon issue = TrangThaiPhatHanhHoaDon.ChoDuyet, bool deleted = false)
        {
            var inv = await seeder.InvoiceAsync(contract, issue, TrangThaiHoaDon.ChuaThanhToan, 1_000_000m, null, deleted: deleted);
            inv.HanPhanHoi = han;
            await db.SaveChangesAsync();
            return inv;
        }

        [Fact]
        public async Task GetAdjustmentSnapshot_ReturnsInvoiceBranchRoomAndMeterReadings_AndNullForDeletedOrMissing()
        {
            await using var db = _fixture.CreateDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var seeder = new DebtTestSeeder(db);
            var branch = await seeder.BranchAsync("A");
            var room = await seeder.RoomAsync(branch, "A");
            var tenant = await seeder.TenantAsync("A");
            var contract = await seeder.ContractAsync(room, tenant);
            var period = await PeriodAsync(db, room, Thang, Nam, TrangThaiGhiNhan.DaDuyet, 100, 130, 50, 60);
            var han = Utc(2026, 10, 20, 3);
            var inv = await InvoiceWithHanAsync(db, seeder, contract, han);
            inv.DichVuDienNuocCuaPhongId = period.DichVuDienNuocCuaPhongId;
            var noPeriod = await InvoiceWithHanAsync(db, seeder, contract, han);
            var deleted = await InvoiceWithHanAsync(db, seeder, contract, han, deleted: true);
            await db.SaveChangesAsync();
            var store = new AutoInvoiceStore(db, new MeterConsumptionHistoryStore(db));

            var snap = await store.GetAdjustmentSnapshotAsync(inv.HoaDonId);

            Assert.NotNull(snap);
            Assert.Equal(inv.MaHoaDon, snap!.MaHoaDon);
            Assert.Equal(contract.HopDongId, snap.HopDongId);
            Assert.Equal(branch.ChiNhanhId, snap.ChiNhanhId);
            Assert.Equal(room.PhongTroId, snap.PhongTroId);
            Assert.Equal(inv.Thang, snap.Thang);
            Assert.Equal(inv.Nam, snap.Nam);
            Assert.Equal(TrangThaiPhatHanhHoaDon.ChoDuyet, snap.TrangThaiPhatHanh);
            Assert.Equal(TrangThaiHoaDon.ChuaThanhToan, snap.TrangThaiHoaDon);
            Assert.Equal(han, snap.HanPhanHoi);
            Assert.Equal(period.DichVuDienNuocCuaPhongId, snap.DichVuDienNuocCuaPhongId);
            Assert.Equal((100m, 130m, 50m, 60m), (snap.ChiSoDienCu, snap.ChiSoDienMoi, snap.ChiSoNuocCu, snap.ChiSoNuocMoi));

            var withoutPeriod = await store.GetAdjustmentSnapshotAsync(noPeriod.HoaDonId);
            Assert.Null(withoutPeriod!.DichVuDienNuocCuaPhongId);
            Assert.Equal((0m, 0m, 0m, 0m), (withoutPeriod.ChiSoDienCu, withoutPeriod.ChiSoDienMoi, withoutPeriod.ChiSoNuocCu, withoutPeriod.ChiSoNuocMoi));

            Assert.Null(await store.GetAdjustmentSnapshotAsync(deleted.HoaDonId));
            Assert.Null(await store.GetAdjustmentSnapshotAsync(int.MaxValue));

            await tx.RollbackAsync();
        }
    }
}
