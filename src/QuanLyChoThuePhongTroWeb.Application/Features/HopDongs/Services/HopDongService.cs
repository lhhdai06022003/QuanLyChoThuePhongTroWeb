using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Security;
using QuanLyChoThuePhongTroWeb.Application.Common.Enums;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Common.Security;
using QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Features.NguoiThues.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.Services
{
    public class HopDongService : IHopDongService, IHopDongCreation
    {
        private const string KhongCoQuyen = "Bạn không có quyền thao tác hợp đồng tại chi nhánh này.";
        private const string PhongDangGiuCho = "Phòng đang được giữ cho khách đã nộp tiền giữ chỗ. Hãy tạo hợp đồng từ màn Đặt cọc phòng, hoặc kết thúc giữ chỗ đó trước.";

        private readonly IHopDongStore _store;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordService _passwordService;
        private readonly IEmployeeAccessService _access;
        private readonly ITenantVisibilityStore _tenantVisibility;
        private readonly TimeProvider _timeProvider;

        public HopDongService(
            IHopDongStore store,
            IUnitOfWork unitOfWork,
            IPasswordService passwordService,
            IEmployeeAccessService access,
            ITenantVisibilityStore tenantVisibility,
            TimeProvider? timeProvider = null)
        {
            _store = store;
            _unitOfWork = unitOfWork;
            _passwordService = passwordService;
            _access = access;
            _tenantVisibility = tenantVisibility;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }


        // Mọi phòng liên quan phải thuộc chi nhánh được phân công (phòng không tồn tại để logic bên dưới báo lỗi).
        private async Task<bool> CanAccessRoomsAsync(EmployeeAccessScope? scope, params int[] phongTroIds)
        {
            if (scope == null) return false;
            if (scope.IsAdmin) return true;

            foreach (var phongTroId in phongTroIds.Distinct())
            {
                var phong = await _store.GetPhongTroByIdAsync(phongTroId);
                if (phong != null && !scope.CanAccessBranch(phong.ChiNhanhId)) return false;
            }

            return true;
        }

        public async Task<DataTableResponse<HopDongRes>> DanhSachHopDongSideAsync(int actorId, HopDongFilterReq request)
        {
            var scope = await _access.GetScopeAsync(actorId);
            if (scope == null || (request.ChiNhanhId > 0 && !scope.CanAccessBranch(request.ChiNhanhId.Value)))
            {
                return new DataTableResponse<HopDongRes> { draw = request.Draw };
            }

            request.AllowedBranchIds = scope.AllowedBranchIds;
            // Đầu ngày hôm nay (giờ VN) tính bằng UTC, dùng cho bộ lọc quá hạn / sắp hết hạn.
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            request.MocDauNgayHomNayUtc = DateTime.SpecifyKind(now.AddHours(7).Date, DateTimeKind.Utc).AddHours(-7);
            var response = await _store.GetDataTableResponseAsync(request);
            if (response.data != null)
            {
                var homNayVn = DateOnly.FromDateTime(now.AddHours(7));
                foreach (var row in response.data)
                {
                    if (row.TrangThaiHopDong == AppTrangThaiHopDong.DangHoatDong && row.ThoiDiemKetThuc.HasValue)
                    {
                        var ketThucVn = DateOnly.FromDateTime(row.ThoiDiemKetThuc.Value.AddHours(7));
                        if (ketThucVn < homNayVn)
                        {
                            row.SoNgayQuaHan = homNayVn.DayNumber - ketThucVn.DayNumber;
                        }
                    }
                }
            }

            return response;
        }

        public async Task<HopDongDetailRes?> GetByIdAsync(int actorId, int id)
        {
            var scope = await _access.GetScopeAsync(actorId);
            var detail = scope == null ? null : await _store.GetDetailByIdAsync(id);
            return detail != null && scope!.CanAccessBranch(detail.ChiNhanhId) ? detail : null;
        }

        private async Task<string> GenerateMaHopDongAsync(int chiNhanhId, DateTime thoiDiemBatDau, int offset = 0,
            CancellationToken cancellationToken = default)
        {
            var maChiNhanh = await _store.GetMaChiNhanhAsync(chiNhanhId, cancellationToken) ?? $"CN{chiNhanhId}";
            string datePart = thoiDiemBatDau.ToString("yyMM");
            string prefix = $"HD-{maChiNhanh}-{datePart}-";

            int count = await _store.CountContractsWithPrefixAsync(prefix, cancellationToken);
            string seq = (count + 1 + offset).ToString("D3");
            return $"{prefix}{seq}";
        }

        public async Task<ServiceResult> CreateAsync(int actorId, HopDongReq input)
        {
            // Kiểm chi nhánh của phòng trước mọi kiểm tra khác, để không lộ tình trạng phòng của chi nhánh khác.
            var scope = await _access.GetScopeAsync(actorId);
            if (!await CanAccessRoomsAsync(scope, input.PhongTroId))
                return ServiceResult.Forbidden(KhongCoQuyen);

            // Người đại diện và thành viên phải là người thuê nhân viên nhìn thấy được (không lấy người của chi nhánh khác).
            var tenantIds = new List<int> { input.NguoiThueId };
            if (input.ThanhVienKhacIds != null) tenantIds.AddRange(input.ThanhVienKhacIds);
            if (!scope!.IsAdmin && !await _tenantVisibility.AreAllVisibleAsync(tenantIds, scope.AllowedBranchIds!))
                return ServiceResult.Forbidden("Bạn không có quyền dùng người thuê thuộc chi nhánh khác.");

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _store.LockRoomForContractAsync(input.PhongTroId);
                // Phòng đã nhận đủ tiền giữ chỗ chỉ ký được từ màn Đặt cọc phòng (đi qua CreateInTransactionAsync), để tiền đó trừ vào cọc đúng khách.
                if (await _store.HasActiveReservationAsync(input.PhongTroId))
                    return ServiceResult.Fail(PhongDangGiuCho);

                var result = await CreateInTransactionAsync(input);
                if (!result.Success)
                    return result;

                await transaction.CommitAsync();
                return ServiceResult.Ok(result.Message);
            }
            catch (Exception e)
            {
                await transaction.RollbackAsync();
                string errorDetails = e.InnerException != null ? e.InnerException.Message : e.Message;
                return ServiceResult.Fail($"Lỗi hệ thống khi tạo hợp đồng: {errorDetails}");
            }
        }

        // Hợp đồng cũ của phòng còn hạn sau ngày bắt đầu mới thì hai bên cùng bị tính tiền những ngày trùng.
        private async Task<string?> KiemTraChongNgayAsync(HopDongReq input, int? excludeHopDongId, CancellationToken cancellationToken = default)
        {
            var trung = await _store.GetOverlappingContractAsync(input.PhongTroId, input.ThoiDiemBatDau.ToUniversalTime(),
                input.ThoiDiemKetThuc?.ToUniversalTime(), excludeHopDongId, cancellationToken);
            return trung?.ThoiDiemKetThuc == null
                ? null
                : $"Phòng đã có hợp đồng {trung.MaHopDong} tới ngày {trung.ThoiDiemKetThuc.Value.AddHours(7):dd/MM/yyyy}. Ngày bắt đầu phải từ ngày đó trở đi.";
        }

        private static DateOnly? NgayVn(DateTime? utc) => utc.HasValue ? DateOnly.FromDateTime(utc.Value.AddHours(7)) : null;

        public async Task<ServiceResult<int>> CreateInTransactionAsync(HopDongReq input,
            CancellationToken cancellationToken = default)
        {
            if (input.ThoiDiemKetThuc.HasValue && input.ThoiDiemKetThuc.Value.Date < input.ThoiDiemBatDau.Date)
            {
                return ServiceResult<int>.Fail("Ngày kết thúc không được trước ngày bắt đầu.");
            }

            bool isPhongDangThue = await _store.IsRoomRentedAsync(input.PhongTroId, cancellationToken);
            if (isPhongDangThue) return ServiceResult<int>.Fail("Phòng trọ này hiện đang có hợp đồng hiệu lực.");

            var loiChongNgay = await KiemTraChongNgayAsync(input, null, cancellationToken);
            if (loiChongNgay != null) return ServiceResult<int>.Fail(loiChongNgay);

            bool isNguoiThueDaCoHopDong = await _store.IsTenantActiveInAnotherContractAsync(input.NguoiThueId, cancellationToken: cancellationToken);
            if (isNguoiThueDaCoHopDong)
                return ServiceResult<int>.Fail("Người đại diện này hiện đã đứng tên một hợp đồng đang hoạt động khác.");

            var phong = await _store.GetPhongTroByIdAsync(input.PhongTroId, cancellationToken);
            if (phong == null) return ServiceResult<int>.Fail("Không tìm thấy phòng trọ.");

            string maHopDong = "";
            int maxRetries = 5;
            int retryCount = 0;
            bool isCodeUnique = false;

            while (!isCodeUnique && retryCount < maxRetries)
            {
                maHopDong = await GenerateMaHopDongAsync(phong.ChiNhanhId, input.ThoiDiemBatDau, retryCount, cancellationToken);
                bool exists = await _store.ExistsContractWithCodeAsync(maHopDong, cancellationToken);
                if (!exists)
                {
                    isCodeUnique = true;
                }
                else
                {
                    retryCount++;
                }
            }

            if (!isCodeUnique)
            {
                return ServiceResult<int>.Fail("Không thể tự động sinh mã hợp đồng duy nhất. Vui lòng thử lại.");
            }

            int totalMembersToAdd = (input.NguoiDungCoOPhongKhong ? 1 : 0) +
                                    (input.ThanhVienKhacIds != null ? input.ThanhVienKhacIds.Where(id => id != input.NguoiThueId).Distinct().Count() : 0);
            if (totalMembersToAdd > phong.SoNguoiToiDa)
            {
                return ServiceResult<int>.Fail($"Số lượng người đăng ký vào phòng ({totalMembersToAdd} người) vượt quá số người tối đa cho phép của phòng này ({phong.SoNguoiToiDa} người).");
            }

            var allMemberIds = new List<int>();
            if (input.NguoiDungCoOPhongKhong) allMemberIds.Add(input.NguoiThueId);
            if (input.ThanhVienKhacIds != null)
            {
                allMemberIds.AddRange(input.ThanhVienKhacIds.Where(id => id != input.NguoiThueId).Distinct());
            }

            if (allMemberIds.Any())
            {
                var overlappingMembers = await _store.GetOverlappingLivingMemberNamesAsync(allMemberIds, cancellationToken);
                if (overlappingMembers.Any())
                {
                    return ServiceResult<int>.Fail($"Các thành viên sau đang ở một phòng khác có hợp đồng hoạt động: {string.Join(", ", overlappingMembers)}.");
                }
            }

            var hopDong = new HopDong
            {
                MaHopDong = maHopDong,
                PhongTroId = input.PhongTroId,
                NguoiThueId = input.NguoiThueId,
                ThoiDiemBatDau = input.ThoiDiemBatDau.ToUniversalTime(),
                ThoiDiemKetThuc = input.ThoiDiemKetThuc?.ToUniversalTime(),
                TienCocPhong = input.TienCocPhong,
                TienThuePhong = input.TienThuePhong,
                TrangThaiHopDong = TrangThaiHopDong.DangHoatDong,
                NgayTao = DateTime.UtcNow,
                IsDeleted = false
            };

            await _store.AddAsync(hopDong, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var members = new List<ChiTietThanhVienHopDong>();
            if (input.NguoiDungCoOPhongKhong)
            {
                members.Add(new ChiTietThanhVienHopDong
                {
                    HopDongId = hopDong.HopDongId,
                    NguoiThueId = input.NguoiThueId,
                    NgayVao = hopDong.ThoiDiemBatDau,
                    IsDeleted = false
                });
            }

            if (input.ThanhVienKhacIds != null && input.ThanhVienKhacIds.Any())
            {
                var uniqueMembers = input.ThanhVienKhacIds.Where(id => id != input.NguoiThueId).Distinct();
                foreach (var memberId in uniqueMembers)
                {
                    members.Add(new ChiTietThanhVienHopDong
                    {
                        HopDongId = hopDong.HopDongId,
                        NguoiThueId = memberId,
                        NgayVao = hopDong.ThoiDiemBatDau,
                        IsDeleted = false
                    });
                }
            }

            if (members.Any())
            {
                await _store.AddMembersAsync(members, cancellationToken);
            }

            if (input.DieuKhoanMauIds != null && input.DieuKhoanMauIds.Any())
            {
                var selectedTerms = await _store.GetActiveTermsByIdsAsync(input.DieuKhoanMauIds, cancellationToken);
                int thutu = 1;
                var terms = selectedTerms.Select(term => new HopDongDieuKhoan
                {
                    HopDongId = hopDong.HopDongId,
                    TieuDe = term.TieuDe,
                    NoiDung = term.NoiDung,
                    ThuTu = thutu++
                }).ToList();

                await _store.AddTermsAsync(terms, cancellationToken);
            }

            phong.TrangThai = TrangThaiPhong.DaThue;
            phong.NgayCapNhat = DateTime.UtcNow;
            _store.UpdatePhongTro(phong);

            var nguoiThueDaiDien = await _store.GetNguoiThueByIdAsync(input.NguoiThueId, cancellationToken);
            var ghiChuTaiKhoan = nguoiThueDaiDien == null ? null : await TaoTaiKhoanKhachThueAsync(nguoiThueDaiDien, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<int>.Ok(hopDong.HopDongId, ("Thêm mới hợp đồng thành công! " + ghiChuTaiKhoan).Trim());
        }

        // Cấp tài khoản cổng khách thuê cho người đại diện chưa có: đăng nhập bằng số điện thoại (thông tin bắt buộc, email thì không),
        // mật khẩu ban đầu là 6 số cuối CCCD và bị ép đổi ở lần đăng nhập đầu (PasswordPolicy.LaMatKhauMacDinh).
        // Tài khoản cấp trước đây bằng email giữ nguyên. Trả câu báo cho nhân viên, null khi khách đã có tài khoản.
        private async Task<string?> TaoTaiKhoanKhachThueAsync(NguoiThue nguoiThue, CancellationToken cancellationToken)
        {
            if (await _store.ExistsActiveAccountForTenantAsync(nguoiThue.NguoiThueId, cancellationToken))
                return null;

            var tenDangNhap = nguoiThue.SoDienThoai?.Trim();
            var matKhau = PasswordPolicy.MatKhauTuCccd(nguoiThue.CCCD);
            if (string.IsNullOrEmpty(tenDangNhap) || matKhau == null)
                return "Khách chưa có tài khoản đăng nhập vì thiếu số điện thoại hoặc CCCD.";
            if (await _store.ExistsActiveUsernameAsync(tenDangNhap, cancellationToken))
                return $"Khách chưa có tài khoản đăng nhập vì {tenDangNhap} đã là tên đăng nhập của tài khoản khác. Admin tạo tay với tên khác nếu cần.";

            await _store.AddNguoiDungAsync(new NguoiDung
            {
                TenDangNhap = tenDangNhap,
                MatKhauHash = _passwordService.HashPassword(matKhau),
                Role = Role.KhachThue,
                NguoiThueId = nguoiThue.NguoiThueId,
                IsActive = true,
                NgayTao = DateTime.UtcNow,
                IsDeleted = false
            }, cancellationToken);

            return $"Khách đăng nhập bằng số điện thoại {tenDangNhap}, mật khẩu ban đầu là 6 số cuối CCCD.";
        }

        public async Task<ServiceResult> UpdateAsync(int actorId, int id, HopDongReq input)
        {
            var entity = await _store.GetActiveByIdAsync(id);
            if (entity == null) return ServiceResult.NotFound("Không tìm thấy hợp đồng.");

            // Kiểm cả phòng hiện tại và phòng mới gửi lên.
            if (!await CanAccessRoomsAsync(await _access.GetScopeAsync(actorId), entity.PhongTroId, input.PhongTroId))
                return ServiceResult.Forbidden(KhongCoQuyen);

            return ServiceResult.FromTuple(await UpdateCoreAsync(entity, id, input));
        }

        private async Task<(bool IsSuccess, string? ErrorMessage)> UpdateCoreAsync(HopDong entity, int id, HopDongReq input)
        {

            if (entity.TrangThaiHopDong == TrangThaiHopDong.DaKetThuc)
            {
                return (false, "Hợp đồng đã kết thúc (thanh lý hoặc gia hạn), không sửa được.");
            }

            var targetStatus = (TrangThaiHopDong)(int)input.TrangThaiHopDong;
            if (targetStatus == TrangThaiHopDong.DaKetThuc)
            {
                return (false, "Muốn kết thúc hợp đồng, hãy dùng Thanh lý hoặc Gia hạn.");
            }

            if (targetStatus == TrangThaiHopDong.DaHuy)
            {
                if (HopDongCodeChain.IsRenewal(entity.MaHopDong))
                {
                    return (false, "Không hủy được hợp đồng gia hạn.");
                }

                bool hasInvoices = await _store.HasInvoicesAsync(id);
                if (hasInvoices)
                {
                    return (false, "Hợp đồng đã phát sinh hóa đơn, không thể hủy. Hãy dùng Thanh lý hợp đồng.");
                }
            }

            if (entity.TrangThaiHopDong == TrangThaiHopDong.DangHoatDong)
            {
                bool isCoreInfoChanged = input.PhongTroId != entity.PhongTroId ||
                                         input.NguoiThueId != entity.NguoiThueId ||
                                         input.TienThuePhong != entity.TienThuePhong ||
                                         input.TienCocPhong != entity.TienCocPhong ||
                                         input.ThoiDiemBatDau.Date != entity.ThoiDiemBatDau.AddHours(7).Date;

                if (isCoreInfoChanged)
                {
                    return (false, "Không được phép sửa đổi thông tin cốt lõi (Tiền thuê, Tiền cọc, Ngày bắt đầu, Phòng trọ, Người đại diện) của hợp đồng đang hoạt động. Vui lòng kết thúc hợp đồng này và ký hợp đồng mới nếu muốn thay đổi.");
                }
            }

            if (input.ThoiDiemKetThuc.HasValue && input.ThoiDiemKetThuc.Value.Date < input.ThoiDiemBatDau.Date)
                return (false, "Ngày kết thúc không được trước ngày bắt đầu.");

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                if (targetStatus == TrangThaiHopDong.DangHoatDong && entity.TrangThaiHopDong != TrangThaiHopDong.DangHoatDong)
                {
                    await _store.LockRoomForContractAsync(entity.PhongTroId);
                    if (await _store.IsTenantActiveInAnotherContractAsync(entity.NguoiThueId, id))
                        return (false, "Người đại diện của hợp đồng này hiện đang đứng tên một hợp đồng hoạt động khác.");
                    if (await _store.IsRoomRentedExcludingContractAsync(entity.PhongTroId, id))
                        return (false, "Phòng trọ này hiện đang có một hợp đồng hoạt động khác.");
                    if (await _store.HasActiveReservationAsync(entity.PhongTroId))
                        return (false, PhongDangGiuCho);
                    var loiChongNgay = await KiemTraChongNgayAsync(input, id);
                    if (loiChongNgay != null)
                        return (false, loiChongNgay);
                }

                var kyBiAnhHuong = NgayTraPhongPolicy.KyBiAnhHuong(NgayVn(entity.ThoiDiemKetThuc), NgayVn(input.ThoiDiemKetThuc?.ToUniversalTime()));
                if (kyBiAnhHuong is { } ky && await _store.HasInvoiceFromPeriodAsync(id, ky.Thang, ky.Nam))
                {
                    return (false, NgayTraPhongPolicy.LoiDaCoHoaDon(ky.Thang, ky.Nam));
                }

                if (entity.TrangThaiHopDong != targetStatus)
                {
                    var phong = await _store.GetPhongTroByIdAsync(entity.PhongTroId);
                    if (phong != null)
                    {
                        if (targetStatus == TrangThaiHopDong.DaKetThuc || targetStatus == TrangThaiHopDong.DaHuy)
                        {
                            phong.TrangThai = TrangThaiPhong.Trong;

                            var activeMembers = await _store.GetActiveMembersByHopDongIdAsync(id);
                            foreach (var member in activeMembers)
                            {
                                member.NgayChuyenDi = DateTime.UtcNow;
                            }

                            if (targetStatus == TrangThaiHopDong.DaHuy)
                            {
                                foreach (var dv in await _store.GetActiveServicesByRoomIdsAsync(new[] { entity.PhongTroId }))
                                {
                                    dv.NgayKetThuc = DateTime.UtcNow;
                                }
                            }
                        }
                        else if (targetStatus == TrangThaiHopDong.DangHoatDong)
                        {
                            phong.TrangThai = TrangThaiPhong.DaThue;
                        }
                        phong.NgayCapNhat = DateTime.UtcNow;
                        _store.UpdatePhongTro(phong);
                    }
                }

                if (entity.TrangThaiHopDong != TrangThaiHopDong.DangHoatDong)
                {
                    entity.ThoiDiemBatDau = input.ThoiDiemBatDau.ToUniversalTime();
                }

                entity.ThoiDiemKetThuc = input.ThoiDiemKetThuc?.ToUniversalTime();
                entity.TienCocPhong = input.TienCocPhong;
                entity.TienThuePhong = input.TienThuePhong;
                entity.TrangThaiHopDong = targetStatus;
                entity.NgayCapNhat = DateTime.UtcNow;

                var oldTerms = await _store.GetHopDongDieuKhoansByHopDongIdAsync(id);
                _store.RemoveTerms(oldTerms);

                if (input.DieuKhoanMauIds != null && input.DieuKhoanMauIds.Any())
                {
                    var selectedTerms = await _store.GetActiveTermsByIdsAsync(input.DieuKhoanMauIds);
                    int thutu = 1;
                    var newTerms = selectedTerms.Select(term => new HopDongDieuKhoan
                    {
                        HopDongId = id,
                        TieuDe = term.TieuDe,
                        NoiDung = term.NoiDung,
                        ThuTu = thutu++
                    }).ToList();

                    await _store.AddTermsAsync(newTerms);
                }

                _store.Update(entity);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, string.Empty);
            }
            catch (Exception e)
            {
                await transaction.RollbackAsync();
                string errorDetails = e.InnerException != null ? e.InnerException.Message : e.Message;
                return (false, $"Lỗi hệ thống khi cập nhật hợp đồng: {errorDetails}");
            }
        }

        public async Task<ServiceResult> DeleteAsync(int actorId, int id)
        {
            var entity = await _store.GetActiveByIdAsync(id);
            if (entity == null) return ServiceResult.NotFound("Không tìm thấy hợp đồng.");

            if (!await CanAccessRoomsAsync(await _access.GetScopeAsync(actorId), entity.PhongTroId))
                return ServiceResult.Forbidden(KhongCoQuyen);

            // Chỉ xóa hợp đồng đã hủy (tạo nhầm). Hợp đồng đang hoạt động hoặc đã kết thúc có hóa đơn,
            // sổ thanh toán, cấn trừ cọc và chuỗi gia hạn cần lưu trữ để đối chiếu (người dùng chốt 05/11/2026).
            if (entity.TrangThaiHopDong == TrangThaiHopDong.DangHoatDong)
            {
                return ServiceResult.Fail("Không thể xóa hợp đồng đang trong trạng thái Hoạt động. Chỉ xóa được hợp đồng đã hủy.");
            }
            if (entity.TrangThaiHopDong != TrangThaiHopDong.DaHuy)
            {
                return ServiceResult.Fail("Không thể xóa hợp đồng đã kết thúc vì cần lưu trữ để đối chiếu. Chỉ xóa được hợp đồng đã hủy.");
            }

            entity.IsDeleted = true;
            entity.NgayCapNhat = DateTime.UtcNow;
            _store.Update(entity);

            var thanhViens = await _store.GetActiveMembersByHopDongIdAsync(id);
            foreach (var tv in thanhViens)
            {
                tv.NgayChuyenDi = DateTime.UtcNow;
            }

            bool conHopDongKhac = await _store.IsRoomRentedExcludingContractAsync(entity.PhongTroId, id);
            if (!conHopDongKhac)
            {
                var phong = await _store.GetPhongTroByIdAsync(entity.PhongTroId);
                if (phong != null)
                {
                    phong.TrangThai = TrangThaiPhong.Trong;
                    phong.NgayCapNhat = DateTime.UtcNow;
                    _store.UpdatePhongTro(phong);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<HopDongPrintRes?> GetPrintDataAsync(int actorId, int id)
        {
            var scope = await _access.GetScopeAsync(actorId);
            var data = scope == null ? null : await _store.GetPrintDataAsync(id);
            if (data == null || !scope!.CanAccessBranch(data.ChiNhanhId)) return null;

            data.NgayIn = _timeProvider.GetUtcNow().UtcDateTime.AddHours(7).Date;
            return data;
        }

        public async Task<IReadOnlyList<HopDongRes>> GetHopDongsByNguoiThueIdAsync(int nguoiThueId)
        {
            var hopDongs = await _store.GetHopDongsByNguoiThueIdAsync(nguoiThueId);
            return hopDongs.Select(h => new HopDongRes
            {
                HopDongId = h.HopDongId,
                MaHopDong = h.MaHopDong,
                PhongTroId = h.PhongTroId,
                SoPhong = h.PhongTro?.SoPhong ?? "",
                TenChiNhanh = h.PhongTro?.ChiNhanh?.TenChiNhanh ?? "",
                NguoiThueId = h.NguoiThueId,
                TenNguoiThue = h.NguoiThue?.HoVaTen ?? "",
                ThoiDiemBatDau = h.ThoiDiemBatDau,
                ThoiDiemKetThuc = h.ThoiDiemKetThuc,
                TienCocPhong = h.TienCocPhong,
                TienThuePhong = h.TienThuePhong,
                TrangThaiHopDong = (QuanLyChoThuePhongTroWeb.Application.Common.Enums.AppTrangThaiHopDong)(int)h.TrangThaiHopDong,
                NgayTao = h.NgayTao,
                NgayCapNhat = h.NgayCapNhat
            }).ToList();
        }

        public async Task<HopDongKhachThueDetailDto?> GetChiTietHopDongKhachThueAsync(int id, int nguoiThueId)
        {
            return await _store.GetChiTietHopDongKhachThueAsync(id, nguoiThueId);
        }
    }
}
