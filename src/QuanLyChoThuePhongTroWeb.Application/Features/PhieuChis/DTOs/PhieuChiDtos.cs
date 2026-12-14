using System;

namespace QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs
{
    // Bộ lọc thô từ Web (chưa kiểm). Tháng/năm theo giờ Việt Nam; trống hoặc sai thì lấy tháng hiện tại.
    public sealed class PhieuChiLocReq
    {
        public int ChiNhanhId { get; init; }      // 0 = mọi chi nhánh trong phạm vi
        public int? Thang { get; init; }
        public int? Nam { get; init; }
        public int? DanhMuc { get; init; }        // null hoặc giá trị lạ = mọi danh mục
        public string? TuKhoa { get; init; }      // tìm theo nội dung hoặc mã phiếu
        public bool HienPhieuHuy { get; init; }
    }

    // Bộ lọc đã chuẩn hóa cho store. [TuUtc, DenUtc) là ranh giới tháng giờ Việt Nam đổi sang UTC.
    public sealed class PhieuChiLoc
    {
        public int ChiNhanhId { get; init; }
        public DateTime TuUtc { get; init; }
        public DateTime DenUtc { get; init; }
        public DanhMucChiPhi? DanhMuc { get; init; }
        public string? TuKhoa { get; init; }
        public bool HienPhieuHuy { get; init; }
    }

    public class PhieuChiRowDto
    {
        public int PhieuChiId { get; set; }
        public string MaPhieu { get; set; } = string.Empty;
        public DateTime NgayChiUtc { get; set; }
        public int ChiNhanhId { get; set; }
        public string TenChiNhanh { get; set; } = string.Empty;
        public int? PhongTroId { get; set; }
        public string? SoPhong { get; set; }
        public int DanhMuc { get; set; }
        public string DanhMucText { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public decimal SoTien { get; set; }
        public int HinhThucChi { get; set; }
        public string HinhThucChiText { get; set; } = string.Empty;
        public string NguoiTao { get; set; } = string.Empty;
        public string? AnhChungTuUrl { get; set; }
        public int? YeuCauSuCoId { get; set; }
        public bool IsDeleted { get; set; }
        public string? LyDoHuy { get; set; }
        public DateTime? NgayHuyUtc { get; set; }
        // Service điền: người xem được sửa/hủy phiếu này (nhân viên bị khóa sổ tháng cũ, spec §4).
        public bool CoTheSua { get; set; }
    }

    public sealed class PhieuChiChiTietDto : PhieuChiRowDto
    {
        public string? NguoiSua { get; set; }
        public DateTime? NgaySuaUtc { get; set; }
        public string? LyDoSua { get; set; }
    }

    // Tổng theo bộ lọc, không tính phiếu đã hủy kể cả khi đang hiện phiếu hủy.
    public sealed class PhieuChiTongDto
    {
        public decimal TongTien { get; set; }
        public int SoPhieu { get; set; }
    }

    // Dữ liệu tạo/sửa. NgayChiUtc: Web đã đổi từ giờ Việt Nam sang UTC.
    public sealed class PhieuChiReq
    {
        public int ChiNhanhId { get; init; }
        public int? PhongTroId { get; init; }
        public int DanhMuc { get; init; }
        public decimal SoTien { get; init; }
        public DateTime NgayChiUtc { get; init; }
        public string? NoiDung { get; init; }
        public int HinhThucChi { get; init; }
        // Chỉ dùng khi tạo từ gợi ý sự cố; khi sửa thì bỏ qua (phiếu giữ sự cố ban đầu).
        public int? YeuCauSuCoId { get; init; }
    }

    // Sự cố đã sửa xong, có chi phí, chưa có phiếu chi còn hiệu lực (spec §5.3).
    public sealed class GoiYSuCoDto
    {
        public int YeuCauSuCoId { get; set; }
        public int ChiNhanhId { get; set; }
        public string TenChiNhanh { get; set; } = string.Empty;
        public int PhongTroId { get; set; }
        public string SoPhong { get; set; } = string.Empty;
        public string TieuDe { get; set; } = string.Empty;
        public DateTime? NgayXuLyUtc { get; set; }
        public decimal ChiPhiSuaChua { get; set; }
        // CongVaoHoaDon = true: khách trả qua hóa đơn, chủ trọ vẫn trả thợ.
        public bool KhachTraQuaHoaDon { get; set; }
    }

    public sealed record PhieuChiLuaChon(int Value, string Text);
}
