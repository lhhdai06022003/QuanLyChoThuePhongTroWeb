using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Domain.Entities
{
    [Table("dich_vu_dien_nuoc_cua_phong")]
    public class DichVuDienNuocCuaPhong
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DichVuDienNuocCuaPhongId { get; set; }
        public int PhongTroId { get; set; }
        [ForeignKey("PhongTroId")]
        public PhongTro PhongTro { get; set; }
        public int Thang { get; set; }
        public int Nam { get; set; }
        public decimal ChiSoDienCu { get; set; }
        public decimal ChiSoDienMoi { get; set; }
        public decimal DonGiaDien { get; set; }

        public decimal ChiSoNuocCu { get; set; }
        public decimal ChiSoNuocMoi { get; set; }
        public decimal DonGiaNuoc { get; set; }

        public TrangThaiGhiNhan TrangThaiGhiNhan { get; set; } = TrangThaiGhiNhan.Nhap;
        public int? NguoiTaoId { get; set; }
        public int? NguoiDuyetId { get; set; }
        public DateTime? NgayDuyet { get; set; }
        public string? GhiChuDuyet { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.UtcNow;
        public DateTime? NgayCapNhat { get; set; }
        public bool IsDeleted { get; set; } = false;

        public ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();
        public ICollection<AnhChiSoDongHo> AnhChiSoDongHos { get; set; } = new List<AnhChiSoDongHo>();

        public void GuiDuyet()
        {
            if (TrangThaiGhiNhan != TrangThaiGhiNhan.Nhap && TrangThaiGhiNhan != TrangThaiGhiNhan.TuChoi)
            {
                throw new InvalidOperationException($"Không thể gửi duyệt từ trạng thái {TrangThaiGhiNhan}.");
            }

            TrangThaiGhiNhan = TrangThaiGhiNhan.ChoDuyet;
            NgayCapNhat = DateTime.UtcNow;
        }

        public void Duyet(int nguoiDuyetId, string? ghiChu = null)
        {
            if (TrangThaiGhiNhan != TrangThaiGhiNhan.ChoDuyet)
            {
                throw new InvalidOperationException($"Chỉ có thể duyệt khi ở trạng thái {TrangThaiGhiNhan.ChoDuyet}.");
            }

            TrangThaiGhiNhan = TrangThaiGhiNhan.DaDuyet;
            NguoiDuyetId = nguoiDuyetId;
            NgayDuyet = DateTime.UtcNow;
            GhiChuDuyet = ghiChu;
            NgayCapNhat = DateTime.UtcNow;
        }

        public void DuyetLai(int nguoiDuyetId, string? ghiChu = null)
        {
            if (TrangThaiGhiNhan != TrangThaiGhiNhan.DaDuyet)
            {
                throw new InvalidOperationException($"Chỉ có thể duyệt lại khi ở trạng thái {TrangThaiGhiNhan.DaDuyet}.");
            }

            if (nguoiDuyetId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(nguoiDuyetId), "Người duyệt không hợp lệ.");
            }

            NguoiDuyetId = nguoiDuyetId;
            NgayDuyet = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                GhiChuDuyet = ghiChu;
            }
            NgayCapNhat = DateTime.UtcNow;
        }

        public void TuChoi(int nguoiDuyetId, string lyDo)
        {
            if (string.IsNullOrWhiteSpace(lyDo))
            {
                throw new ArgumentException("Lý do từ chối không được để trống.", nameof(lyDo));
            }

            if (TrangThaiGhiNhan != TrangThaiGhiNhan.ChoDuyet)
            {
                throw new InvalidOperationException($"Chỉ có thể từ chối khi ở trạng thái {TrangThaiGhiNhan.ChoDuyet}.");
            }

            TrangThaiGhiNhan = TrangThaiGhiNhan.TuChoi;
            NguoiDuyetId = nguoiDuyetId;
            NgayDuyet = DateTime.UtcNow;
            GhiChuDuyet = lyDo;
            NgayCapNhat = DateTime.UtcNow;
        }

        public void CapNhatChiSo(decimal chiSoDienMoi, decimal chiSoNuocMoi)
        {
            if (chiSoDienMoi < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chiSoDienMoi), "Chỉ số điện mới không được âm.");
            }

            if (chiSoNuocMoi < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chiSoNuocMoi), "Chỉ số nước mới không được âm.");
            }

            if (chiSoDienMoi < ChiSoDienCu)
            {
                throw new InvalidOperationException("Chỉ số điện mới không được nhỏ hơn chỉ số điện cũ.");
            }

            if (chiSoNuocMoi < ChiSoNuocCu)
            {
                throw new InvalidOperationException("Chỉ số nước mới không được nhỏ hơn chỉ số nước cũ.");
            }

            ChiSoDienMoi = chiSoDienMoi;
            ChiSoNuocMoi = chiSoNuocMoi;
            NgayCapNhat = DateTime.UtcNow;
        }

        // Kỳ bắt đầu theo dõi: chỉ số cũ là số đọc trên đồng hồ đầu kỳ, không lấy từ kỳ trước.
        // Chỉ số mới được kiểm "mới ≥ cũ" khi gọi CapNhatChiSo ngay sau đó.
        public void DatChiSoDauKy(decimal chiSoDienDauKy, decimal chiSoNuocDauKy)
        {
            if (chiSoDienDauKy < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chiSoDienDauKy), "Chỉ số điện đầu kỳ không được âm.");
            }

            if (chiSoNuocDauKy < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chiSoNuocDauKy), "Chỉ số nước đầu kỳ không được âm.");
            }

            ChiSoDienCu = chiSoDienDauKy;
            ChiSoNuocCu = chiSoNuocDauKy;
            NgayCapNhat = DateTime.UtcNow;
        }

        // Đổi đồng hồ hoặc quay vòng: chỉ đặt lại mốc (Cũ) và số hiện tại (Mới) của một loại đồng hồ, giữ nguyên loại còn lại.
        public void DatLaiMocDongHo(LoaiDongHo loai, decimal moc, decimal moi)
        {
            if (moc < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(moc), "Mốc chỉ số không được âm.");
            }

            if (moi < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(moi), "Chỉ số mới không được âm.");
            }

            if (moi < moc)
            {
                throw new InvalidOperationException("Chỉ số mới không được nhỏ hơn mốc chỉ số.");
            }

            if (loai == LoaiDongHo.Dien)
            {
                ChiSoDienCu = moc;
                ChiSoDienMoi = moi;
            }
            else
            {
                ChiSoNuocCu = moc;
                ChiSoNuocMoi = moi;
            }

            NgayCapNhat = DateTime.UtcNow;
        }
    }
}
