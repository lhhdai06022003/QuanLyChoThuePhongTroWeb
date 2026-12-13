using System.ComponentModel;

namespace QuanLyChoThuePhongTroWeb.Domain.Enums
{
    public enum DanhMucChiPhi
    {
        [Description("Điện nước trả nhà cung cấp")]
        DienNuoc = 0,

        [Description("Sửa chữa, bảo trì")]
        SuaChuaBaoTri = 1,

        [Description("Lương, thù lao")]
        Luong = 2,

        [Description("Thuế, phí, lệ phí")]
        ThuePhi = 3,

        [Description("Internet, rác, vệ sinh")]
        InternetVeSinh = 4,

        [Description("Mua sắm thiết bị")]
        MuaSamThietBi = 5,

        [Description("Khác")]
        Khac = 99
    }
}
