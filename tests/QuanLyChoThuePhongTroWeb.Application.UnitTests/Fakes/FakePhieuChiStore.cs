using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;

namespace QuanLyChoThuePhongTroWeb.Application.UnitTests.Fakes
{
    // Lưu phiếu trong bộ nhớ. GetForUpdateAsync trả chính đối tượng trong danh sách (giống EF theo dõi thay đổi).
    public class FakePhieuChiStore : IPhieuChiStore
    {
        private int _nextId = 1;

        public Dictionary<int, PhieuChiChiNhanhInfo> ChiNhanhs { get; } = new();
        public Dictionary<int, PhieuChiPhongInfo> Phongs { get; } = new();
        public Dictionary<int, PhieuChiSuCoInfo> SuCos { get; } = new();
        public List<PhieuChi> Phieus { get; } = new();
        public HashSet<string> MaDaCo { get; } = new();
        public int? CountOverride { get; set; }

        // Ghi lại tham số store nhận để kiểm service truyền đúng phạm vi và bộ lọc.
        public IReadOnlyCollection<int>? LastAllowedBranchIds { get; private set; }
        public PhieuChiLoc? LastLoc { get; private set; }
        public int? LastGoiYChiNhanhId { get; private set; }
        public bool ReadCalled { get; private set; }

        public List<PhieuChiRowDto> Rows { get; } = new();
        public PhieuChiChiTietDto? ChiTiet { get; set; }
        public List<GoiYSuCoDto> GoiYs { get; } = new();

        public Task<PhieuChiChiNhanhInfo?> GetChiNhanhAsync(int chiNhanhId, CancellationToken ct = default) =>
            Task.FromResult(ChiNhanhs.TryGetValue(chiNhanhId, out var c) ? c : null);

        public Task<PhieuChiPhongInfo?> GetPhongAsync(int phongTroId, CancellationToken ct = default) =>
            Task.FromResult(Phongs.TryGetValue(phongTroId, out var p) ? p : null);

        public Task<PhieuChiSuCoInfo?> GetSuCoAsync(int yeuCauSuCoId, CancellationToken ct = default) =>
            Task.FromResult(SuCos.TryGetValue(yeuCauSuCoId, out var s) ? s : null);

        public Task<bool> SuCoDaCoPhieuAsync(int yeuCauSuCoId, CancellationToken ct = default) =>
            Task.FromResult(Phieus.Any(p => p.YeuCauSuCoId == yeuCauSuCoId && !p.IsDeleted));

        public Task<int> CountMaPhieuWithPrefixAsync(string prefix, CancellationToken ct = default) =>
            Task.FromResult(CountOverride ?? Phieus.Count(p => p.MaPhieu.StartsWith(prefix, StringComparison.Ordinal)));

        public Task<bool> ExistsMaPhieuAsync(string maPhieu, CancellationToken ct = default) =>
            Task.FromResult(MaDaCo.Contains(maPhieu) || Phieus.Any(p => p.MaPhieu == maPhieu));

        public Task<PhieuChi?> GetForUpdateAsync(int phieuChiId, CancellationToken ct = default) =>
            Task.FromResult(Phieus.FirstOrDefault(p => p.PhieuChiId == phieuChiId));

        public void Add(PhieuChi phieuChi)
        {
            phieuChi.PhieuChiId = _nextId++;
            Phieus.Add(phieuChi);
        }

        public Task<DataTableResponse<PhieuChiRowDto>> GetDanhSachAsync(
            DataTableRequest request, PhieuChiLoc loc, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default)
        {
            ReadCalled = true;
            LastLoc = loc;
            LastAllowedBranchIds = allowedBranchIds;
            return Task.FromResult(new DataTableResponse<PhieuChiRowDto>
            {
                draw = request.Draw,
                recordsTotal = Rows.Count,
                recordsFiltered = Rows.Count,
                data = Rows
            });
        }

        public Task<PhieuChiTongDto> GetTongAsync(PhieuChiLoc loc, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default)
        {
            ReadCalled = true;
            LastLoc = loc;
            LastAllowedBranchIds = allowedBranchIds;
            return Task.FromResult(new PhieuChiTongDto { TongTien = Rows.Where(r => !r.IsDeleted).Sum(r => r.SoTien), SoPhieu = Rows.Count(r => !r.IsDeleted) });
        }

        public Task<PhieuChiChiTietDto?> GetChiTietAsync(int phieuChiId, CancellationToken ct = default) =>
            Task.FromResult(ChiTiet?.PhieuChiId == phieuChiId ? ChiTiet : null);

        public Task<IReadOnlyList<GoiYSuCoDto>> GetGoiYSuCoAsync(
            int chiNhanhId, IReadOnlyCollection<int>? allowedBranchIds, CancellationToken ct = default)
        {
            ReadCalled = true;
            LastGoiYChiNhanhId = chiNhanhId;
            LastAllowedBranchIds = allowedBranchIds;
            return Task.FromResult<IReadOnlyList<GoiYSuCoDto>>(GoiYs);
        }
    }
}
