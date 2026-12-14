using Microsoft.Extensions.Logging.Abstractions;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Common.Files;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Common.Security;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Services;
using QuanLyChoThuePhongTroWeb.Application.UnitTests.Fakes;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.UnitTests
{
    // Spec so-chi-phi §4, §5, §8. Giờ hiện tại: 13/12/2026 10:00 giờ VN; mốc khóa sổ nhân viên: 01/11/2026 00:00 giờ VN.
    public class PhieuChiServiceTests
    {
        private const int AdminId = 1;
        private const int StaffId = 10;
        private static readonly DateTime Now = new(2026, 12, 13, 3, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime MocKhoaSo = new(2026, 10, 31, 17, 0, 0, DateTimeKind.Utc);

        private readonly FakePhieuChiStore _store = new();
        private readonly FakeEmployeeAccessService _access = new();
        private readonly FakeProofStorage _storage = new();
        private IUnitOfWork _unitOfWork = new FakeUnitOfWork();

        public PhieuChiServiceTests()
        {
            _store.ChiNhanhs[1] = new PhieuChiChiNhanhInfo(1, "CN01");
            _store.ChiNhanhs[2] = new PhieuChiChiNhanhInfo(2, "CN02");
            _store.Phongs[10] = new PhieuChiPhongInfo(10, 1);
            _store.Phongs[20] = new PhieuChiPhongInfo(20, 2);
            _store.SuCos[100] = new PhieuChiSuCoInfo(100, 10, 1, TrangThaiSuCo.DaHoanThanh);
            _store.SuCos[101] = new PhieuChiSuCoInfo(101, 10, 1, TrangThaiSuCo.DangXuLy);

            foreach (var branch in new[] { 1, 2 })
            {
                _access.Permissions.Add((AdminId, branch, EmployeeActionCodes.ExpenseWrite));
            }

            _access.Permissions.Add((StaffId, 1, EmployeeActionCodes.ExpenseWrite));
            AsAdmin();
        }

        private PhieuChiService Service() =>
            new(_store, _unitOfWork, _access, _storage, new FixedTimeProvider(new DateTimeOffset(Now)), NullLogger<PhieuChiService>.Instance);

        private void AsAdmin() => _access.ScopeToReturn = new EmployeeAccessScope(AdminId, true);
        private void AsStaff() => _access.ScopeToReturn = new EmployeeAccessScope(StaffId, false, new[] { 1 });

        private static PhieuChiReq Req(
            DateTime? ngayChiUtc = null, decimal soTien = 500_000m, int chiNhanhId = 1, int? phongTroId = null,
            int? suCoId = null, string? noiDung = "Tiền điện tháng 11 - EVN", int danhMuc = (int)DanhMucChiPhi.DienNuoc,
            int hinhThuc = (int)HinhThucChi.ChuyenKhoan) => new()
        {
            ChiNhanhId = chiNhanhId,
            PhongTroId = phongTroId,
            DanhMuc = danhMuc,
            SoTien = soTien,
            NgayChiUtc = ngayChiUtc ?? Now.AddHours(-1),
            NoiDung = noiDung,
            HinhThucChi = hinhThuc,
            YeuCauSuCoId = suCoId
        };

        private static UploadFile Jpg(string name = "hoa-don.jpg") =>
            new(new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }), name, "image/jpeg", 12);

        private PhieuChi Seed(DateTime ngayChiUtc, int chiNhanhId = 1, string ma = "PC-CN01-2612-001", string? publicId = null, int? suCoId = null)
        {
            var phieu = new PhieuChi
            {
                MaPhieu = ma,
                ChiNhanhId = chiNhanhId,
                DanhMuc = DanhMucChiPhi.DienNuoc,
                SoTien = 300_000m,
                NgayChi = ngayChiUtc,
                NoiDung = "Cũ",
                HinhThucChi = HinhThucChi.TienMat,
                AnhChungTuUrl = publicId == null ? null : "https://x/" + publicId,
                AnhChungTuPublicId = publicId,
                YeuCauSuCoId = suCoId,
                NguoiTaoId = AdminId,
                NgayTao = ngayChiUtc
            };
            _store.Add(phieu);
            return phieu;
        }

        // ---------- Tạo ----------

        [Fact]
        public async Task Tao_Admin_HopLe_LuuPhieu_VaSinhMa()
        {
            var result = await Service().TaoAsync(AdminId, Req(phongTroId: 10), null);

            Assert.True(result.Success, result.Message);
            var phieu = Assert.Single(_store.Phieus);
            Assert.Equal(result.Data, phieu.PhieuChiId);
            Assert.Equal("PC-CN01-2612-001", phieu.MaPhieu);
            Assert.Equal(500_000m, phieu.SoTien);
            Assert.Equal(10, phieu.PhongTroId);
            Assert.Equal(AdminId, phieu.NguoiTaoId);
            Assert.Equal(Now, phieu.NgayTao);
            Assert.Equal("Tiền điện tháng 11 - EVN", phieu.NoiDung);
            Assert.Null(phieu.AnhChungTuPublicId);
        }

        [Fact]
        public async Task Tao_MaPhieu_TheoThangGioVietNam_CuaNgayChi()
        {
            // 30/11/2026 17:30 UTC = 01/12/2026 00:30 giờ VN: thuộc tháng 12.
            var result = await Service().TaoAsync(AdminId, Req(ngayChiUtc: new DateTime(2026, 11, 30, 17, 30, 0, DateTimeKind.Utc)), null);

            Assert.True(result.Success, result.Message);
            Assert.Equal("PC-CN01-2612-001", _store.Phieus.Single().MaPhieu);
        }

        [Fact]
        public async Task Tao_MaTrung_ThuSoKeTiep()
        {
            _store.CountOverride = 0;
            _store.MaDaCo.Add("PC-CN01-2612-001");

            var result = await Service().TaoAsync(AdminId, Req(), null);

            Assert.True(result.Success, result.Message);
            Assert.Equal("PC-CN01-2612-002", _store.Phieus.Single().MaPhieu);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1000)]
        [InlineData(1000.5)]
        public async Task Tao_SoTienKhongHopLe_BiTuChoi(double soTien)
        {
            var result = await Service().TaoAsync(AdminId, Req(soTien: (decimal)soTien), null);

            Assert.False(result.Success);
            Assert.Equal(ServiceErrorKind.Validation, result.ErrorKind);
            Assert.Empty(_store.Phieus);
        }

        [Fact]
        public async Task Tao_NgayChiSauHomNay_BiTuChoi()
        {
            // 13/12/2026 17:00 UTC = 14/12 00:00 giờ VN: ngày mai.
            var result = await Service().TaoAsync(AdminId, Req(ngayChiUtc: new DateTime(2026, 12, 13, 17, 0, 0, DateTimeKind.Utc)), null);

            Assert.False(result.Success);
            Assert.Contains("sau hôm nay", result.Message);
        }

        [Fact]
        public async Task Tao_NgayChiCuoiNgayHomNay_DuocPhep()
        {
            // 13/12/2026 16:59 UTC = 23:59 giờ VN cùng ngày.
            var result = await Service().TaoAsync(AdminId, Req(ngayChiUtc: new DateTime(2026, 12, 13, 16, 59, 0, DateTimeKind.Utc)), null);

            Assert.True(result.Success, result.Message);
        }

        [Fact]
        public async Task Tao_NgayChiKhongPhaiUtc_BiTuChoi()
        {
            var result = await Service().TaoAsync(AdminId, Req(ngayChiUtc: DateTime.SpecifyKind(Now.AddHours(-1), DateTimeKind.Unspecified)), null);

            Assert.False(result.Success);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public async Task Tao_ThieuNoiDung_BiTuChoi(string? noiDung)
        {
            var result = await Service().TaoAsync(AdminId, Req(noiDung: noiDung), null);

            Assert.False(result.Success);
        }

        [Fact]
        public async Task Tao_NoiDungQua500KyTu_BiTuChoi()
        {
            var result = await Service().TaoAsync(AdminId, Req(noiDung: new string('a', 501)), null);

            Assert.False(result.Success);
        }

        [Theory]
        [InlineData(7, 0)]
        [InlineData(0, 5)]
        public async Task Tao_DanhMucHoacHinhThucLa_BiTuChoi(int danhMuc, int hinhThuc)
        {
            var result = await Service().TaoAsync(AdminId, Req(danhMuc: danhMuc, hinhThuc: hinhThuc), null);

            Assert.False(result.Success);
        }

        [Fact]
        public async Task Tao_PhongKhacChiNhanh_BiTuChoi()
        {
            var result = await Service().TaoAsync(AdminId, Req(phongTroId: 20), null);

            Assert.False(result.Success);
            Assert.Contains("không thuộc chi nhánh", result.Message);
        }

        [Fact]
        public async Task Tao_PhongDaXoa_BiTuChoi()
        {
            var result = await Service().TaoAsync(AdminId, Req(phongTroId: 99), null);

            Assert.False(result.Success);
            Assert.Empty(_store.Phieus);
        }

        [Fact]
        public async Task Tao_ChiNhanhDaXoa_BiTuChoi()
        {
            _access.Permissions.Add((AdminId, 3, EmployeeActionCodes.ExpenseWrite));

            var result = await Service().TaoAsync(AdminId, Req(chiNhanhId: 3), null);

            Assert.False(result.Success);
            Assert.Empty(_store.Phieus);
        }

        [Fact]
        public async Task Tao_PhamViKhongXacDinh_Forbidden()
        {
            _access.ScopeToReturn = null;

            var result = await Service().TaoAsync(AdminId, Req(), null);

            Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
            Assert.Empty(_store.Phieus);
        }

        [Fact]
        public async Task Tao_NhanVien_ChiNhanhKhongPhanCong_Forbidden()
        {
            AsStaff();

            var result = await Service().TaoAsync(StaffId, Req(chiNhanhId: 2), null);

            Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
            Assert.Empty(_store.Phieus);
        }

        [Fact]
        public async Task Tao_NhanVien_KhongCoQuyenExpenseWrite_Forbidden()
        {
            AsStaff();
            _access.Permissions.Clear();

            var result = await Service().TaoAsync(StaffId, Req(), null);

            Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
        }

        [Fact]
        public async Task Tao_NhanVien_NgayChiTruocThangTruoc_KhoaSo_AdminThiDuoc()
        {
            AsStaff();
            var ngayCu = MocKhoaSo.AddSeconds(-1);

            var staff = await Service().TaoAsync(StaffId, Req(ngayChiUtc: ngayCu), null);
            Assert.False(staff.Success);
            Assert.Equal(PhieuChiService.DaKhoaSo, staff.Message);

            AsAdmin();
            var admin = await Service().TaoAsync(AdminId, Req(ngayChiUtc: ngayCu), null);
            Assert.True(admin.Success, admin.Message);
        }

        [Fact]
        public async Task Tao_NhanVien_DauThangTruoc_DuocPhep()
        {
            AsStaff();

            var result = await Service().TaoAsync(StaffId, Req(ngayChiUtc: MocKhoaSo), null);

            Assert.True(result.Success, result.Message);
            Assert.Equal("PC-CN01-2611-001", _store.Phieus.Single().MaPhieu);
        }

        [Fact]
        public async Task Tao_TuSuCo_HopLe_GanSuCo()
        {
            var result = await Service().TaoAsync(AdminId, Req(suCoId: 100, phongTroId: 10, danhMuc: (int)DanhMucChiPhi.SuaChuaBaoTri), null);

            Assert.True(result.Success, result.Message);
            Assert.Equal(100, _store.Phieus.Single().YeuCauSuCoId);
        }

        [Fact]
        public async Task Tao_SuCoDaCoPhieu_BiTuChoi_NhungPhieuDaHuyThiKhongTinh()
        {
            var cu = Seed(Now.AddDays(-1), suCoId: 100);

            var lan1 = await Service().TaoAsync(AdminId, Req(suCoId: 100), null);
            Assert.False(lan1.Success);
            Assert.Equal(PhieuChiService.SuCoDaCoPhieu, lan1.Message);

            cu.Huy(AdminId, "Ghi nhầm", Now);
            var lan2 = await Service().TaoAsync(AdminId, Req(suCoId: 100), null);
            Assert.True(lan2.Success, lan2.Message);
        }

        [Theory]
        [InlineData(101)]
        [InlineData(999)]
        public async Task Tao_SuCoChuaHoanThanhHoacKhongCo_BiTuChoi(int suCoId)
        {
            var result = await Service().TaoAsync(AdminId, Req(suCoId: suCoId), null);

            Assert.False(result.Success);
            Assert.Empty(_store.Phieus);
        }

        [Fact]
        public async Task Tao_SuCoKhacChiNhanh_BiTuChoi()
        {
            var result = await Service().TaoAsync(AdminId, Req(chiNhanhId: 2, suCoId: 100), null);

            Assert.False(result.Success);
        }

        [Fact]
        public async Task Tao_HaiNguoiCungGhiSuCo_UniqueIndexChan_XoaAnhVuaTai()
        {
            _unitOfWork = new ThrowingUnitOfWork(new UniqueConstraintViolationException("IX_phieu_chi_YeuCauSuCoId", new Exception("dup")));

            var result = await Service().TaoAsync(AdminId, Req(suCoId: 100), Jpg());

            Assert.False(result.Success);
            Assert.Equal(PhieuChiService.SuCoDaCoPhieu, result.Message);
            var upload = Assert.Single(_storage.Uploads);
            Assert.Equal(PhieuChiService.ThuMucAnh, upload.Folder);
            Assert.Single(_storage.Deleted);
        }

        [Fact]
        public async Task Tao_LuuLoi_XoaAnhVuaTai()
        {
            _unitOfWork = new ThrowingUnitOfWork(new InvalidOperationException("db down"));

            var result = await Service().TaoAsync(AdminId, Req(), Jpg());

            Assert.False(result.Success);
            Assert.Single(_storage.Deleted);
        }

        [Fact]
        public async Task Tao_CoAnh_TaiVaoExpenseProofs_TenTheoMaPhieu()
        {
            var result = await Service().TaoAsync(AdminId, Req(), Jpg("Bien Lai.JPG"));

            Assert.True(result.Success, result.Message);
            var upload = Assert.Single(_storage.Uploads);
            Assert.Equal("expense-proofs", upload.Folder);
            Assert.Equal("pc-cn01-2612-001.jpg", upload.FileName);
            var phieu = _store.Phieus.Single();
            Assert.Equal("expense-proofs/pc-cn01-2612-001_abc", phieu.AnhChungTuPublicId);
            Assert.NotNull(phieu.AnhChungTuUrl);
            Assert.Empty(_storage.Deleted);
        }

        [Fact]
        public async Task Tao_AnhSaiDinhDang_BiTuChoi_KhongTai()
        {
            var pdf = new UploadFile(new MemoryStream(new byte[] { 0x25, 0x50, 0x44, 0x46 }), "a.pdf", "application/pdf", 4);

            var result = await Service().TaoAsync(AdminId, Req(), pdf);

            Assert.False(result.Success);
            Assert.Empty(_storage.Uploads);
        }

        [Fact]
        public async Task Tao_AnhQua5MB_BiTuChoi()
        {
            var big = new UploadFile(new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF }), "a.jpg", "image/jpeg", PhieuChiService.AnhToiDaBytes + 1);

            var result = await Service().TaoAsync(AdminId, Req(), big);

            Assert.False(result.Success);
            Assert.Empty(_storage.Uploads);
        }

        [Fact]
        public async Task Tao_TaiAnhLoi_KhongLuuPhieu()
        {
            _storage.ThrowOnUpload = true;

            var result = await Service().TaoAsync(AdminId, Req(), Jpg());

            Assert.False(result.Success);
            Assert.Empty(_store.Phieus);
        }

        // ---------- Sửa ----------

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public async Task Sua_ThieuLyDo_BiTuChoi(string? lyDo)
        {
            var phieu = Seed(Now.AddDays(-1));

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(soTien: 700_000m), lyDo, null);

            Assert.False(result.Success);
            Assert.Equal(300_000m, phieu.SoTien);
        }

        [Fact]
        public async Task Sua_HopLe_GhiNguoiSuaVaLyDo_GiuMaKhiCungThang()
        {
            var phieu = Seed(Now.AddDays(-1));

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(soTien: 700_000m, phongTroId: 10), " Sai số tiền ", null);

            Assert.True(result.Success, result.Message);
            Assert.Equal(700_000m, phieu.SoTien);
            Assert.Equal(10, phieu.PhongTroId);
            Assert.Equal(AdminId, phieu.NguoiSuaId);
            Assert.Equal(Now, phieu.NgaySua);
            Assert.Equal("Sai số tiền", phieu.LyDoSua);
            Assert.Equal("PC-CN01-2612-001", phieu.MaPhieu);
        }

        [Fact]
        public async Task Sua_DoiSangThangKhac_SinhMaMoi()
        {
            var phieu = Seed(Now.AddDays(-1));

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(ngayChiUtc: new DateTime(2026, 11, 20, 3, 0, 0, DateTimeKind.Utc)), "Sai ngày", null);

            Assert.True(result.Success, result.Message);
            Assert.Equal("PC-CN01-2611-001", phieu.MaPhieu);
        }

        [Fact]
        public async Task Sua_NhanVien_PhieuThangDaKhoa_BiChan()
        {
            AsStaff();
            var phieu = Seed(MocKhoaSo.AddDays(-3));

            var result = await Service().SuaAsync(StaffId, phieu.PhieuChiId, Req(), "Sửa", null);

            Assert.Equal(PhieuChiService.DaKhoaSo, result.Message);
            Assert.Equal(300_000m, phieu.SoTien);
        }

        [Fact]
        public async Task Sua_NhanVien_DoiNgayVeThangDaKhoa_BiChan()
        {
            AsStaff();
            var phieu = Seed(Now.AddDays(-1));

            var result = await Service().SuaAsync(StaffId, phieu.PhieuChiId, Req(ngayChiUtc: MocKhoaSo.AddDays(-1)), "Sửa", null);

            Assert.Equal(PhieuChiService.DaKhoaSo, result.Message);
            Assert.Equal(Now.AddDays(-1), phieu.NgayChi);
        }

        [Fact]
        public async Task Sua_Admin_PhieuThangCu_DuocPhep()
        {
            var phieu = Seed(new DateTime(2026, 6, 1, 3, 0, 0, DateTimeKind.Utc), ma: "PC-CN01-2606-001");

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId,
                Req(ngayChiUtc: new DateTime(2026, 6, 1, 3, 0, 0, DateTimeKind.Utc), soTien: 400_000m), "Đối chiếu lại", null);

            Assert.True(result.Success, result.Message);
            Assert.Equal(400_000m, phieu.SoTien);
        }

        [Fact]
        public async Task Sua_NhanVien_PhieuChiNhanhKhac_NotFound()
        {
            AsStaff();
            var phieu = Seed(Now.AddDays(-1), chiNhanhId: 2, ma: "PC-CN02-2612-001");

            var result = await Service().SuaAsync(StaffId, phieu.PhieuChiId, Req(chiNhanhId: 2), "Sửa", null);

            Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
        }

        [Fact]
        public async Task Sua_NhanVien_ChuyenSangChiNhanhKhac_Forbidden()
        {
            AsStaff();
            var phieu = Seed(Now.AddDays(-1));

            var result = await Service().SuaAsync(StaffId, phieu.PhieuChiId, Req(chiNhanhId: 2), "Sửa", null);

            Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
            Assert.Equal(1, phieu.ChiNhanhId);
        }

        [Fact]
        public async Task Sua_PhieuDaHuy_BiTuChoi()
        {
            var phieu = Seed(Now.AddDays(-1));
            phieu.Huy(AdminId, "Trùng", Now);

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(), "Sửa", null);

            Assert.False(result.Success);
        }

        [Fact]
        public async Task Sua_PhieuTuSuCo_KhongDoiChiNhanh()
        {
            var phieu = Seed(Now.AddDays(-1), suCoId: 100);

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(chiNhanhId: 2), "Sửa", null);

            Assert.False(result.Success);
            Assert.Equal(1, phieu.ChiNhanhId);
        }

        [Fact]
        public async Task Sua_DoiAnh_XoaAnhCuSauKhiLuu()
        {
            var phieu = Seed(Now.AddDays(-1), publicId: "expense-proofs/cu");

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(), "Đổi ảnh", Jpg());

            Assert.True(result.Success, result.Message);
            Assert.Equal("expense-proofs/pc-cn01-2612-001_abc", phieu.AnhChungTuPublicId);
            Assert.Equal(new[] { "expense-proofs/cu" }, _storage.Deleted);
        }

        [Fact]
        public async Task Sua_KhongGuiAnh_GiuAnhCu()
        {
            var phieu = Seed(Now.AddDays(-1), publicId: "expense-proofs/cu");

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(), "Sửa nội dung", null);

            Assert.True(result.Success, result.Message);
            Assert.Equal("expense-proofs/cu", phieu.AnhChungTuPublicId);
            Assert.Empty(_storage.Deleted);
        }

        [Fact]
        public async Task Sua_LuuLoi_XoaAnhMoi_KhongXoaAnhCu()
        {
            var phieu = Seed(Now.AddDays(-1), publicId: "expense-proofs/cu");
            _unitOfWork = new ThrowingUnitOfWork(new InvalidOperationException("db down"));

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(), "Đổi ảnh", Jpg());

            Assert.False(result.Success);
            Assert.Equal(new[] { "expense-proofs/pc-cn01-2612-001_abc" }, _storage.Deleted);
        }

        [Fact]
        public async Task Sua_XoaAnhCuLoi_VanThanhCong()
        {
            var phieu = Seed(Now.AddDays(-1), publicId: "expense-proofs/cu");
            _storage.ThrowOnDelete = true;

            var result = await Service().SuaAsync(AdminId, phieu.PhieuChiId, Req(), "Đổi ảnh", Jpg());

            Assert.True(result.Success, result.Message);
        }

        // ---------- Hủy ----------

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task Huy_ThieuLyDo_BiTuChoi(string? lyDo)
        {
            var phieu = Seed(Now.AddDays(-1));

            var result = await Service().HuyAsync(AdminId, phieu.PhieuChiId, lyDo);

            Assert.False(result.Success);
            Assert.False(phieu.IsDeleted);
        }

        [Fact]
        public async Task Huy_HopLe_XoaMem_KhongXoaAnh()
        {
            var phieu = Seed(Now.AddDays(-1), publicId: "expense-proofs/cu");

            var result = await Service().HuyAsync(AdminId, phieu.PhieuChiId, "Ghi trùng");

            Assert.True(result.Success, result.Message);
            Assert.True(phieu.IsDeleted);
            Assert.Equal(AdminId, phieu.NguoiHuyId);
            Assert.Equal("Ghi trùng", phieu.LyDoHuy);
            Assert.Equal(Now, phieu.NgayHuy);
            Assert.Empty(_storage.Deleted);
        }

        [Fact]
        public async Task Huy_LanHai_BiTuChoi()
        {
            var phieu = Seed(Now.AddDays(-1));
            await Service().HuyAsync(AdminId, phieu.PhieuChiId, "Lần một");

            var result = await Service().HuyAsync(AdminId, phieu.PhieuChiId, "Lần hai");

            Assert.False(result.Success);
            Assert.Equal("Lần một", phieu.LyDoHuy);
        }

        [Fact]
        public async Task Huy_NhanVien_ThangDaKhoa_BiChan_AdminThiDuoc()
        {
            var phieu = Seed(MocKhoaSo.AddDays(-1));

            AsStaff();
            var staff = await Service().HuyAsync(StaffId, phieu.PhieuChiId, "Hủy");
            Assert.Equal(PhieuChiService.DaKhoaSo, staff.Message);
            Assert.False(phieu.IsDeleted);

            AsAdmin();
            var admin = await Service().HuyAsync(AdminId, phieu.PhieuChiId, "Hủy");
            Assert.True(admin.Success, admin.Message);
        }

        [Fact]
        public async Task Huy_NhanVien_PhieuNguoiKhacGhi_CungChiNhanh_DuocPhep()
        {
            var phieu = Seed(Now.AddDays(-1));
            AsStaff();

            var result = await Service().HuyAsync(StaffId, phieu.PhieuChiId, "Ghi trùng");

            Assert.True(result.Success, result.Message);
        }

        [Fact]
        public async Task Huy_PhamViKhongXacDinh_Forbidden()
        {
            var phieu = Seed(Now.AddDays(-1));
            _access.ScopeToReturn = null;

            var result = await Service().HuyAsync(StaffId, phieu.PhieuChiId, "Hủy");

            Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
            Assert.False(phieu.IsDeleted);
        }

        // ---------- Đọc ----------

        [Fact]
        public async Task DanhSach_NhanVien_TruyenChiNhanhDuocPhanCong_VaDanhDauKhoaSo()
        {
            AsStaff();
            _store.Rows.Add(new PhieuChiRowDto { PhieuChiId = 1, ChiNhanhId = 1, NgayChiUtc = Now.AddDays(-1), DanhMuc = 99, HinhThucChi = 0 });
            _store.Rows.Add(new PhieuChiRowDto { PhieuChiId = 2, ChiNhanhId = 1, NgayChiUtc = MocKhoaSo.AddDays(-1) });
            _store.Rows.Add(new PhieuChiRowDto { PhieuChiId = 3, ChiNhanhId = 1, NgayChiUtc = Now.AddDays(-1), IsDeleted = true });

            var result = await Service().GetDanhSachAsync(StaffId, new DataTableRequest { Draw = 3 }, new PhieuChiLocReq());

            Assert.True(result.Success);
            Assert.Equal(new[] { 1 }, _store.LastAllowedBranchIds);
            var rows = result.Data!.data.ToList();
            Assert.True(rows[0].CoTheSua);
            Assert.Equal("Khác", rows[0].DanhMucText);
            Assert.Equal("Tiền mặt", rows[0].HinhThucChiText);
            Assert.False(rows[1].CoTheSua);
            Assert.False(rows[2].CoTheSua);
        }

        [Fact]
        public async Task DanhSach_Admin_KhongGioiHan_VaPhieuCuVanSuaDuoc()
        {
            _store.Rows.Add(new PhieuChiRowDto { PhieuChiId = 2, ChiNhanhId = 2, NgayChiUtc = MocKhoaSo.AddDays(-100) });

            var result = await Service().GetDanhSachAsync(AdminId, new DataTableRequest(), new PhieuChiLocReq());

            Assert.Null(_store.LastAllowedBranchIds);
            Assert.True(result.Data!.data.Single().CoTheSua);
        }

        [Fact]
        public async Task DanhSach_NhanVien_LocChiNhanhKhac_Forbidden_KhongGoiStore()
        {
            AsStaff();

            var result = await Service().GetDanhSachAsync(StaffId, new DataTableRequest(), new PhieuChiLocReq { ChiNhanhId = 2 });

            Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
            Assert.False(_store.ReadCalled);
        }

        [Fact]
        public async Task Tong_PhamViKhongXacDinh_Forbidden()
        {
            _access.ScopeToReturn = null;

            var result = await Service().GetTongAsync(AdminId, new PhieuChiLocReq());

            Assert.Equal(ServiceErrorKind.Forbidden, result.ErrorKind);
            Assert.False(_store.ReadCalled);
        }

        [Fact]
        public async Task ChiTiet_NhanVien_PhieuChiNhanhKhac_NotFound()
        {
            AsStaff();
            _store.ChiTiet = new PhieuChiChiTietDto { PhieuChiId = 5, ChiNhanhId = 2, NgayChiUtc = Now };

            var result = await Service().GetChiTietAsync(StaffId, 5);

            Assert.Equal(ServiceErrorKind.NotFound, result.ErrorKind);
        }

        [Fact]
        public async Task GoiYSuCo_NhanVien_TruyenPhamVi_VaChanChiNhanhKhac()
        {
            AsStaff();
            _store.GoiYs.Add(new GoiYSuCoDto { YeuCauSuCoId = 100, ChiNhanhId = 1, KhachTraQuaHoaDon = true });

            var ok = await Service().GetGoiYSuCoAsync(StaffId, 0);
            Assert.True(ok.Success);
            Assert.Equal(new[] { 1 }, _store.LastAllowedBranchIds);
            Assert.Equal(0, _store.LastGoiYChiNhanhId);
            Assert.Single(ok.Data!);

            var denied = await Service().GetGoiYSuCoAsync(StaffId, 2);
            Assert.Equal(ServiceErrorKind.Forbidden, denied.ErrorKind);
        }

        // ---------- Ranh giới thời gian ----------

        [Fact]
        public void ChuanHoa_ThangTheoGioVietNam_DoiSangUtc()
        {
            var loc = PhieuChiService.ChuanHoa(new PhieuChiLocReq { Thang = 12, Nam = 2026 }, Now);

            Assert.Equal(new DateTime(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc), loc.TuUtc);
            Assert.Equal(new DateTime(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc), loc.DenUtc);
        }

        [Fact]
        public void ChuanHoa_ThangHai_KhongLechNgayCuoiThang()
        {
            // 01/03 giờ VN = 28/02 17:00 UTC. Nếu cộng một tháng trên mốc UTC này sẽ ra 28/03 17:00 (sai); đúng là 31/03 17:00.
            var loc = PhieuChiService.ChuanHoa(new PhieuChiLocReq { Thang = 3, Nam = 2027 }, Now);

            Assert.Equal(new DateTime(2027, 2, 28, 17, 0, 0, DateTimeKind.Utc), loc.TuUtc);
            Assert.Equal(new DateTime(2027, 3, 31, 17, 0, 0, DateTimeKind.Utc), loc.DenUtc);
        }

        [Fact]
        public void ChuanHoa_ThangSaiHoacTrong_LayThangHienTai_DanhMucLaBoQua()
        {
            var loc = PhieuChiService.ChuanHoa(new PhieuChiLocReq { Thang = 13, Nam = 2026, DanhMuc = 42, TuKhoa = "  " }, Now);

            Assert.Equal(new DateTime(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc), loc.TuUtc);
            Assert.Null(loc.DanhMuc);
            Assert.Null(loc.TuKhoa);
        }

        [Fact]
        public void MocKhoaSo_DauThangTruocTheoGioVietNam()
        {
            Assert.Equal(MocKhoaSo, PhieuChiService.MocKhoaSoUtc(Now));
            // 31/12/2026 18:00 UTC đã là 01/01/2027 giờ VN: tháng trước là tháng 12.
            Assert.Equal(new DateTime(2026, 11, 30, 17, 0, 0, DateTimeKind.Utc),
                PhieuChiService.MocKhoaSoUtc(new DateTime(2026, 12, 31, 18, 0, 0, DateTimeKind.Utc)));
        }

        [Fact]
        public void Nhan_DanhMucDuNhan()
        {
            Assert.Equal(7, PhieuChiNhan.DanhMucs.Count);
            Assert.All(PhieuChiNhan.DanhMucs, d => Assert.False(string.IsNullOrWhiteSpace(d.Text)));
            Assert.Equal(2, PhieuChiNhan.HinhThucs.Count);
        }

        private sealed class ThrowingUnitOfWork : IUnitOfWork
        {
            private readonly Exception _exception;

            public ThrowingUnitOfWork(Exception exception) => _exception = exception;

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw _exception;

            public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
                throw new NotSupportedException();
        }
    }
}
