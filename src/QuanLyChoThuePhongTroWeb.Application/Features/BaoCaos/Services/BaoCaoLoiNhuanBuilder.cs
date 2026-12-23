using System.Collections.Generic;
using System.Linq;
using QuanLyChoThuePhongTroWeb.Application.Features.BaoCaos.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.BaoCaos.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Services;

namespace QuanLyChoThuePhongTroWeb.Application.Features.BaoCaos.Services
{
    public static class BaoCaoLoiNhuanBuilder
    {
        public static BaoCaoLoiNhuanDto Build(
            BaoCaoPhamViDto phamVi,
            IReadOnlyList<BaoCaoKy> kys,
            bool coBangChiNhanh,
            IReadOnlyList<BaoCaoLoiNhuanThuRow> thu,
            IReadOnlyList<BaoCaoLoiNhuanChiRow> chi)
        {
            var tongThu = thu.Sum(x => x.SoTien);
            var tongChi = chi.Sum(x => x.SoTien);
            var theoKy = kys.Select(ky => new BaoCaoLoiNhuanDongDto(
                ky.Text,
                thu.Where(x => x.Nam == ky.Nam && x.Thang == ky.Thang).Sum(x => x.SoTien),
                chi.Where(x => x.Nam == ky.Nam && x.Thang == ky.Thang).Sum(x => x.SoTien))).ToList();

            var theoDanhMuc = chi.GroupBy(x => x.DanhMuc)
                .Select(g => new BaoCaoLoiNhuanDanhMucDto(
                    g.Key, PhieuChiNhan.Text(g.Key), g.Sum(x => x.SoPhieu), g.Sum(x => x.SoTien),
                    tongChi == 0 ? 0 : decimal.Round(g.Sum(x => x.SoTien) * 100 / tongChi, 1)))
                .OrderByDescending(x => x.SoTien).ToList();

            var theoChiNhanh = new List<BaoCaoLoiNhuanDongDto>();
            if (coBangChiNhanh)
            {
                var branches = thu.Select(x => (x.ChiNhanhId, x.TenChiNhanh))
                    .Concat(chi.Select(x => (x.ChiNhanhId, x.TenChiNhanh)))
                    .Distinct().OrderBy(x => x.TenChiNhanh);
                foreach (var branch in branches)
                {
                    theoChiNhanh.Add(new BaoCaoLoiNhuanDongDto(branch.TenChiNhanh,
                        thu.Where(x => x.ChiNhanhId == branch.ChiNhanhId).Sum(x => x.SoTien),
                        chi.Where(x => x.ChiNhanhId == branch.ChiNhanhId).Sum(x => x.SoTien)));
                }
            }

            return new BaoCaoLoiNhuanDto
            {
                PhamVi = phamVi,
                ThucThu = tongThu,
                ChiPhi = tongChi,
                TheoKy = theoKy,
                TheoDanhMuc = theoDanhMuc,
                TheoChiNhanh = theoChiNhanh
            };
        }
    }
}
