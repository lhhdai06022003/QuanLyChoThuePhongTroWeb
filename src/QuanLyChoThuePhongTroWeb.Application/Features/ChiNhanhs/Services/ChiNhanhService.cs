using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using QuanLyChoThuePhongTroWeb.Application.Abstractions.Persistence;
using QuanLyChoThuePhongTroWeb.Application.Features.ChiNhanhs.DTOs;
using QuanLyChoThuePhongTroWeb.Application.Features.ChiNhanhs.Persistence;
using QuanLyChoThuePhongTroWeb.Domain.Entities;

namespace QuanLyChoThuePhongTroWeb.Application.Features.ChiNhanhs.Services
{
    public class ChiNhanhService : IChiNhanhService
    {
        private const int SoGioPhanHoiToiThieu = 1;
        private const int SoGioPhanHoiToiDa = 168;
        private const int SoGioPhanHoiMacDinh = 24;
        private const string LoiSoGio = "Số giờ phản hồi hóa đơn phải là số nguyên từ 1 đến 168.";

        private readonly IChiNhanhStore _store;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ChiNhanhService> _logger;

        public ChiNhanhService(
            IChiNhanhStore store,
            IUnitOfWork unitOfWork,
            ILogger<ChiNhanhService> logger)
        {
            _store = store;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        private static ChiNhanhRes MapToRes(ChiNhanh entity)
        {
            return new ChiNhanhRes
            {
                ChiNhanhId = entity.ChiNhanhId,
                MaChiNhanh = entity.MaChiNhanh,
                TenChiNhanh = entity.TenChiNhanh,
                DiaChi = entity.DiaChi,
                MoTa = entity.MoTa,
                SoDienThoai = entity.SoDienThoai,
                NgayTao = entity.NgayTao,
                SoGioPhanHoiHoaDon = entity.SoGioPhanHoiHoaDon
            };
        }

        public async Task<IEnumerable<ChiNhanhRes>> DanhSachChiNhanh()
        {
            var list = await _store.GetAllActiveAsync();
            return list.Select(MapToRes);
        }

        public async Task<ChiNhanhRes?> GetChiNhanh(int id)
        {
            var entity = await _store.GetByIdAsync(id);
            return entity == null ? null : MapToRes(entity);
        }

        public async Task<(bool IsSuccess, string Message)> ThemChiNhanhMoi(ChiNhanhReq req)
        {
            if (req.SoGioPhanHoiHoaDon.HasValue
                && (req.SoGioPhanHoiHoaDon.Value < SoGioPhanHoiToiThieu || req.SoGioPhanHoiHoaDon.Value > SoGioPhanHoiToiDa))
            {
                return (false, LoiSoGio);
            }

            try
            {
                string normMa = (req.MaChiNhanh ?? string.Empty).Trim().ToUpper();
                bool isDuplicateMa = await _store.ExistsMaAsync(normMa, req.ChiNhanhId);
                if (isDuplicateMa)
                {
                    return (false, "Mã chi nhánh đã tồn tại trong hệ thống!");
                }

                // Mã của chi nhánh đã xóa dùng lại được: đổi mã của dòng đã xóa để nhả mã (không khôi phục chi nhánh cũ kèm phòng cũ).
                var daXoa = await _store.GetDeletedByMaAsync(normMa);
                if (daXoa != null)
                {
                    daXoa.MaChiNhanh = $"#{daXoa.ChiNhanhId}";
                    daXoa.NgayCapNhat = DateTime.UtcNow;
                    _store.Update(daXoa);
                }

                if (req.ChiNhanhId == 0)
                {
                    var entity = new ChiNhanh
                    {
                        MaChiNhanh = normMa,
                        TenChiNhanh = req.TenChiNhanh,
                        DiaChi = req.DiaChi,
                        SoDienThoai = req.SoDienThoai,
                        MoTa = req.MoTa,
                        SoGioPhanHoiHoaDon = req.SoGioPhanHoiHoaDon ?? SoGioPhanHoiMacDinh,
                        NgayTao = DateTime.UtcNow,
                        IsDeleted = false
                    };
                    _store.Add(entity);
                    await _unitOfWork.SaveChangesAsync();
                    return (true, "Thêm chi nhánh thành công!");
                }
                else
                {
                    var existing = await _store.GetByIdAsync(req.ChiNhanhId);
                    if (existing == null || existing.IsDeleted)
                    {
                        return (false, "Lỗi: Không tìm thấy chi nhánh hoặc đã bị xóa!");
                    }

                    existing.MaChiNhanh = normMa;
                    existing.TenChiNhanh = req.TenChiNhanh;
                    existing.DiaChi = req.DiaChi;
                    existing.SoDienThoai = req.SoDienThoai;
                    existing.MoTa = req.MoTa;
                    if (req.SoGioPhanHoiHoaDon.HasValue)
                    {
                        existing.SoGioPhanHoiHoaDon = req.SoGioPhanHoiHoaDon.Value;
                    }
                    existing.NgayCapNhat = DateTime.UtcNow;

                    _store.Update(existing);
                    await _unitOfWork.SaveChangesAsync();
                    return (true, "Cập nhật chi nhánh thành công!");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi hệ thống khi thêm/cập nhật chi nhánh. Mã: {MaChiNhanh}, Tên: {TenChiNhanh}", req.MaChiNhanh, req.TenChiNhanh);
                return (false, "Lỗi hệ thống khi lưu thông tin chi nhánh.");
            }
        }

        public async Task<(bool IsSuccess, string Message)> XoaChiNhanh(int id)
        {
            try
            {
                var chiNhanh = await _store.GetByIdAsync(id);
                if (chiNhanh == null || chiNhanh.IsDeleted)
                {
                    return (false, "Không tìm thấy chi nhánh để xóa!");
                }

                if (await _store.HasActiveContractsAsync(id))
                {
                    return (false, "Không thể xóa chi nhánh còn hợp đồng đang hoạt động. Hãy thanh lý các hợp đồng trước.");
                }

                if (await _store.HasActiveReservationsAsync(id))
                {
                    return (false, "Không thể xóa chi nhánh còn phòng đang giữ chỗ cho khách đã nộp tiền.");
                }

                chiNhanh.IsDeleted = true;
                chiNhanh.NgayCapNhat = DateTime.UtcNow;

                _store.Update(chiNhanh);
                await _unitOfWork.SaveChangesAsync();
                return (true, "Đã xóa chi nhánh thành công!");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi hệ thống khi xóa chi nhánh ID: {Id}", id);
                return (false, "Lỗi hệ thống khi xóa chi nhánh.");
            }
        }
    }
}
