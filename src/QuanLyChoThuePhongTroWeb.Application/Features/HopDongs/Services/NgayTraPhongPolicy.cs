using System;

namespace QuanLyChoThuePhongTroWeb.Application.Features.HopDongs.Services
{
    // Quy tắc đổi ngày kết thúc hợp đồng, dùng chung cho màn trả phòng và form sửa hợp đồng.
    public static class NgayTraPhongPolicy
    {
        // Kỳ sớm nhất có tiền thay đổi khi đổi ngày kết thúc (giờ Việt Nam): tháng của ngày sớm hơn; null là không có ngày kết thúc.
        // Trả null khi không đổi ngày.
        public static (int Thang, int Nam)? KyBiAnhHuong(DateOnly? ngayCu, DateOnly? ngayMoi)
        {
            if (ngayCu == ngayMoi)
            {
                return null;
            }

            var somHon = ngayCu == null ? ngayMoi!.Value
                : ngayMoi == null ? ngayCu.Value
                : ngayCu.Value < ngayMoi.Value ? ngayCu.Value : ngayMoi.Value;
            return (somHon.Month, somHon.Year);
        }

        public static string LoiDaCoHoaDon(int thang, int nam) =>
            $"Đã có hóa đơn từ T{thang}/{nam} trở đi tính theo ngày trả phòng cũ. Hủy các hóa đơn đó trước khi đổi ngày trả phòng.";
    }
}
