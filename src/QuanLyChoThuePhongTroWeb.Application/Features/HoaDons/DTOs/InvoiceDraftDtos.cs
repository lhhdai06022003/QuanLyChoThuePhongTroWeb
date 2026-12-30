using System;
using System.Collections.Generic;

namespace QuanLyChoThuePhongTroWeb.Application.Features.HoaDons.DTOs
{
    // Xem trước khi tính lại một hóa đơn nháp. Thành tiền cũ/mới null nghĩa là bản đó không có dòng này.
    public sealed class InvoiceRecalcPreview
    {
        public int HoaDonId { get; init; }
        public string MaHoaDon { get; init; } = string.Empty;
        public string SoPhong { get; init; } = string.Empty;
        public int Thang { get; init; }
        public int Nam { get; init; }
        public decimal TongCu { get; init; }
        // Tổng mới khi giữ hết các dòng tự thêm.
        public decimal TongMoi { get; init; }
        public bool CoThayDoi { get; init; }
        public IReadOnlyList<InvoiceRecalcRow> DongHeThong { get; init; } = Array.Empty<InvoiceRecalcRow>();
        public IReadOnlyList<InvoiceRecalcManualRow> DongTuThem { get; init; } = Array.Empty<InvoiceRecalcManualRow>();
    }

    public sealed record InvoiceRecalcRow(string? TenCu, decimal? TienCu, string? TenMoi, decimal? TienMoi);

    // CoTheTrung: tên giống một khoản hệ thống vừa tính, giữ lại có thể thu hai lần.
    public sealed record InvoiceRecalcManualRow(int ChiTietHoaDonId, string Ten, decimal ThanhTien, bool CoTheTrung);

    public sealed class InvoiceRecalcReq
    {
        // Dòng tự thêm mà người dùng bỏ. Dòng không nhắc tới thì giữ.
        public List<int> BoDongIds { get; set; } = new();
        // Tổng người dùng đang thấy; dữ liệu đổi giữa chừng thì không lưu.
        public decimal TongTienDaXem { get; set; }
    }
}
