using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Features.PhongTros.DTOs;

namespace QuanLyChoThuePhongTroWeb.Areas.QuanLyNhaTro.ViewModels;

public sealed record PhieuChiPageModel(
    IReadOnlyList<SelectOptionDto> ChiNhanhs,
    IReadOnlyList<PhongTroListItemDto> Phongs);

public sealed class PhieuChiFormModel
{
    public int ChiNhanhId { get; set; }
    public int? PhongTroId { get; set; }
    public int DanhMuc { get; set; }
    public decimal SoTien { get; set; }
    public string? NgayChi { get; set; }
    public string? NoiDung { get; set; }
    public int HinhThucChi { get; set; }
    public int? YeuCauSuCoId { get; set; }
    public string? LyDoSua { get; set; }
    public IFormFile? AnhChungTu { get; set; }
}
