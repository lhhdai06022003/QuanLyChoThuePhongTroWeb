using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests;

[Collection(WebTestCollection.Name)]
public sealed class PhieuChiTests(CustomWebApplicationFactory factory)
{
    private const string Page = "/QuanLyNhaTro/PhieuChi";

    [Fact]
    public async Task NhanVien_KhongDuocTaoPhieuChiOChiNhanhKhac()
    {
        var world = await BranchScopeKit.SeedAsync(factory);
        var (client, token) = await BranchScopeKit.LoginAsync(factory, world.Staff, Page);
        var form = new Dictionary<string, string>
        {
            ["ChiNhanhId"] = world.BranchB.ToString(CultureInfo.InvariantCulture),
            ["DanhMuc"] = "0", ["SoTien"] = "100000", ["NgayChi"] = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-ddTHH:mm"),
            ["NoiDung"] = "Tiền điện", ["HinhThucChi"] = "1"
        };
        var response = await BranchScopeKit.PostFormAsync(client, token, Page + "/Tao", form);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TaoPhieuChi_ThieuAntiforgery_BiChan()
    {
        var world = await BranchScopeKit.SeedAsync(factory);
        var (client, _) = await BranchScopeKit.LoginAsync(factory, world.Staff, Page);
        var response = await client.PostAsync(Page + "/Tao", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ChiNhanhId"] = world.BranchA.ToString(CultureInfo.InvariantCulture), ["SoTien"] = "100000"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task NhanVien_KhongDuocHuyPhieuChiThangDaKhoa()
    {
        var world = await BranchScopeKit.SeedAsync(factory);
        int id;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var staffId = await db.NguoiDungs.Where(x => x.TenDangNhap == world.Staff).Select(x => x.NguoiDungId).SingleAsync();
            var oldVn = new DateTime(DateTime.UtcNow.AddHours(7).Year, DateTime.UtcNow.AddHours(7).Month, 1).AddMonths(-2);
            var phieu = new PhieuChi
            {
                MaPhieu = $"PC-OLD-{Guid.NewGuid():N}"[..20], ChiNhanhId = world.BranchA,
                DanhMuc = DanhMucChiPhi.DienNuoc, SoTien = 100_000m,
                NgayChi = DateTime.SpecifyKind(oldVn.AddHours(-7), DateTimeKind.Utc),
                NoiDung = "Chi phí tháng cũ", HinhThucChi = HinhThucChi.TienMat,
                NguoiTaoId = staffId, NgayTao = DateTime.UtcNow
            };
            db.PhieuChis.Add(phieu);
            await db.SaveChangesAsync();
            id = phieu.PhieuChiId;
        }
        var (client, token) = await BranchScopeKit.LoginAsync(factory, world.Staff, Page);
        var response = await BranchScopeKit.PostFormAsync(client, token, Page + "/Huy/" + id,
            new Dictionary<string, string> { ["lyDoHuy"] = "Ghi nhầm" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("đã khóa sổ", await response.Content.ReadAsStringAsync());
    }
}
