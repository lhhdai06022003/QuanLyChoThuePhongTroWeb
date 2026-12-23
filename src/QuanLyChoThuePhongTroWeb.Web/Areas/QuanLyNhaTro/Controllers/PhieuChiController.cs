using Microsoft.AspNetCore.Mvc;
using QuanLyChoThuePhongTroWeb.Application.Common.Files;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Services;
using QuanLyChoThuePhongTroWeb.Application.Features.PhongTros.Services;
using QuanLyChoThuePhongTroWeb.Areas.QuanLyNhaTro.ViewModels;
using QuanLyChoThuePhongTroWeb.Web.Helpers;

namespace QuanLyChoThuePhongTroWeb.Areas.QuanLyNhaTro.Controllers;

public sealed class PhieuChiController(IPhieuChiService phieuChi, IPhongTroService phongTro) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var chiNhanhs = await phongTro.GetDanhSachChiNhanhDropdownAsync(CurrentActorId);
        var phongs = await phongTro.GetDanhSachPhongTroAsync(CurrentActorId);
        return View(new PhieuChiPageModel(chiNhanhs, phongs));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DuLieu([FromForm] PhieuChiLocReq loc, CancellationToken ct)
    {
        var form = Request.Form;
        var request = new DataTableRequest
        {
            Draw = int.TryParse(form["draw"], out var draw) ? draw : 1,
            Start = int.TryParse(form["start"], out var start) ? start : 0,
            Length = int.TryParse(form["length"], out var length) ? length : 10,
            SearchValue = form["search[value]"]
        };
        var result = await phieuChi.GetDanhSachAsync(CurrentActorId, request, loc, ct);
        return result.Success ? Ok(result.Data) : this.ToErrorResult(result);
    }

    [HttpGet]
    public async Task<IActionResult> Tong([FromQuery] PhieuChiLocReq loc, CancellationToken ct)
    {
        var result = await phieuChi.GetTongAsync(CurrentActorId, loc, ct);
        return result.Success ? Ok(result.Data) : this.ToErrorResult(result);
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(int id, CancellationToken ct)
    {
        var result = await phieuChi.GetChiTietAsync(CurrentActorId, id, ct);
        return result.Success ? Ok(result.Data) : this.ToErrorResult(result);
    }

    [HttpGet]
    public async Task<IActionResult> GoiYSuCo(int chiNhanhId, CancellationToken ct)
    {
        var result = await phieuChi.GetGoiYSuCoAsync(CurrentActorId, chiNhanhId, ct);
        return result.Success ? Ok(result.Data) : this.ToErrorResult(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> Tao([FromForm] PhieuChiFormModel form, CancellationToken ct) => Luu(form, null, ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> Sua(int id, [FromForm] PhieuChiFormModel form, CancellationToken ct) => Luu(form, id, ct);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Huy(int id, [FromForm] string? lyDoHuy, CancellationToken ct)
    {
        var result = await phieuChi.HuyAsync(CurrentActorId, id, lyDoHuy, ct);
        return result.Success ? Ok(new { message = result.Message }) : this.ToErrorResult(result);
    }

    private async Task<IActionResult> Luu(PhieuChiFormModel form, int? id, CancellationToken ct)
    {
        if (!VietnamTime.TryParseToUtc(form.NgayChi, out var ngayChiUtc))
            return BadRequest(new { message = "Nhập ngày chi theo giờ Việt Nam." });

        var request = new PhieuChiReq
        {
            ChiNhanhId = form.ChiNhanhId, PhongTroId = form.PhongTroId,
            DanhMuc = form.DanhMuc, SoTien = form.SoTien, NgayChiUtc = ngayChiUtc,
            NoiDung = form.NoiDung, HinhThucChi = form.HinhThucChi,
            YeuCauSuCoId = id.HasValue ? null : form.YeuCauSuCoId
        };

        await using var stream = form.AnhChungTu?.OpenReadStream();
        UploadFile? anh = stream == null ? null : new UploadFile(
            stream, form.AnhChungTu!.FileName, form.AnhChungTu.ContentType, form.AnhChungTu.Length);

        if (id.HasValue)
        {
            var result = await phieuChi.SuaAsync(CurrentActorId, id.Value, request, form.LyDoSua, anh, ct);
            return result.Success ? Ok(new { message = result.Message }) : this.ToErrorResult(result);
        }
        else
        {
            var result = await phieuChi.TaoAsync(CurrentActorId, request, anh, ct);
            return result.Success ? Ok(new { message = result.Message, id = result.Data }) : this.ToErrorResult(result);
        }
    }
}
