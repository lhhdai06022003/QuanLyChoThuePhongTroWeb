using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Common.Enums;
using QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.Services;
using QuanLyChoThuePhongTroWeb.Application.UnitTests.Fakes;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Application.UnitTests
{
    public class UserSessionServiceTests
    {
        private const int ValidId = 1;
        private const int LockedId = 2;
        private const int DeletedId = 3;
        private const int RoleMismatchId = 4;
        private const int MissingId = 99;
        private const string Hash = "PBKDF2$hash-hien-tai";
        private static readonly string Stamp = SessionStamp.From(Hash);

        private readonly FakeUserSessionStore _store = new();
        private readonly UserSessionService _service;

        public UserSessionServiceTests()
        {
            _store.Snapshots[ValidId] = new UserSessionSnapshotDto { NguoiDungId = ValidId, Role = Role.Admin, IsActive = true, IsDeleted = false, MatKhauHash = Hash };
            _store.Snapshots[LockedId] = new UserSessionSnapshotDto { NguoiDungId = LockedId, Role = Role.NhanVien, IsActive = false, IsDeleted = false, MatKhauHash = Hash };
            _store.Snapshots[DeletedId] = new UserSessionSnapshotDto { NguoiDungId = DeletedId, Role = Role.NhanVien, IsActive = true, IsDeleted = true, MatKhauHash = Hash };
            _store.Snapshots[RoleMismatchId] = new UserSessionSnapshotDto { NguoiDungId = RoleMismatchId, Role = Role.KhachThue, IsActive = true, IsDeleted = false, MatKhauHash = Hash };

            _service = new UserSessionService(_store);
        }

        [Fact]
        public async Task ValidAccount_MatchingRole_ReturnsTrue()
        {
            var result = await _service.IsSessionValidAsync(ValidId, AppRole.Admin, Stamp);
            Assert.True(result);
        }

        [Fact]
        public async Task LockedAccount_ReturnsFalse()
        {
            var result = await _service.IsSessionValidAsync(LockedId, AppRole.NhanVien, Stamp);
            Assert.False(result);
        }

        [Fact]
        public async Task DeletedAccount_ReturnsFalse()
        {
            var result = await _service.IsSessionValidAsync(DeletedId, AppRole.NhanVien, Stamp);
            Assert.False(result);
        }

        [Fact]
        public async Task RoleMismatch_ReturnsFalse()
        {
            // Snapshot thật là KhachThue nhưng claim role đang mang là NhanVien -> lệch role, đổi role phải mất phiên.
            var result = await _service.IsSessionValidAsync(RoleMismatchId, AppRole.NhanVien, Stamp);
            Assert.False(result);
        }

        [Fact]
        public async Task NonExistentAccount_ReturnsFalse()
        {
            var result = await _service.IsSessionValidAsync(MissingId, AppRole.Admin, Stamp);
            Assert.False(result);
        }

        [Fact]
        public async Task GuestAccount_MatchingGuestRole_ReturnsTrue()
        {
            const int guestId = 5;
            _store.Snapshots[guestId] = new UserSessionSnapshotDto
            {
                NguoiDungId = guestId,
                Role = Role.KhachVangLai,
                IsActive = true,
                MatKhauHash = Hash
            };

            var result = await _service.IsSessionValidAsync(guestId, (AppRole)(int)Role.KhachVangLai, Stamp);

            Assert.True(result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task InvalidId_ReturnsFalse(int nguoiDungId)
        {
            var result = await _service.IsSessionValidAsync(nguoiDungId, AppRole.Admin, Stamp);
            Assert.False(result);
        }
        [Fact]
        public async Task StampMissing_ReturnsFalse()
        {
            // Cookie phát hành trước khi có dấu phiên: phải đăng nhập lại.
            var result = await _service.IsSessionValidAsync(ValidId, AppRole.Admin, null);
            Assert.False(result);
        }

        [Fact]
        public async Task PasswordChanged_OldStampRejected_NewStampAccepted()
        {
            _store.Snapshots[ValidId].MatKhauHash = "PBKDF2$hash-sau-khi-doi";

            Assert.False(await _service.IsSessionValidAsync(ValidId, AppRole.Admin, Stamp));

            var newStamp = await _service.GetCurrentStampAsync(ValidId);
            Assert.NotNull(newStamp);
            Assert.NotEqual(Stamp, newStamp);
            Assert.True(await _service.IsSessionValidAsync(ValidId, AppRole.Admin, newStamp));
        }

        [Fact]
        public async Task GetCurrentStamp_LockedOrMissingAccount_ReturnsNull()
        {
            Assert.Null(await _service.GetCurrentStampAsync(LockedId));
            Assert.Null(await _service.GetCurrentStampAsync(MissingId));
        }
    }
}
