using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using QuanLyChoThuePhongTroWeb.Infrastructure.Persistence;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests;

[Collection(WebTestCollection.Name)]
public class DataTableOrderingTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task HoaDon_SapXepSoTienTruocKhiPhanTrang()
    {
        var world = await BranchScopeKit.SeedAsync(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var totals = new[] { 900_000m, 2_000_000m, 100_000m };
            db.HoaDons.AddRange(totals.Select((total, index) => new HoaDon
            {
                HopDongId = world.ContractA,
                MaHoaDon = $"HD-{suffix}-{index}",
                Nam = 2033,
                Thang = index + 1,
                TongTien = total,
                TrangThaiPhatHanh = TrangThaiPhatHanhHoaDon.DaGui,
                TrangThaiHoaDon = TrangThaiHoaDon.ChuaThanhToan
            }));
            await db.SaveChangesAsync();
        }

        var (client, token) = await BranchScopeKit.LoginAsync(factory, world.Admin);
        using var admin = client;
        var form = new Dictionary<string, string>
        {
            ["draw"] = "1",
            ["start"] = "1",
            ["length"] = "1",
            ["chiNhanhId"] = world.BranchA.ToString(),
            ["order[0][column]"] = "4",
            ["order[0][dir]"] = "asc",
            ["columns[4][data]"] = "tongTien"
        };
        Assert.Equal(900_000m, await TongTienDauTrangAsync());

        form["start"] = "0";
        Assert.Equal(100_000m, await TongTienDauTrangAsync());

        form["order[0][dir]"] = "desc";
        Assert.Equal(2_000_000m, await TongTienDauTrangAsync());

        async Task<decimal> TongTienDauTrangAsync()
        {
            using var response = await BranchScopeKit.PostFormAsync(admin, token, "/HoaDon/GetList", form);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var row = Assert.Single(json.RootElement.GetProperty("data").EnumerateArray());
            return row.GetProperty("tongTien").GetDecimal();
        }
    }
}
