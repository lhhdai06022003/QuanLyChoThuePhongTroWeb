using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Security;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Services;
using QuanLyChoThuePhongTroWeb.Application.Common.Files;
using QuanLyChoThuePhongTroWeb.Application.Common.Security;
using QuanLyChoThuePhongTroWeb.Application.Features.HoaDons;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Persistence;

namespace QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Services
{
    // Sổ phiếu chi (spec so-chi-phi §4, §5). Admin mọi chi nhánh, không khóa sổ; nhân viên chỉ chi nhánh được phân công,
    // cần Expense.Write để ghi, và chỉ tạo/sửa/hủy phiếu có ngày chi thuộc tháng hiện tại hoặc tháng trước (giờ VN).
    public class PhieuChiService : IPhieuChiService
    {
        public const string ThuMucAnh = "expense-proofs";
        public const long AnhToiDaBytes = 5 * 1024 * 1024;
        public const int NoiDungToiDa = 500;
        public const int LyDoToiDa = 500;
        public const decimal SoTienToiDa = 1_000_000_000_000m;

        public const string KhongCoQuyen = "Bạn không có quyền ghi phiếu chi ở chi nhánh này.";
        public const string KhongTimThay = "Không tìm thấy phiếu chi.";
        public const string DaKhoaSo = "Phiếu chi của tháng đã khóa sổ, liên hệ Admin.";
        public const string SuCoDaCoPhieu = "Sự cố này đã có phiếu chi.";

        private static readonly TimeSpan LechGioVietNam = TimeSpan.FromHours(7);
        private const int SoLanThuMa = 5;

        private readonly IPhieuChiStore _store;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmployeeAccessService _access;
        private readonly IMeterImageStorageService _storage;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<PhieuChiService> _logger;

        public PhieuChiService(
            IPhieuChiStore store,
            IUnitOfWork unitOfWork,
            IEmployeeAccessService access,
            IMeterImageStorageService storage,
            TimeProvider timeProvider,
            ILogger<PhieuChiService> logger)
        {
            _store = store;
            _unitOfWork = unitOfWork;
            _access = access;
            _storage = storage;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<ServiceResult<DataTableResponse<PhieuChiRowDto>>> GetDanhSachAsync(
            int actorId, DataTableRequest request, PhieuChiLocReq loc, CancellationToken ct = default)
        {
            var scope = await GetReadScopeAsync(actorId, loc.ChiNhanhId, ct);
            if (scope == null)
            {
                return ServiceResult<DataTableResponse<PhieuChiRowDto>>.Forbidden(KhongCoQuyen);
            }

            var nowUtc = NowUtc();
            var page = await _store.GetDanhSachAsync(request, ChuanHoa(loc, nowUtc), scope.AllowedBranchIds, ct);
            var mocKhoaSo = MocKhoaSoUtc(nowUtc);
            foreach (var row in page.data)
            {
                DienNhan(row, scope, mocKhoaSo);
            }

            return ServiceResult<DataTableResponse<PhieuChiRowDto>>.Ok(page);
        }

        public async Task<ServiceResult<PhieuChiTongDto>> GetTongAsync(int actorId, PhieuChiLocReq loc, CancellationToken ct = default)
        {
            var scope = await GetReadScopeAsync(actorId, loc.ChiNhanhId, ct);
            if (scope == null)
            {
                return ServiceResult<PhieuChiTongDto>.Forbidden(KhongCoQuyen);
            }

            var tong = await _store.GetTongAsync(ChuanHoa(loc, NowUtc()), scope.AllowedBranchIds, ct);
            return ServiceResult<PhieuChiTongDto>.Ok(tong);
        }

        public async Task<ServiceResult<PhieuChiChiTietDto>> GetChiTietAsync(int actorId, int phieuChiId, CancellationToken ct = default)
        {
            var scope = await GetReadScopeAsync(actorId, 0, ct);
            if (scope == null)
            {
                return ServiceResult<PhieuChiChiTietDto>.Forbidden(KhongCoQuyen);
            }

            var detail = await _store.GetChiTietAsync(phieuChiId, ct);
            // Phiếu của chi nhánh ngoài phạm vi trả "không tìm thấy" để không lộ dữ liệu chi nhánh khác.
            if (detail == null || !scope.CanAccessBranch(detail.ChiNhanhId))
            {
                return ServiceResult<PhieuChiChiTietDto>.NotFound(KhongTimThay);
            }

            DienNhan(detail, scope, MocKhoaSoUtc(NowUtc()));
            return ServiceResult<PhieuChiChiTietDto>.Ok(detail);
        }

        public async Task<ServiceResult<IReadOnlyList<GoiYSuCoDto>>> GetGoiYSuCoAsync(int actorId, int chiNhanhId, CancellationToken ct = default)
        {
            var scope = await GetReadScopeAsync(actorId, chiNhanhId, ct);
            if (scope == null)
            {
                return ServiceResult<IReadOnlyList<GoiYSuCoDto>>.Forbidden(KhongCoQuyen);
            }

            var list = await _store.GetGoiYSuCoAsync(Math.Max(chiNhanhId, 0), scope.AllowedBranchIds, ct);
            return ServiceResult<IReadOnlyList<GoiYSuCoDto>>.Ok(list);
        }

        public async Task<ServiceResult<int>> TaoAsync(int actorId, PhieuChiReq request, UploadFile? anhChungTu, CancellationToken ct = default)
        {
            var scope = await GetScopeAsync(actorId, ct);
            if (scope == null)
            {
                return ServiceResult<int>.Forbidden(KhongCoQuyen);
            }

            var nowUtc = NowUtc();
            var loi = KiemDuLieu(request, nowUtc) ?? KiemAnh(anhChungTu);
            if (loi != null)
            {
                return ServiceResult<int>.Fail(loi);
            }

            if (!await CoQuyenGhiAsync(scope, actorId, request.ChiNhanhId, ct))
            {
                return ServiceResult<int>.Forbidden(KhongCoQuyen);
            }

            if (!scope.IsAdmin && request.NgayChiUtc < MocKhoaSoUtc(nowUtc))
            {
                return ServiceResult<int>.Fail(DaKhoaSo);
            }

            var chiNhanh = await _store.GetChiNhanhAsync(request.ChiNhanhId, ct);
            if (chiNhanh == null)
            {
                return ServiceResult<int>.Fail("Chi nhánh không tồn tại hoặc đã bị xóa.");
            }

            loi = await KiemPhongAsync(request.PhongTroId, request.ChiNhanhId, ct);
            if (loi != null)
            {
                return ServiceResult<int>.Fail(loi);
            }

            if (request.YeuCauSuCoId.HasValue)
            {
                var suCo = await _store.GetSuCoAsync(request.YeuCauSuCoId.Value, ct);
                if (suCo == null || suCo.TrangThai != TrangThaiSuCo.DaHoanThanh)
                {
                    return ServiceResult<int>.Fail("Sự cố không tồn tại hoặc chưa hoàn thành.");
                }

                if (suCo.ChiNhanhId != request.ChiNhanhId)
                {
                    return ServiceResult<int>.Fail("Phiếu chi phải thuộc chi nhánh của sự cố.");
                }

                if (await _store.SuCoDaCoPhieuAsync(suCo.YeuCauSuCoId, ct))
                {
                    return ServiceResult<int>.Fail(SuCoDaCoPhieu);
                }
            }

            var maPhieu = await SinhMaPhieuAsync(chiNhanh.MaChiNhanh, request.NgayChiUtc, ct);
            if (maPhieu == null)
            {
                return ServiceResult<int>.Fail("Không sinh được mã phiếu chi. Vui lòng thử lại.");
            }

            var (anh, loiAnh) = await TaiAnhAsync(anhChungTu, maPhieu, ct);
            if (loiAnh != null)
            {
                return ServiceResult<int>.Fail(loiAnh);
            }

            var phieu = new PhieuChi
            {
                MaPhieu = maPhieu,
                ChiNhanhId = request.ChiNhanhId,
                PhongTroId = request.PhongTroId,
                DanhMuc = (DanhMucChiPhi)request.DanhMuc,
                SoTien = request.SoTien,
                NgayChi = request.NgayChiUtc,
                NoiDung = request.NoiDung!.Trim(),
                HinhThucChi = (HinhThucChi)request.HinhThucChi,
                AnhChungTuUrl = anh?.Url,
                AnhChungTuPublicId = anh?.PublicId,
                YeuCauSuCoId = request.YeuCauSuCoId,
                NguoiTaoId = actorId,
                NgayTao = nowUtc
            };

            var loiLuu = await LuuAsync(() => _store.Add(phieu), anh, "tạo phiếu chi", ct);
            if (loiLuu != null)
            {
                return ServiceResult<int>.Fail(loiLuu);
            }

            return ServiceResult<int>.Ok(phieu.PhieuChiId, $"Đã ghi phiếu chi {maPhieu}.");
        }

        public async Task<ServiceResult> SuaAsync(int actorId, int phieuChiId, PhieuChiReq request, string? lyDoSua, UploadFile? anhChungTu, CancellationToken ct = default)
        {
            var scope = await GetScopeAsync(actorId, ct);
            if (scope == null)
            {
                return ServiceResult.Forbidden(KhongCoQuyen);
            }

            var nowUtc = NowUtc();
            var loi = KiemDuLieu(request, nowUtc) ?? KiemLyDo(lyDoSua, "sửa") ?? KiemAnh(anhChungTu);
            if (loi != null)
            {
                return ServiceResult.Fail(loi);
            }

            var phieu = await _store.GetForUpdateAsync(phieuChiId, ct);
            if (phieu == null || !scope.CanAccessBranch(phieu.ChiNhanhId))
            {
                return ServiceResult.NotFound(KhongTimThay);
            }

            if (!await CoQuyenGhiAsync(scope, actorId, phieu.ChiNhanhId, ct) ||
                !await CoQuyenGhiAsync(scope, actorId, request.ChiNhanhId, ct))
            {
                return ServiceResult.Forbidden(KhongCoQuyen);
            }

            if (phieu.IsDeleted)
            {
                return ServiceResult.Fail("Phiếu chi đã bị hủy, không sửa được.");
            }

            var mocKhoaSo = MocKhoaSoUtc(nowUtc);
            if (!scope.IsAdmin && (phieu.NgayChi < mocKhoaSo || request.NgayChiUtc < mocKhoaSo))
            {
                return ServiceResult.Fail(DaKhoaSo);
            }

            if (phieu.YeuCauSuCoId.HasValue && request.ChiNhanhId != phieu.ChiNhanhId)
            {
                return ServiceResult.Fail("Phiếu chi ghi từ sự cố phải giữ chi nhánh của sự cố.");
            }

            var chiNhanh = await _store.GetChiNhanhAsync(request.ChiNhanhId, ct);
            if (chiNhanh == null)
            {
                return ServiceResult.Fail("Chi nhánh không tồn tại hoặc đã bị xóa.");
            }

            loi = await KiemPhongAsync(request.PhongTroId, request.ChiNhanhId, ct);
            if (loi != null)
            {
                return ServiceResult.Fail(loi);
            }

            // Mã phiếu theo chi nhánh và tháng của ngày chi: đổi một trong hai thì sinh mã mới.
            var maPhieu = phieu.MaPhieu;
            if (request.ChiNhanhId != phieu.ChiNhanhId || ThangVn(request.NgayChiUtc) != ThangVn(phieu.NgayChi))
            {
                var maMoi = await SinhMaPhieuAsync(chiNhanh.MaChiNhanh, request.NgayChiUtc, ct);
                if (maMoi == null)
                {
                    return ServiceResult.Fail("Không sinh được mã phiếu chi. Vui lòng thử lại.");
                }

                maPhieu = maMoi;
            }

            var (anh, loiAnh) = await TaiAnhAsync(anhChungTu, maPhieu, ct);
            if (loiAnh != null)
            {
                return ServiceResult.Fail(loiAnh);
            }

            var publicIdCu = anh != null ? phieu.AnhChungTuPublicId : null;
            var loiLuu = await LuuAsync(() =>
            {
                phieu.MaPhieu = maPhieu;
                phieu.ChiNhanhId = request.ChiNhanhId;
                phieu.PhongTroId = request.PhongTroId;
                phieu.DanhMuc = (DanhMucChiPhi)request.DanhMuc;
                phieu.SoTien = request.SoTien;
                phieu.NgayChi = request.NgayChiUtc;
                phieu.NoiDung = request.NoiDung!.Trim();
                phieu.HinhThucChi = (HinhThucChi)request.HinhThucChi;
                if (anh != null)
                {
                    phieu.AnhChungTuUrl = anh.Url;
                    phieu.AnhChungTuPublicId = anh.PublicId;
                }

                phieu.NguoiSuaId = actorId;
                phieu.NgaySua = nowUtc;
                phieu.LyDoSua = lyDoSua!.Trim();
            }, anh, "sửa phiếu chi", ct);
            if (loiLuu != null)
            {
                return ServiceResult.Fail(loiLuu);
            }

            // Ảnh cũ chỉ xóa sau khi lưu thành công; xóa lỗi thì để lại, không làm hỏng thao tác sửa.
            if (!string.IsNullOrEmpty(publicIdCu))
            {
                await XoaAnhAsync(publicIdCu);
            }

            return ServiceResult.Ok($"Đã cập nhật phiếu chi {maPhieu}.");
        }

        public async Task<ServiceResult> HuyAsync(int actorId, int phieuChiId, string? lyDoHuy, CancellationToken ct = default)
        {
            var scope = await GetScopeAsync(actorId, ct);
            if (scope == null)
            {
                return ServiceResult.Forbidden(KhongCoQuyen);
            }

            var loi = KiemLyDo(lyDoHuy, "hủy");
            if (loi != null)
            {
                return ServiceResult.Fail(loi);
            }

            var phieu = await _store.GetForUpdateAsync(phieuChiId, ct);
            if (phieu == null || !scope.CanAccessBranch(phieu.ChiNhanhId))
            {
                return ServiceResult.NotFound(KhongTimThay);
            }

            if (!await CoQuyenGhiAsync(scope, actorId, phieu.ChiNhanhId, ct))
            {
                return ServiceResult.Forbidden(KhongCoQuyen);
            }

            if (phieu.IsDeleted)
            {
                return ServiceResult.Fail("Phiếu chi đã bị hủy trước đó.");
            }

            var nowUtc = NowUtc();
            if (!scope.IsAdmin && phieu.NgayChi < MocKhoaSoUtc(nowUtc))
            {
                return ServiceResult.Fail(DaKhoaSo);
            }

            // Hủy không xóa ảnh chứng từ, để còn đối chiếu (spec §5.2).
            var loiLuu = await LuuAsync(() => phieu.Huy(actorId, lyDoHuy!, nowUtc), null, "hủy phiếu chi", ct);
            if (loiLuu != null)
            {
                return ServiceResult.Fail(loiLuu);
            }

            return ServiceResult.Ok($"Đã hủy phiếu chi {phieu.MaPhieu}.");
        }

        // Mốc khóa sổ với nhân viên: 00:00 ngày 1 tháng trước theo giờ Việt Nam, đổi sang UTC.
        public static DateTime MocKhoaSoUtc(DateTime nowUtc)
        {
            var nowVn = nowUtc + LechGioVietNam;
            var dauThangTruocVn = new DateTime(nowVn.Year, nowVn.Month, 1).AddMonths(-1);
            return DateTime.SpecifyKind(dauThangTruocVn - LechGioVietNam, DateTimeKind.Utc);
        }

        // Ranh giới tháng tính trên lịch Việt Nam rồi mới đổi sang UTC (không cộng tháng trên mốc UTC đã lệch).
        public static PhieuChiLoc ChuanHoa(PhieuChiLocReq loc, DateTime nowUtc)
        {
            var nowVn = nowUtc + LechGioVietNam;
            var thang = loc.Thang is >= 1 and <= 12 && loc.Nam is >= 2000 and <= 2100 ? loc.Thang.Value : nowVn.Month;
            var nam = loc.Thang is >= 1 and <= 12 && loc.Nam is >= 2000 and <= 2100 ? loc.Nam.Value : nowVn.Year;
            var dauThangVn = new DateTime(nam, thang, 1);
            var tuKhoa = loc.TuKhoa?.Trim();

            return new PhieuChiLoc
            {
                ChiNhanhId = Math.Max(loc.ChiNhanhId, 0),
                TuUtc = DateTime.SpecifyKind(dauThangVn - LechGioVietNam, DateTimeKind.Utc),
                DenUtc = DateTime.SpecifyKind(dauThangVn.AddMonths(1) - LechGioVietNam, DateTimeKind.Utc),
                DanhMuc = loc.DanhMuc.HasValue && Enum.IsDefined(typeof(DanhMucChiPhi), loc.DanhMuc.Value)
                    ? (DanhMucChiPhi)loc.DanhMuc.Value
                    : null,
                TuKhoa = string.IsNullOrEmpty(tuKhoa) ? null : tuKhoa,
                HienPhieuHuy = loc.HienPhieuHuy
            };
        }

        private DateTime NowUtc() => _timeProvider.GetUtcNow().UtcDateTime;

        private static (int Nam, int Thang) ThangVn(DateTime utc)
        {
            var vn = utc + LechGioVietNam;
            return (vn.Year, vn.Month);
        }

        private Task<EmployeeAccessScope?> GetScopeAsync(int actorId, CancellationToken ct)
        {
            return actorId <= 0 ? Task.FromResult<EmployeeAccessScope?>(null) : _access.GetScopeAsync(actorId, ct);
        }

        // Fail closed: không xác định được phạm vi, hoặc lọc chi nhánh ngoài phạm vi, thì từ chối.
        private async Task<EmployeeAccessScope?> GetReadScopeAsync(int actorId, int chiNhanhId, CancellationToken ct)
        {
            var scope = await GetScopeAsync(actorId, ct);
            if (scope == null || (chiNhanhId > 0 && !scope.CanAccessBranch(chiNhanhId)))
            {
                return null;
            }

            return scope;
        }

        private async Task<bool> CoQuyenGhiAsync(EmployeeAccessScope scope, int actorId, int chiNhanhId, CancellationToken ct)
        {
            return scope.CanAccessBranch(chiNhanhId) &&
                   await _access.CanPerformAsync(actorId, chiNhanhId, EmployeeActionCodes.ExpenseWrite, ct);
        }

        private static void DienNhan(PhieuChiRowDto row, EmployeeAccessScope scope, DateTime mocKhoaSoUtc)
        {
            row.DanhMucText = PhieuChiNhan.DanhMucText(row.DanhMuc);
            row.HinhThucChiText = PhieuChiNhan.HinhThucText(row.HinhThucChi);
            row.CoTheSua = !row.IsDeleted && (scope.IsAdmin || row.NgayChiUtc >= mocKhoaSoUtc);
        }

        private static string? KiemDuLieu(PhieuChiReq request, DateTime nowUtc)
        {
            if (request.ChiNhanhId <= 0)
            {
                return "Vui lòng chọn chi nhánh.";
            }

            if (request.PhongTroId is <= 0)
            {
                return "Phòng không hợp lệ.";
            }

            if (!Enum.IsDefined(typeof(DanhMucChiPhi), request.DanhMuc))
            {
                return "Danh mục chi phí không hợp lệ.";
            }

            if (!Enum.IsDefined(typeof(HinhThucChi), request.HinhThucChi))
            {
                return "Hình thức chi không hợp lệ.";
            }

            if (request.SoTien <= 0 || !InvoiceMoney.IsWholeVnd(request.SoTien))
            {
                return "Số tiền phải là số đồng nguyên lớn hơn 0.";
            }

            if (request.SoTien >= SoTienToiDa)
            {
                return "Số tiền quá lớn.";
            }

            if (request.NgayChiUtc.Kind != DateTimeKind.Utc || request.NgayChiUtc.Year < 2000)
            {
                return "Ngày chi không hợp lệ.";
            }

            if ((request.NgayChiUtc + LechGioVietNam).Date > (nowUtc + LechGioVietNam).Date)
            {
                return "Ngày chi không được sau hôm nay.";
            }

            var noiDung = request.NoiDung?.Trim();
            if (string.IsNullOrEmpty(noiDung))
            {
                return "Vui lòng nhập nội dung chi.";
            }

            if (noiDung.Length > NoiDungToiDa)
            {
                return $"Nội dung tối đa {NoiDungToiDa} ký tự.";
            }

            return null;
        }

        private static string? KiemLyDo(string? lyDo, string viec)
        {
            var s = lyDo?.Trim();
            if (string.IsNullOrEmpty(s))
            {
                return $"Vui lòng nhập lý do {viec}.";
            }

            return s.Length > LyDoToiDa ? $"Lý do {viec} tối đa {LyDoToiDa} ký tự." : null;
        }

        private static string? KiemAnh(UploadFile? anh)
        {
            return anh == null ? null : ProofImageValidator.Validate(anh, AnhToiDaBytes);
        }

        private async Task<string?> KiemPhongAsync(int? phongTroId, int chiNhanhId, CancellationToken ct)
        {
            if (!phongTroId.HasValue)
            {
                return null;
            }

            var phong = await _store.GetPhongAsync(phongTroId.Value, ct);
            if (phong == null)
            {
                return "Phòng không tồn tại hoặc đã bị xóa.";
            }

            return phong.ChiNhanhId != chiNhanhId ? "Phòng không thuộc chi nhánh đã chọn." : null;
        }

        // PC-{MaChiNhanh}-{yyMM}-{seq:D3} theo tháng giờ VN của ngày chi; mã không unique ở DB nên kiểm trùng và thử lại.
        private async Task<string?> SinhMaPhieuAsync(string maChiNhanh, DateTime ngayChiUtc, CancellationToken ct)
        {
            var prefix = $"PC-{maChiNhanh}-{(ngayChiUtc + LechGioVietNam):yyMM}-";
            var count = await _store.CountMaPhieuWithPrefixAsync(prefix, ct);
            for (var lan = 0; lan < SoLanThuMa; lan++)
            {
                var ma = $"{prefix}{count + 1 + lan:D3}";
                if (!await _store.ExistsMaPhieuAsync(ma, ct))
                {
                    return ma;
                }
            }

            return null;
        }

        private async Task<(MeterImageUploadResult? Anh, string? Loi)> TaiAnhAsync(UploadFile? file, string maPhieu, CancellationToken ct)
        {
            if (file == null)
            {
                return (null, null);
            }

            var upload = file with { FileName = maPhieu.ToLowerInvariant() + Path.GetExtension(file.FileName).ToLowerInvariant() };
            try
            {
                return (await _storage.UploadAsync(upload, ThuMucAnh, ct), null);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải ảnh chứng từ phiếu chi {MaPhieu}", maPhieu);
                return (null, "Không thể tải ảnh lên dịch vụ lưu trữ. Vui lòng thử lại.");
            }
        }

        // Áp thay đổi rồi lưu. Lưu lỗi thì dọn ảnh vừa tải lên để không để ảnh mồ côi trên Cloudinary.
        private async Task<string?> LuuAsync(Action apDung, MeterImageUploadResult? anhMoi, string viec, CancellationToken ct)
        {
            try
            {
                apDung();
                await _unitOfWork.SaveChangesAsync(ct);
                return null;
            }
            catch (UniqueConstraintViolationException ex)
            {
                await DonAnhAsync(anhMoi);
                _logger.LogInformation("Khi {Viec} vi phạm ràng buộc {Constraint}", viec, ex.ConstraintName);
                return SuCoDaCoPhieu;
            }
            catch (OperationCanceledException)
            {
                await DonAnhAsync(anhMoi);
                throw;
            }
            catch (Exception ex)
            {
                await DonAnhAsync(anhMoi);
                _logger.LogError(ex, "Lỗi khi {Viec}", viec);
                return $"Lỗi hệ thống khi {viec}.";
            }
        }

        private Task DonAnhAsync(MeterImageUploadResult? anh)
        {
            return anh == null ? Task.CompletedTask : XoaAnhAsync(anh.PublicId);
        }

        private async Task XoaAnhAsync(string publicId)
        {
            try
            {
                await _storage.DeleteAsync(publicId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không xóa được ảnh chứng từ phiếu chi {PublicId}", publicId);
            }
        }
    }
}
