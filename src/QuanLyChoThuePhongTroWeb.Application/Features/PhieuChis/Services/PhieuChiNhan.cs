using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.DTOs;

namespace QuanLyChoThuePhongTroWeb.Application.Features.PhieuChis.Services
{
    // Nhãn hiển thị cho danh mục và hình thức chi, để Web không phải tham chiếu Domain.
    public static class PhieuChiNhan
    {
        public static IReadOnlyList<PhieuChiLuaChon> DanhMucs { get; } =
            Enum.GetValues<DanhMucChiPhi>().Select(d => new PhieuChiLuaChon((int)d, Text(d))).ToList();

        public static IReadOnlyList<PhieuChiLuaChon> HinhThucs { get; } =
            Enum.GetValues<HinhThucChi>().Select(h => new PhieuChiLuaChon((int)h, Text(h))).ToList();

        public static string Text(DanhMucChiPhi danhMuc) => Describe(danhMuc);
        public static string Text(HinhThucChi hinhThuc) => Describe(hinhThuc);

        public static string DanhMucText(int danhMuc) =>
            Enum.IsDefined(typeof(DanhMucChiPhi), danhMuc) ? Text((DanhMucChiPhi)danhMuc) : string.Empty;

        public static string HinhThucText(int hinhThuc) =>
            Enum.IsDefined(typeof(HinhThucChi), hinhThuc) ? Text((HinhThucChi)hinhThuc) : string.Empty;

        private static string Describe<T>(T value) where T : struct, Enum
        {
            var name = value.ToString();
            var field = typeof(T).GetField(name);
            return field?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? name;
        }
    }
}
