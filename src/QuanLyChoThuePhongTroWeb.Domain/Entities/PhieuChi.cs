using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using QuanLyChoThuePhongTroWeb.Domain.Enums;

namespace QuanLyChoThuePhongTroWeb.Domain.Entities
{
    // Một lần chi tiền vận hành nhà trọ (spec so-chi-phi §3.1). Hoàn cọc, hoàn giữ chỗ không ghi ở đây.
    [Table("phieu_chi")]
    public class PhieuChi
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PhieuChiId { get; set; }

        // PC-{MaChiNhanh}-{yyMM}-{seq}; chỉ để hiển thị, không unique ở DB.
        public string MaPhieu { get; set; } = string.Empty;

        public int ChiNhanhId { get; set; }
        [ForeignKey("ChiNhanhId")]
        public ChiNhanh ChiNhanh { get; set; } = null!;

        public int? PhongTroId { get; set; }
        [ForeignKey("PhongTroId")]
        public PhongTro? PhongTro { get; set; }

        public DanhMucChiPhi DanhMuc { get; set; }

        public decimal SoTien { get; set; }

        // UTC; Web đổi từ giờ Việt Nam qua VietnamTime.
        public DateTime NgayChi { get; set; }

        [MaxLength(500)]
        public string NoiDung { get; set; } = string.Empty;

        public HinhThucChi HinhThucChi { get; set; }

        public string? AnhChungTuUrl { get; set; }
        public string? AnhChungTuPublicId { get; set; }

        // Phiếu ghi từ gợi ý sự cố; mỗi sự cố tối đa một phiếu còn hiệu lực (unique index có lọc).
        public int? YeuCauSuCoId { get; set; }
        [ForeignKey("YeuCauSuCoId")]
        public YeuCauSuCo? YeuCauSuCo { get; set; }

        public int NguoiTaoId { get; set; }
        [ForeignKey("NguoiTaoId")]
        public NguoiDung NguoiTao { get; set; } = null!;
        public DateTime NgayTao { get; set; }

        public int? NguoiSuaId { get; set; }
        [ForeignKey("NguoiSuaId")]
        public NguoiDung? NguoiSua { get; set; }
        public DateTime? NgaySua { get; set; }
        public string? LyDoSua { get; set; }

        public bool IsDeleted { get; set; }
        public int? NguoiHuyId { get; set; }
        [ForeignKey("NguoiHuyId")]
        public NguoiDung? NguoiHuy { get; set; }
        public DateTime? NgayHuy { get; set; }
        public string? LyDoHuy { get; set; }

        // Hủy = xóa mềm, bắt buộc lý do; không xóa ảnh chứng từ để còn đối chiếu (spec §5.2).
        public void Huy(int nguoiHuyId, string lyDo, DateTime nowUtc)
        {
            if (IsDeleted)
            {
                throw new InvalidOperationException("Phiếu chi đã bị hủy trước đó.");
            }

            if (string.IsNullOrWhiteSpace(lyDo))
            {
                throw new ArgumentException("Lý do hủy phiếu chi là bắt buộc.", nameof(lyDo));
            }

            IsDeleted = true;
            NguoiHuyId = nguoiHuyId;
            LyDoHuy = lyDo.Trim();
            NgayHuy = nowUtc;
        }
    }
}
