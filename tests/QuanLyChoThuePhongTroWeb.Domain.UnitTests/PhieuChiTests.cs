using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using QuanLyChoThuePhongTroWeb.Domain.Entities;
using QuanLyChoThuePhongTroWeb.Domain.Enums;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Domain.UnitTests
{
    public class PhieuChiTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 13, 3, 0, 0, DateTimeKind.Utc);

        [Theory]
        [InlineData(typeof(DanhMucChiPhi))]
        [InlineData(typeof(HinhThucChi))]
        public void EnumValues_AllHaveDescription(Type enumType)
        {
            foreach (var field in enumType.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var description = field.GetCustomAttribute<DescriptionAttribute>();
                Assert.False(string.IsNullOrWhiteSpace(description?.Description), $"{enumType.Name}.{field.Name} thiếu [Description]");
            }
        }

        [Fact]
        public void EnumValues_MatchStoredIntegers()
        {
            // Giá trị lưu DB dạng int: không được đổi số khi thêm danh mục.
            Assert.Equal(0, (int)DanhMucChiPhi.DienNuoc);
            Assert.Equal(5, (int)DanhMucChiPhi.MuaSamThietBi);
            Assert.Equal(99, (int)DanhMucChiPhi.Khac);
            Assert.Equal(0, (int)HinhThucChi.TienMat);
            Assert.Equal(1, (int)HinhThucChi.ChuyenKhoan);
            Assert.Equal(7, Enum.GetValues<DanhMucChiPhi>().Length);
        }

        [Fact]
        public void Huy_SetsCancellationFields()
        {
            var phieu = new PhieuChi { PhieuChiId = 1, SoTien = 100000m };

            phieu.Huy(5, "  Ghi trùng  ", Now);

            Assert.True(phieu.IsDeleted);
            Assert.Equal(5, phieu.NguoiHuyId);
            Assert.Equal("Ghi trùng", phieu.LyDoHuy);
            Assert.Equal(Now, phieu.NgayHuy);
        }

        [Fact]
        public void Huy_Twice_Throws_AndKeepsFirstCancellation()
        {
            var phieu = new PhieuChi { PhieuChiId = 1, SoTien = 100000m };
            phieu.Huy(5, "Lần một", Now);

            Assert.Throws<InvalidOperationException>(() => phieu.Huy(6, "Lần hai", Now.AddHours(1)));
            Assert.Equal(5, phieu.NguoiHuyId);
            Assert.Equal("Lần một", phieu.LyDoHuy);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void Huy_WithoutReason_Throws(string? lyDo)
        {
            var phieu = new PhieuChi { PhieuChiId = 1, SoTien = 100000m };

            Assert.Throws<ArgumentException>(() => phieu.Huy(5, lyDo!, Now));
            Assert.False(phieu.IsDeleted);
        }
    }
}
