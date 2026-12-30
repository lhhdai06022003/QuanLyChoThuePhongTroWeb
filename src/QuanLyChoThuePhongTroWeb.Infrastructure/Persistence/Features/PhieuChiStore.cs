using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Features
{
    public class PhieuChiStore : IPhieuChiStore
    {
        private readonly ApplicationDbContext _db;

        public PhieuChiStore(ApplicationDbContext db) => _db = db;

        public Task<PhieuChiChiNhanhInfo?> GetChiNhanhAsync(int id, CancellationToken ct = default) =>
            _db.ChiNhanhs.AsNoTracking()
                .Where(x => x.ChiNhanhId == id && !x.IsDeleted)
                .Select(x => new PhieuChiChiNhanhInfo(x.ChiNhanhId, x.MaChiNhanh))
                .FirstOrDefaultAsync(ct);

        public Task<PhieuChiPhongInfo?> GetPhongAsync(int id, CancellationToken ct = default) =>
            _db.PhongTros.AsNoTracking()
                .Where(x => x.PhongTroId == id && !x.IsDeleted && !x.ChiNhanh.IsDeleted)
                .Select(x => new PhieuChiPhongInfo(x.PhongTroId, x.ChiNhanhId))
                .FirstOrDefaultAsync(ct);

        public Task<PhieuChiSuCoInfo?> GetSuCoAsync(int id, CancellationToken ct = default) =>
            _db.YeuCauSuCos.AsNoTracking()
                .Where(x => x.Id == id && !x.IsDeleted && !x.PhongTro.IsDeleted && !x.PhongTro.ChiNhanh.IsDeleted)
                .Select(x => new PhieuChiSuCoInfo(x.Id, x.PhongTroId, x.PhongTro.ChiNhanhId, x.TrangThai))
                .FirstOrDefaultAsync(ct);

        public Task<bool> SuCoDaCoPhieuAsync(int id, CancellationToken ct = default) =>
            _db.PhieuChis.AnyAsync(x => x.YeuCauSuCoId == id && !x.IsDeleted, ct);

        public Task<int> CountMaPhieuWithPrefixAsync(string prefix, CancellationToken ct = default) =>
            _db.PhieuChis.CountAsync(x => x.MaPhieu.StartsWith(prefix), ct);

        public Task<bool> ExistsMaPhieuAsync(string maPhieu, CancellationToken ct = default) =>
            _db.PhieuChis.AnyAsync(x => x.MaPhieu == maPhieu, ct);

        public Task<PhieuChi?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
            _db.PhieuChis.FirstOrDefaultAsync(x => x.PhieuChiId == id, ct);

        public void Add(PhieuChi phieuChi) => _db.PhieuChis.Add(phieuChi);

        public async Task<DataTableResponse<PhieuChiRowDto>> GetDanhSachAsync(
            DataTableRequest request, PhieuChiLoc loc, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default)
        {
            var query = Loc(loc, allowedBranchIds);
            var search = request.SearchValue?.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(search))
                query = query.Where(x => x.MaPhieu.ToLower().Contains(search) || x.NoiDung.ToLower().Contains(search));

            var count = await query.CountAsync(ct);
            var direction = request.SortDirection;
        var ordered = request.SortColumnName switch
        {
            "maPhieu" => query.OrderByDirection(x => x.MaPhieu, direction),
            "ngayChiUtc" => query.OrderByDirection(x => x.NgayChi, direction),
            "tenChiNhanh" => query.OrderByDirection(x => x.ChiNhanh.TenChiNhanh, direction),
            "danhMucText" => query.OrderByDirection(x => x.DanhMuc, direction),
            "noiDung" => query.OrderByDirection(x => x.NoiDung, direction),
            "soTien" => query.OrderByDirection(x => x.SoTien, direction),
            "hinhThucChiText" => query.OrderByDirection(x => x.HinhThucChi, direction),
            "nguoiTao" => query.OrderByDirection(x => x.NguoiTao.TenDangNhap, direction),
            _ => query.OrderByDescending(x => x.NgayChi)
        };
        var rows = await ordered.ThenByDescending(x => x.PhieuChiId)
                .Skip(Math.Max(0, request.Start))
                .Take(request.Length > 0 ? Math.Min(request.Length, 500) : 20)
                .Select(x => new PhieuChiRowDto
                {
                    PhieuChiId = x.PhieuChiId,
                    MaPhieu = x.MaPhieu,
                    NgayChiUtc = x.NgayChi,
                    ChiNhanhId = x.ChiNhanhId,
                    TenChiNhanh = x.ChiNhanh.TenChiNhanh,
                    PhongTroId = x.PhongTroId,
                    SoPhong = x.PhongTro != null ? x.PhongTro.SoPhong : null,
                    DanhMuc = (int)x.DanhMuc,
                    NoiDung = x.NoiDung,
                    SoTien = x.SoTien,
                    HinhThucChi = (int)x.HinhThucChi,
                    NguoiTao = x.NguoiTao.TenDangNhap,
                    AnhChungTuUrl = x.AnhChungTuUrl,
                    YeuCauSuCoId = x.YeuCauSuCoId,
                    IsDeleted = x.IsDeleted,
                    LyDoHuy = x.LyDoHuy,
                    NgayHuyUtc = x.NgayHuy
                }).ToListAsync(ct);

            return new DataTableResponse<PhieuChiRowDto>
            {
                draw = request.Draw, recordsTotal = count, recordsFiltered = count, data = rows
            };
        }

        public async Task<PhieuChiTongDto> GetTongAsync(
            PhieuChiLoc loc, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default)
        {
            var query = Loc(loc, allowedBranchIds).Where(x => !x.IsDeleted);
            var result = await query.GroupBy(x => 1)
                .Select(g => new PhieuChiTongDto { TongTien = g.Sum(x => x.SoTien), SoPhieu = g.Count() })
                .FirstOrDefaultAsync(ct);
            return result ?? new PhieuChiTongDto();
        }

        public Task<PhieuChiChiTietDto?> GetChiTietAsync(int id, CancellationToken ct = default) =>
            _db.PhieuChis.AsNoTracking().Where(x => x.PhieuChiId == id)
                .Select(x => new PhieuChiChiTietDto
                {
                    PhieuChiId = x.PhieuChiId, MaPhieu = x.MaPhieu, NgayChiUtc = x.NgayChi,
                    ChiNhanhId = x.ChiNhanhId, TenChiNhanh = x.ChiNhanh.TenChiNhanh,
                    PhongTroId = x.PhongTroId, SoPhong = x.PhongTro != null ? x.PhongTro.SoPhong : null,
                    DanhMuc = (int)x.DanhMuc, NoiDung = x.NoiDung, SoTien = x.SoTien,
                    HinhThucChi = (int)x.HinhThucChi, NguoiTao = x.NguoiTao.TenDangNhap,
                    AnhChungTuUrl = x.AnhChungTuUrl, YeuCauSuCoId = x.YeuCauSuCoId,
                    IsDeleted = x.IsDeleted, LyDoHuy = x.LyDoHuy, NgayHuyUtc = x.NgayHuy,
                    NguoiSua = x.NguoiSua != null ? x.NguoiSua.TenDangNhap : null,
                    NgaySuaUtc = x.NgaySua, LyDoSua = x.LyDoSua
                }).FirstOrDefaultAsync(ct);

        public async Task<IReadOnlyList<GoiYSuCoDto>> GetGoiYSuCoAsync(
            int chiNhanhId, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default)
        {
            var query = _db.YeuCauSuCos.AsNoTracking().Where(x =>
                !x.IsDeleted && !x.PhongTro.IsDeleted && !x.PhongTro.ChiNhanh.IsDeleted &&
                x.TrangThai == TrangThaiSuCo.DaHoanThanh && x.ChiPhiSuaChua > 0 &&
                !_db.PhieuChis.Any(p => p.YeuCauSuCoId == x.Id && !p.IsDeleted));
            if (chiNhanhId > 0)
                query = query.Where(x => x.PhongTro.ChiNhanhId == chiNhanhId);
            if (allowedBranchIds != null)
                query = query.Where(x => allowedBranchIds.Contains(x.PhongTro.ChiNhanhId));

            return await query.OrderByDescending(x => x.NgayXuLy)
                .Select(x => new GoiYSuCoDto
                {
                    YeuCauSuCoId = x.Id, ChiNhanhId = x.PhongTro.ChiNhanhId,
                    TenChiNhanh = x.PhongTro.ChiNhanh.TenChiNhanh,
                    PhongTroId = x.PhongTroId, SoPhong = x.PhongTro.SoPhong,
                    TieuDe = x.TieuDe, NgayXuLyUtc = x.NgayXuLy,
                    ChiPhiSuaChua = x.ChiPhiSuaChua, KhachTraQuaHoaDon = x.CongVaoHoaDon
                }).ToListAsync(ct);
        }

        private IQueryable<PhieuChi> Loc(PhieuChiLoc loc, IReadOnlyCollection<int>? allowedBranchIds)
        {
            var query = _db.PhieuChis.AsNoTracking().Where(x => x.NgayChi >= loc.TuUtc && x.NgayChi < loc.DenUtc);
            if (allowedBranchIds != null)
                query = query.Where(x => allowedBranchIds.Contains(x.ChiNhanhId));
            if (loc.ChiNhanhId > 0)
                query = query.Where(x => x.ChiNhanhId == loc.ChiNhanhId);
            if (loc.DanhMuc.HasValue)
                query = query.Where(x => x.DanhMuc == loc.DanhMuc.Value);
            if (!loc.HienPhieuHuy)
                query = query.Where(x => !x.IsDeleted);
            if (!string.IsNullOrWhiteSpace(loc.TuKhoa))
            {
                var search = loc.TuKhoa.ToLowerInvariant();
                query = query.Where(x => x.MaPhieu.ToLower().Contains(search) || x.NoiDung.ToLower().Contains(search));
            }
            return query;
        }
    }
}
