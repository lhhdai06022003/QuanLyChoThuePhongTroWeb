using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Features.DienNuocs.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;

namespace QuanLyChoThuePhongTroWeb.Application.UnitTests.Fakes
{
    public class FakeDienNuocStore : IDienNuocStore
    {
        public Dictionary<int, int> RoomBranches { get; set; } = new() { { 101, 1 } };
        public Dictionary<int, string> RoomNames { get; set; } = new() { { 101, "101" } };
        public List<int> LockedRooms { get; } = new();
        public List<int> ReviewInvoiceRooms { get; } = new();
        public List<int> LaterPeriodLockedRooms { get; } = new();
        public List<DichVuDienNuocCuaPhong> SavedRecords { get; } = new();

        public List<HopDong> ActiveContracts { get; set; } = new();
        public Dictionary<int, DichVuDienNuocCuaPhong> CurrentMonthRecords { get; set; } = new();

        public Task<IReadOnlyList<HopDong>> GetActiveContractsInBranchAsync(int chiNhanhId, DateTime startOfMonth, DateTime endOfMonth, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<HopDong>>(ActiveContracts);

        public Task<IReadOnlyDictionary<int, DichVuDienNuocCuaPhong>> GetCurrentMonthRecordsAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<int, DichVuDienNuocCuaPhong>>(CurrentMonthRecords);

        public Dictionary<int, DichVuDienNuocCuaPhong> PreviousMonthRecords { get; } = new();
        public HashSet<(int RoomId, int Thang, int Nam)> ContractMonths { get; } = new();

        public Task<IReadOnlyDictionary<int, DichVuDienNuocCuaPhong>> GetPreviousMonthRecordsAsync(IReadOnlyList<int> roomIds, int prevThang, int prevNam, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<int, DichVuDienNuocCuaPhong>>(PreviousMonthRecords);

        public Task<ISet<int>> GetRoomIdsWithReviewInvoiceAsync(IReadOnlyList<int> phongTroIds, int thang, int nam, CancellationToken cancellationToken = default)
            => Task.FromResult<ISet<int>>(new HashSet<int>(ReviewInvoiceRooms));

        public Task<ISet<int>> GetLockedRoomIdsAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default)
            => Task.FromResult<ISet<int>>(new HashSet<int>(LockedRooms));

        public Task<ISet<int>> GetRoomIdsLockedByLaterPeriodAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default)
            => Task.FromResult<ISet<int>>(new HashSet<int>(LaterPeriodLockedRooms));

        // Phòng có kỳ trước kỳ đang xem; phòng có bản ghi tháng trước cũng tính là có kỳ trước.
        public HashSet<int> RoomsWithEarlierPeriod { get; } = new();

        public Task<ISet<int>> GetRoomIdsWithEarlierPeriodAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default)
            => Task.FromResult<ISet<int>>(roomIds.Where(id => RoomsWithEarlierPeriod.Contains(id) || PreviousMonthRecords.ContainsKey(id)).ToHashSet());

        public Task<ISet<int>> GetRoomIdsWithContractInMonthAsync(IReadOnlyList<int> roomIds, int thang, int nam, CancellationToken cancellationToken = default)
        {
            var set = new HashSet<int>();
            foreach (var id in roomIds)
            {
                if (ContractMonths.Contains((id, thang, nam))) set.Add(id);
            }
            return Task.FromResult<ISet<int>>(set);
        }

        public Task<(decimal ChiSoDienMoi, decimal ChiSoNuocMoi)> GetNearestPreviousReadingAsync(int phongTroId, int thang, int nam, CancellationToken cancellationToken = default)
            => Task.FromResult((0m, 0m));

        public Task<decimal> GetServicePriceAsync(string serviceKeyword, int chiNhanhId, CancellationToken cancellationToken = default)
            => Task.FromResult(3500m);

        public Task<IReadOnlyDictionary<int, string>> GetRoomNumbersAsync(IReadOnlyList<int> roomIds, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<int, string>>(RoomNames);

        public Task<IReadOnlyDictionary<int, int>> GetRoomBranchIdsAsync(IReadOnlyList<int> roomIds, CancellationToken cancellationToken = default)
        {
            var dict = new Dictionary<int, int>();
            foreach (var id in roomIds)
            {
                if (RoomBranches.TryGetValue(id, out var branchId))
                {
                    dict[id] = branchId;
                }
            }
            return Task.FromResult<IReadOnlyDictionary<int, int>>(dict);
        }

        public void UpdateRecord(DichVuDienNuocCuaPhong record)
        {
            SavedRecords.Add(record);
        }

        public Task AddRecordAsync(DichVuDienNuocCuaPhong record, CancellationToken cancellationToken = default)
        {
            SavedRecords.Add(record);
            return Task.CompletedTask;
        }
    }
}
