using System.Collections.Generic;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.Features.BaoCaos.DTOs
{
    public sealed class BaoCaoLoiNhuanDto
    {
        public BaoCaoPhamViDto PhamVi { get; init; } = new();
        public decimal ThucThu { get; init; }
        public decimal ChiPhi { get; init; }
        public decimal LoiNhuan => ThucThu - ChiPhi;
        public decimal? TySuat => ThucThu == 0 ? null : decimal.Round(LoiNhuan * 100 / ThucThu, 1);
        public IReadOnlyList<BaoCaoLoiNhuanDongDto> TheoKy { get; init; } = new List<BaoCaoLoiNhuanDongDto>();
        public IReadOnlyList<BaoCaoLoiNhuanDanhMucDto> TheoDanhMuc { get; init; } = new List<BaoCaoLoiNhuanDanhMucDto>();
        public IReadOnlyList<BaoCaoLoiNhuanDongDto> TheoChiNhanh { get; init; } = new List<BaoCaoLoiNhuanDongDto>();
    }

    public sealed record BaoCaoLoiNhuanDongDto(string Nhan, decimal ThucThu, decimal ChiPhi)
    {
        public decimal LoiNhuan => ThucThu - ChiPhi;
    }

    public sealed record BaoCaoLoiNhuanDanhMucDto(DanhMucChiPhi DanhMuc, string TenDanhMuc, int SoPhieu, decimal SoTien, decimal TyLe);
}
