using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Security;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using QuanLyChoThuePhongTroWeb.Application.Common.Security;
using QuanLyChoThuePhongTroWeb.Application.Features.DichVus.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.DichVus.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;

namespace QuanLyChoThuePhongTroWeb.Application.Features.DichVus.Services
{
    public class DichVuService : IDichVuService
    {
        private const string KhongCoQuyenBangGia = "Bạn không có quyền thiết lập bảng giá dịch vụ tại chi nhánh này.";

        private readonly IDichVuStore _store;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmployeeAccessService _access;

        public DichVuService(IDichVuStore store, IUnitOfWork unitOfWork, IEmployeeAccessService access)
        {
            _store = store;
            _unitOfWork = unitOfWork;
            _access = access;
        }


        private async Task<bool> IsAdminAsync(int actorId)
        {
            return (await _access.GetScopeAsync(actorId))?.IsAdmin == true;
        }

        public async Task<ServiceResult> CreateDichVuAsync(int actorId, DichVuReq input)
        {
            return await IsAdminAsync(actorId) ? ServiceResult.FromTuple(await CreateDichVuCoreAsync(input)) : ServiceResult.Forbidden("Chỉ Admin được thêm dịch vụ hệ thống.");
        }

        public async Task<ServiceResult> UpdateDichVuAsync(int actorId, int id, DichVuReq input)
        {
            return await IsAdminAsync(actorId) ? ServiceResult.FromTuple(await UpdateDichVuCoreAsync(id, input)) : ServiceResult.Forbidden("Chỉ Admin được sửa dịch vụ hệ thống.");
        }

        public async Task<ServiceResult> DeleteDichVuAsync(int actorId, int id)
        {
            return await IsAdminAsync(actorId) ? ServiceResult.FromTuple(await DeleteDichVuCoreAsync(id)) : ServiceResult.Forbidden("Chỉ Admin được xóa dịch vụ hệ thống.");
        }

        public async Task<DataTableResponse<DichVuRes>> GetDanhSachDichVuAsync(DataTableRequest request)
        {
            return await _store.GetPagedDichVuAsync(request);
        }

        public async Task<DichVuRes?> GetDichVuByIdAsync(int id)
        {
            var dv = await _store.GetDichVuByIdAsync(id);
            if (dv == null) return null;
            return new DichVuRes { DichVuId = dv.DichVuId, TenDichVu = dv.TenDichVu, DonVi = dv.DonVi, GhiChu = dv.GhiChu };
        }

        private async Task<(bool IsSuccess, string? ErrorMessage)> CreateDichVuCoreAsync(DichVuReq input)
        {
            bool exists = await _store.ExistsDichVuNameAsync(input.TenDichVu);
            if (exists) return (false, "Tên dịch vụ đã tồn tại.");

            var dv = new DichVu
            {
                TenDichVu = input.TenDichVu,
                DonVi = input.DonVi,
                GhiChu = input.GhiChu
            };
            _store.AddDichVu(dv);
            await _unitOfWork.SaveChangesAsync();
            return (true, null);
        }

        private async Task<(bool IsSuccess, string? ErrorMessage)> UpdateDichVuCoreAsync(int id, DichVuReq input)
        {
            var dv = await _store.GetDichVuByIdAsync(id);
            if (dv == null) return (false, "Không tìm thấy dịch vụ.");

            bool exists = await _store.ExistsDichVuNameAsync(input.TenDichVu, id);
            if (exists) return (false, "Tên dịch vụ đã tồn tại.");

            dv.TenDichVu = input.TenDichVu;
            dv.DonVi = input.DonVi;
            dv.GhiChu = input.GhiChu;
            dv.NgayCapNhat = DateTime.UtcNow;

            _store.UpdateDichVu(dv);
            await _unitOfWork.SaveChangesAsync();
            return (true, null);
        }

        private async Task<(bool IsSuccess, string? ErrorMessage)> DeleteDichVuCoreAsync(int id)
        {
            var dv = await _store.GetDichVuByIdAsync(id);
            if (dv == null) return (false, "Không tìm thấy dịch vụ.");

            // Check if any active Branch Service exists
            bool inUse = await _store.IsDichVuInUseAsync(id);
            if (inUse) return (false, "Dịch vụ đang được sử dụng ở chi nhánh. Vui lòng xóa bảng giá trước.");

            dv.IsDeleted = true;
            dv.NgayCapNhat = DateTime.UtcNow;

            _store.UpdateDichVu(dv);
            await _unitOfWork.SaveChangesAsync();
            return (true, null);
        }

        public async Task<DataTableResponse<DichVuChiNhanhRes>> GetDanhSachDichVuChiNhanhAsync(int actorId, DataTableRequest request, int chiNhanhId)
        {
            var scope = await _access.GetScopeAsync(actorId);
            if (scope == null || (chiNhanhId > 0 && !scope.CanAccessBranch(chiNhanhId)))
            {
                return new DataTableResponse<DichVuChiNhanhRes> { draw = request.Draw };
            }

            return await _store.GetPagedDichVuChiNhanhAsync(request, chiNhanhId, scope.AllowedBranchIds);
        }

        public async Task<DichVuChiNhanhRes?> GetDichVuChiNhanhByIdAsync(int actorId, int id)
        {
            var scope = await _access.GetScopeAsync(actorId);
            var dcn = scope == null ? null : await _store.GetDichVuChiNhanhByIdAsync(id);
            if (dcn == null || !scope!.CanAccessBranch(dcn.ChiNhanhId)) return null;

            return new DichVuChiNhanhRes
            {
                DichVuChiNhanhId = dcn.DichVuChiNhanhId,
                ChiNhanhId = dcn.ChiNhanhId,
                TenChiNhanh = dcn.ChiNhanh.TenChiNhanh,
                DichVuId = dcn.DichVuId,
                TenDichVu = dcn.DichVu.TenDichVu,
                GiaDichVu = dcn.GiaDichVu,
                MacDinh = dcn.MacDinh
            };
        }

        public async Task<ServiceResult> CreateDichVuChiNhanhAsync(int actorId, DichVuChiNhanhReq input)
        {
            var scope = await _access.GetScopeAsync(actorId);
            if (scope == null || !scope.CanAccessBranch(input.ChiNhanhId))
                return ServiceResult.Forbidden(KhongCoQuyenBangGia);

            return ServiceResult.FromTuple(await CreateDichVuChiNhanhCoreAsync(input));
        }

        private async Task<(bool IsSuccess, string? ErrorMessage)> CreateDichVuChiNhanhCoreAsync(DichVuChiNhanhReq input)
        {
            bool exists = await _store.ExistsDichVuChiNhanhAsync(input.ChiNhanhId, input.DichVuId);
            if (exists) return (false, "Dịch vụ này đã được cài đặt giá cho chi nhánh đã chọn.");

            // Đã từng có rồi xóa thì khôi phục dòng cũ (chỉ mục duy nhất tính cả dòng đã xóa). Phòng nào dùng tiếp phải đăng ký lại.
            var daXoa = await _store.GetDeletedDichVuChiNhanhAsync(input.ChiNhanhId, input.DichVuId);
            if (daXoa != null)
            {
                await DongDangKyAsync(daXoa.DichVuChiNhanhId, daXoa.NgayCapNhat ?? DateTime.UtcNow);
                daXoa.IsDeleted = false;
                daXoa.GiaDichVu = input.GiaDichVu;
                daXoa.MacDinh = input.MacDinh;
                daXoa.NgayCapNhat = DateTime.UtcNow;
                _store.UpdateDichVuChiNhanh(daXoa);
                await _unitOfWork.SaveChangesAsync();
                return (true, null);
            }

            var dcn = new DichVuChiNhanh
            {
                ChiNhanhId = input.ChiNhanhId,
                DichVuId = input.DichVuId,
                GiaDichVu = input.GiaDichVu,
                MacDinh = input.MacDinh
            };
            _store.AddDichVuChiNhanh(dcn);
            await _unitOfWork.SaveChangesAsync();
            return (true, null);
        }

        public async Task<ServiceResult> UpdateDichVuChiNhanhAsync(int actorId, int id, DichVuChiNhanhReq input)
        {
            var dcn = await _store.GetDichVuChiNhanhByIdAsync(id);
            if (dcn == null) return ServiceResult.NotFound("Không tìm thấy bảng giá dịch vụ.");

            // Kiểm cả chi nhánh hiện tại và chi nhánh mới: không được chuyển dòng giá sang chi nhánh khác.
            var scope = await _access.GetScopeAsync(actorId);
            if (scope == null || !scope.CanAccessBranch(dcn.ChiNhanhId) || !scope.CanAccessBranch(input.ChiNhanhId))
                return ServiceResult.Forbidden(KhongCoQuyenBangGia);

            return ServiceResult.FromTuple(await UpdateDichVuChiNhanhCoreAsync(dcn, id, input));
        }

        private async Task<(bool IsSuccess, string? ErrorMessage)> UpdateDichVuChiNhanhCoreAsync(DichVuChiNhanh dcn, int id, DichVuChiNhanhReq input)
        {

            bool exists = await _store.ExistsDichVuChiNhanhAsync(input.ChiNhanhId, input.DichVuId, id);
            if (exists) return (false, "Dịch vụ này đã được cài đặt giá cho chi nhánh đã chọn.");

            if ((dcn.ChiNhanhId != input.ChiNhanhId || dcn.DichVuId != input.DichVuId)
                && await _store.GetDeletedDichVuChiNhanhAsync(input.ChiNhanhId, input.DichVuId) != null)
                return (false, "Dịch vụ này đã có bảng giá đã xóa ở chi nhánh đã chọn. Hãy thêm mới bảng giá thay vì sửa dòng này.");

            dcn.ChiNhanhId = input.ChiNhanhId;
            dcn.DichVuId = input.DichVuId;
            dcn.GiaDichVu = input.GiaDichVu;
            dcn.MacDinh = input.MacDinh;
            dcn.NgayCapNhat = DateTime.UtcNow;

            _store.UpdateDichVuChiNhanh(dcn);
            await _unitOfWork.SaveChangesAsync();
            return (true, null);
        }

        public async Task<ServiceResult> DeleteDichVuChiNhanhAsync(int actorId, int id)
        {
            var dcn = await _store.GetDichVuChiNhanhByIdAsync(id);
            if (dcn == null) return ServiceResult.NotFound("Không tìm thấy bảng giá dịch vụ.");

            var scope = await _access.GetScopeAsync(actorId);
            if (scope == null || !scope.CanAccessBranch(dcn.ChiNhanhId))
                return ServiceResult.Forbidden(KhongCoQuyenBangGia);

            // Đóng đăng ký của các phòng: phần đã dùng vẫn tính, từ sau hôm nay không tính nữa.
            await DongDangKyAsync(id, DateTime.UtcNow);
            dcn.IsDeleted = true;
            dcn.NgayCapNhat = DateTime.UtcNow;
            _store.UpdateDichVuChiNhanh(dcn);
            await _unitOfWork.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        private async Task DongDangKyAsync(int dichVuChiNhanhId, DateTime ketThucUtc)
        {
            foreach (var dk in await _store.GetOpenDangKyByBangGiaAsync(dichVuChiNhanhId))
            {
                dk.NgayKetThuc = ketThucUtc;
            }
        }

        // ===== ĐĂNG KÝ DỊCH VỤ CHO PHÒNG =====

        public async Task<List<DichVuChiNhanhWithDangKyRes>?> GetDichVuVaDangKyCuaPhongAsync(int actorId, int phongTroId)
        {
            var scope = await _access.GetScopeAsync(actorId);
            var phong = scope == null ? null : await _store.GetPhongTroByIdAsync(phongTroId);
            if (phong == null || !scope!.CanAccessBranch(phong.ChiNhanhId)) return null;

            int chiNhanhId = phong.ChiNhanhId;

            var dichVuChiNhanhs = await _store.GetActiveDichVuChiNhanhsAsync(chiNhanhId);
            var dangKys = await _store.GetActiveDangKyDichVusAsync(phongTroId);

            // Đăng ký lần đầu thì tính từ ngày vào ở; đăng ký thêm (hoặc đăng ký lại sau khi ngừng) tính từ hôm nay,
            // nếu không khách ở lâu sẽ bị tính cả những ngày chưa dùng.
            var hopDong = await _store.GetHopDongDangOAsync(phongTroId);
            var goiY = hopDong is { DaTungDangKy: false } moi ? moi.BatDauUtc : DateTime.UtcNow;

            var result = dichVuChiNhanhs.Select(dcn =>
            {
                var dk = dangKys.FirstOrDefault(d => d.DichVuChiNhanhId == dcn.DichVuChiNhanhId);
                return new DichVuChiNhanhWithDangKyRes
                {
                    DichVuChiNhanhId = dcn.DichVuChiNhanhId,
                    TenDichVu = dcn.DichVu.TenDichVu,
                    DonVi = dcn.DichVu.DonVi,
                    GiaDichVu = dcn.GiaDichVu,
                    MacDinh = dcn.MacDinh,
                    IsSelected = dk != null,
                    SoLuong = dk?.SoLuong ?? 1,
                    DangKyDichVuId = dk?.DangKyDichVuId,
                    NgayBatDau = dk?.NgayBatDau,
                    NgayBatDauGoiY = goiY,
                    NgayVaoO = hopDong?.BatDauUtc
                };
            }).OrderByDescending(x => x.MacDinh).ThenBy(x => x.TenDichVu).ToList();

            return result;
        }

        public async Task<ServiceResult> LuuDangKyDichVuAsync(int actorId, DangKyDichVuReq input)
        {
            var phong = await _store.GetPhongTroByIdAsync(input.PhongTroId);
            if (phong == null) return ServiceResult.NotFound("Phòng trọ không tồn tại.");

            var scope = await _access.GetScopeAsync(actorId);
            if (scope == null || !scope.CanAccessBranch(phong.ChiNhanhId))
                return ServiceResult.Forbidden("Bạn không có quyền đăng ký dịch vụ cho phòng tại chi nhánh này.");

            // Dịch vụ được chọn phải là bảng giá đang dùng của đúng chi nhánh chứa phòng (áp dụng cả Admin).
            var bangGiaCuaChiNhanh = (await _store.GetActiveDichVuChiNhanhsAsync(phong.ChiNhanhId))
                .Select(x => x.DichVuChiNhanhId)
                .ToHashSet();
            if (input.DichVus.Any(x => x.IsSelected && !bangGiaCuaChiNhanh.Contains(x.DichVuChiNhanhId)))
                return ServiceResult.Fail("Có dịch vụ không thuộc bảng giá của chi nhánh chứa phòng.");

            var (loi, daDoi) = await LuuDangKyDichVuCoreAsync(input);
            if (loi != null) return ServiceResult.Fail(loi);

            // Hóa đơn chỉ lấy dịch vụ lúc phát sinh, nên phải nhắc khi phòng còn bản nháp. Data = lời nhắc, null khi không cần.
            var kyNhap = daDoi ? await _store.GetKyHoaDonNhapAsync(input.PhongTroId) : Array.Empty<(int Thang, int Nam)>();
            return ServiceResult.Ok("Đăng ký dịch vụ thành công!", kyNhap.Count == 0 ? null
                : $"Hóa đơn nháp tháng {string.Join(", ", kyNhap.Select(k => $"{k.Thang}/{k.Nam}"))} của phòng chưa đổi theo. Vào Quản lý hóa đơn, bấm Tính lại trên bản nháp đó.");
        }

        private async Task<(string? Loi, bool DaDoi)> LuuDangKyDichVuCoreAsync(DangKyDichVuReq input)
        {
            var daDoi = false;

            using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var activeDangKys = await _store.GetActiveDangKyDichVusAsync(input.PhongTroId);

                foreach (var item in input.DichVus)
                {
                    var existing = activeDangKys.FirstOrDefault(x => x.DichVuChiNhanhId == item.DichVuChiNhanhId);

                    if (item.IsSelected)
                    {
                        int targetQty = item.SoLuong > 0 ? item.SoLuong : 1;
                        DateTime targetStart = item.NgayBatDau.HasValue
                            ? DateTime.SpecifyKind(item.NgayBatDau.Value, DateTimeKind.Utc)
                            : DateTime.UtcNow;

                        if (existing != null)
                        {
                            if (existing.SoLuong != targetQty)
                            {
                                daDoi = true;
                                // Form luôn gửi lại ngày bắt đầu đang lưu: giữ nguyên ngày đó nghĩa là đổi số lượng từ hôm nay,
                                // chọn ngày muộn hơn là đổi từ ngày đó, chọn ngày sớm hơn là sửa lại cả đăng ký.
                                var ngayCuVn = existing.NgayBatDau.AddHours(7).Date;
                                var homNayVn = DateTime.UtcNow.AddHours(7).Date;
                                var ngayChonVn = item.NgayBatDau?.Date ?? ngayCuVn;
                                var apDungTu = ngayChonVn == ngayCuVn && homNayVn > ngayCuVn ? homNayVn : ngayChonVn;

                                if (apDungTu <= ngayCuVn)
                                {
                                    existing.SoLuong = targetQty;
                                    existing.NgayBatDau = DateTime.SpecifyKind(apDungTu, DateTimeKind.Utc);
                                }
                                else
                                {
                                    existing.NgayKetThuc = DateTime.SpecifyKind(apDungTu.AddDays(-1), DateTimeKind.Utc);
                                    _store.AddDangKyDichVu(new DangKyDichVu
                                    {
                                        PhongTroId = input.PhongTroId,
                                        DichVuChiNhanhId = item.DichVuChiNhanhId,
                                        SoLuong = targetQty,
                                        NgayBatDau = DateTime.SpecifyKind(apDungTu, DateTimeKind.Utc)
                                    });
                                }
                            }
                            else
                            {
                                if (item.NgayBatDau.HasValue)
                                {
                                    daDoi |= existing.NgayBatDau.AddHours(7).Date != item.NgayBatDau.Value.Date;
                                    existing.NgayBatDau = targetStart;
                                }
                            }
                        }
                        else
                        {
                            daDoi = true;
                            _store.AddDangKyDichVu(new DangKyDichVu
                            {
                                PhongTroId = input.PhongTroId,
                                DichVuChiNhanhId = item.DichVuChiNhanhId,
                                SoLuong = targetQty,
                                NgayBatDau = targetStart
                            });
                        }
                    }
                    else
                    {
                        if (existing != null)
                        {
                            daDoi = true;
                            existing.NgayKetThuc = DateTime.UtcNow;
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return (null, daDoi);
            }
            catch (Exception e)
            {
                await transaction.RollbackAsync();
                string errorDetails = e.InnerException != null ? e.InnerException.Message : e.Message;
                return ($"Lỗi hệ thống: {errorDetails}", false);
            }
        }
    }
}
