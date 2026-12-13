using Microsoft.EntityFrameworkCore;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Fixtures;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.IntegrationTests.Persistence;

// Bảng phieu_chi (spec so-chi-phi §3.1): check constraint số tiền, unique sự cố chỉ tính phiếu chưa hủy, index báo cáo.
[Collection("PostgreSqlCollection")]
public sealed class PhieuChiSchemaTests(PostgreSqlFixture fixture)
{
    [Fact]
    public async Task PhieuChi_IsSavedWithAllFields()
    {
        await using var context = fixture.CreateDbContext();
        await using var tx = await context.Database.BeginTransactionAsync();
        var world = await SeedAsync(context);
        var ngayChi = new DateTime(2026, 11, 30, 16, 30, 0, DateTimeKind.Utc);
        var phieu = NewPhieu(world, 1250000m, world.SuCo);
        phieu.NgayChi = ngayChi;
        phieu.PhongTroId = world.Room.PhongTroId;
        phieu.AnhChungTuUrl = "https://example.test/a.jpg";
        phieu.AnhChungTuPublicId = "expense-proofs/a";
        context.PhieuChis.Add(phieu);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var stored = await context.PhieuChis.AsNoTracking().SingleAsync(p => p.PhieuChiId == phieu.PhieuChiId);
        Assert.Equal(1250000m, stored.SoTien);
        Assert.Equal(DanhMucChiPhi.SuaChuaBaoTri, stored.DanhMuc);
        Assert.Equal(HinhThucChi.ChuyenKhoan, stored.HinhThucChi);
        Assert.Equal(ngayChi, stored.NgayChi);
        Assert.Equal(DateTimeKind.Utc, stored.NgayChi.Kind);
        Assert.Equal(world.SuCo.Id, stored.YeuCauSuCoId);
        Assert.False(stored.IsDeleted);
        await tx.RollbackAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000)]
    public async Task SoTienNotPositive_IsRejectedByCheckConstraint(int soTien)
    {
        await using var context = fixture.CreateDbContext();
        await using var tx = await context.Database.BeginTransactionAsync();
        var world = await SeedAsync(context);
        context.PhieuChis.Add(NewPhieu(world, soTien, suCo: null));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        Assert.Contains("CK_PhieuChi_SoTien", ex.InnerException?.Message ?? ex.Message);
    }

    [Fact]
    public async Task SecondActivePhieuForSameSuCo_IsRejectedByUniqueIndex()
    {
        await using var context = fixture.CreateDbContext();
        await using var tx = await context.Database.BeginTransactionAsync();
        var world = await SeedAsync(context);
        context.PhieuChis.Add(NewPhieu(world, 500000m, world.SuCo));
        await context.SaveChangesAsync();

        context.PhieuChis.Add(NewPhieu(world, 500000m, world.SuCo));
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        Assert.Contains("IX_phieu_chi_YeuCauSuCoId", ex.InnerException?.Message ?? ex.Message);
    }

    [Fact]
    public async Task CancelledPhieu_AllowsNewPhieuForSameSuCo()
    {
        await using var context = fixture.CreateDbContext();
        await using var tx = await context.Database.BeginTransactionAsync();
        var world = await SeedAsync(context);
        var first = NewPhieu(world, 500000m, world.SuCo);
        context.PhieuChis.Add(first);
        await context.SaveChangesAsync();

        first.Huy(world.User.NguoiDungId, "Ghi nhầm số tiền", DateTime.UtcNow);
        await context.SaveChangesAsync();

        context.PhieuChis.Add(NewPhieu(world, 450000m, world.SuCo));
        await context.SaveChangesAsync();

        var count = await context.PhieuChis.CountAsync(p => p.YeuCauSuCoId == world.SuCo.Id);
        Assert.Equal(2, count);
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task ReportIndex_OnChiNhanhAndNgayChi_Exists()
    {
        await using var context = fixture.CreateDbContext();
        var indexDef = await context.Database.SqlQuery<string>(
            $"""SELECT indexdef AS "Value" FROM pg_indexes WHERE tablename = 'phieu_chi' AND indexname = 'IX_phieu_chi_ChiNhanhId_NgayChi'""")
            .SingleOrDefaultAsync();

        Assert.NotNull(indexDef);
        Assert.Contains("(\"ChiNhanhId\", \"NgayChi\")", indexDef);
    }

    private sealed record World(ChiNhanh Branch, PhongTro Room, NguoiDung User, YeuCauSuCo SuCo);

    private static async Task<World> SeedAsync(ApplicationDbContext context)
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        var branch = new ChiNhanh
        {
            MaChiNhanh = TestCodes.MaChiNhanh("PC"), TenChiNhanh = "Chi " + s,
            DiaChi = "A", MoTa = "A", SoDienThoai = "0900000002"
        };
        var room = new PhongTro
        {
            ChiNhanh = branch, SoPhong = "PC" + s, GiaThue = 1000000m, DienTich = 20, MoTa = "Test",
            TrangThai = TrangThaiPhong.Trong
        };
        var user = new NguoiDung { TenDangNhap = "pc_" + s, MatKhauHash = "test", Role = Role.Admin };
        var tenant = new NguoiThue { HoVaTen = "Khach " + s, SoDienThoai = "0911111111", CCCD = "PC" + s, Email = $"pc{s}@t.vn" };
        var suCo = new YeuCauSuCo
        {
            PhongTro = room, NguoiThue = tenant, TieuDe = "Hỏng vòi nước", MoTa = "Rò nước",
            TrangThai = TrangThaiSuCo.DaHoanThanh, ChiPhiSuaChua = 500000m
        };
        context.AddRange(branch, room, user, tenant, suCo);
        await context.SaveChangesAsync();
        return new World(branch, room, user, suCo);
    }

    private static PhieuChi NewPhieu(World world, decimal soTien, YeuCauSuCo? suCo) => new()
    {
        MaPhieu = "PC-TEST-2611-001",
        ChiNhanhId = world.Branch.ChiNhanhId,
        DanhMuc = DanhMucChiPhi.SuaChuaBaoTri,
        SoTien = soTien,
        NgayChi = DateTime.UtcNow,
        NoiDung = "Sửa chữa: Hỏng vòi nước",
        HinhThucChi = HinhThucChi.ChuyenKhoan,
        YeuCauSuCoId = suCo?.Id,
        NguoiTaoId = world.User.NguoiDungId,
        NgayTao = DateTime.UtcNow
    };
}
