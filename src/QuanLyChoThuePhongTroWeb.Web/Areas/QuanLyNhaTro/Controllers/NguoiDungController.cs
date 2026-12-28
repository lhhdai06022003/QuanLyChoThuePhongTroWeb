using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.DTOs;
using QuanLyChoThuePhongTroWeb.Areas.QuanLyNhaTro.ViewModels;
using QuanLyChoThuePhongTroWeb.Filters;
using QuanLyChoThuePhongTroWeb.Models;
using QuanLyChoThuePhongTroWeb.Web.Helpers;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace QuanLyChoThuePhongTroWeb.Areas.QuanLyNhaTro.Controllers
{
    public class NguoiDungController : AdminBaseController
    {
        private readonly INguoiDungService _nguoiDungService;
        private readonly ILogger<NguoiDungController> _logger;

        public NguoiDungController(INguoiDungService nguoiDungService, ILogger<NguoiDungController> logger)
        {
            _nguoiDungService = nguoiDungService;
            _logger = logger;
        }

        [AllowAnonymous]
        [BoQuaYeuCauDoiMatKhau]
        [Route("QuanLyNhaTro/DangNhap")]
        [HttpGet]
        public IActionResult DangNhap(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                // Khách vãng lai bị từ chối ở cổng khách thuê sẽ về đây (AccessDeniedPath);
                // không quay lại returnUrl đó để tránh vòng lặp chuyển hướng.
                if (User.IsInRole("KhachVangLai") && IsTenantPortalUrl(returnUrl))
                {
                    return RedirectGuestFromTenantPortal();
                }

                // Chỉ quay lại trang dành cho khách: URL quản lý ngoài /QuanLyNhaTro
                // (ví dụ /PhongTros/SoDoPhong) từ chối khách rồi về đây, quay lại sẽ lặp vô hạn.
                if (User.IsInRole("KhachThue") && IsTenantContinueUrl(returnUrl))
                    return Redirect(returnUrl!);
                if (User.IsInRole("KhachVangLai") && IsCustomerReturnUrl(returnUrl))
                    return Redirect(returnUrl!);

                if (User.IsInRole("KhachThue"))
                {
                    return RedirectToAction("Index", "Dashboard", new { area = "KhachThue" });
                }
                if (User.IsInRole("KhachVangLai"))
                {
                    return RedirectToAction("Index", "Dashboard", new { area = "KhachThue" });
                }
                return RedirectToAction("Index", "Dashboard", new { area = "QuanLyNhaTro" });
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [BoQuaYeuCauDoiMatKhau]
        [Route("QuanLyNhaTro/DangNhap")]
        [HttpPost]
        public async Task<IActionResult> DangNhap([FromForm] DangNhapReq req, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin.";
                return View(req);
            }

            var login = await _nguoiDungService.LoginAsync(req.TenDangNhap, req.MatKhau, HttpContext.Connection.RemoteIpAddress?.ToString());

            if (login.Status == LoginStatus.TamKhoa)
            {
                ViewBag.Error = $"Bạn đã nhập sai quá nhiều lần. Vui lòng thử lại sau {login.SoPhutCho} phút.";
                return View(req);
            }

            var user = login.User;
            if (login.Status != LoginStatus.ThanhCong || user == null)
            {
                ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không chính xác.";
                return View(req);
            }

            // Thiết lập Cookie định danh thiết bị
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.NguoiDungId.ToString()),
                new Claim(ClaimTypes.Name, user.TenDangNhap),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(ForcedPasswordChange.SessionStampClaimType, user.DauPhien)
            };

            if (user.Role == QuanLyChoThuePhongTroWeb.Application.Common.Enums.AppRole.KhachThue && user.NguoiThueId.HasValue)
            {
                claims.Add(new Claim("NguoiThueId", user.NguoiThueId.Value.ToString()));
            }

            if (user.BatBuocDoiMatKhau)
            {
                claims.Add(new Claim(ForcedPasswordChange.ClaimType, "1"));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
            var principal = new ClaimsPrincipal(identity);
            var props = new AuthenticationProperties
            {
                IsPersistent = req.GhiNho,
                ExpiresUtc = req.GhiNho ? DateTimeOffset.UtcNow.AddDays(30) : (DateTimeOffset?)null
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);

            // Mật khẩu mặc định hoặc do người khác cấp: vào thẳng màn đổi mật khẩu, bỏ returnUrl.
            if (user.BatBuocDoiMatKhau)
            {
                return Redirect(user.Role == QuanLyChoThuePhongTroWeb.Application.Common.Enums.AppRole.KhachThue
                    ? ForcedPasswordChange.TenantChangeUrl
                    : ForcedPasswordChange.ManagerChangeUrl);
            }

            if (user.Role == QuanLyChoThuePhongTroWeb.Application.Common.Enums.AppRole.KhachThue)
            {
                if (IsTenantContinueUrl(returnUrl))
                {
                    return Redirect(returnUrl!);
                }
                return RedirectToAction("Index", "Dashboard", new { area = "KhachThue" });
            }

            if (user.Role == QuanLyChoThuePhongTroWeb.Application.Common.Enums.AppRole.KhachVangLai)
            {
                if (IsTenantPortalUrl(returnUrl))
                    return RedirectGuestFromTenantPortal();

                if (IsCustomerReturnUrl(returnUrl))
                    return Redirect(returnUrl!);

                return RedirectToAction("Index", "Dashboard", new { area = "KhachThue" });
            }

            // Admin, nhân viên: đăng nhập từ cổng xem phòng (returnUrl /phong...) thì vào trang quản lý,
            // chỉ quay lại returnUrl khi đó là trang quản lý.
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) &&
                !IsCustomerReturnUrl(returnUrl) && !IsPublicPageUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Dashboard", new { area = "QuanLyNhaTro" });
        }

        // Trang chủ (chuyển sang /phong) và trang đăng ký khách: trang công khai, không phải trang quản lý.
        private static bool IsPublicPageUrl(string returnUrl)
        {
            var path = returnUrl.Split('?', '#')[0];
            return path == "/" || path.StartsWith("/dang-ky-khach", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTenantPortalUrl(string? returnUrl) =>
            returnUrl != null && returnUrl.StartsWith("/KhachThue", StringComparison.OrdinalIgnoreCase);

        // Khu vực khách (khách thuê, khách vãng lai) được phép mở; URL khác thuộc cổng quản lý.
        private static readonly string[] CustomerPathPrefixes = { "/phong", "/tai-khoan", "/KhachThue" };

        private bool IsCustomerReturnUrl(string? returnUrl)
        {
            if (string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl))
                return false;
            var path = returnUrl.Split('?', '#')[0];
            return CustomerPathPrefixes.Any(prefix =>
                path.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
        }

        // Khách thuê chỉ quay lại returnUrl khi đang làm dở một việc: trang cổng khách thuê,
        // trang tài khoản (/tai-khoan/...), hoặc thao tác trên một phòng (/phong/{id}/hen-xem, /giu-cho...).
        // Danh sách /phong, chi tiết /phong/{id} và trang chủ thì vào Tổng quan.
        private bool IsTenantContinueUrl(string? returnUrl)
        {
            if (!IsCustomerReturnUrl(returnUrl))
                return false;
            var path = returnUrl!.Split('?', '#')[0];
            if (!path.StartsWith("/phong", StringComparison.OrdinalIgnoreCase))
                return true;
            return path.Split('/', StringSplitOptions.RemoveEmptyEntries).Length >= 3;
        }

        private IActionResult RedirectGuestFromTenantPortal()
        {
            TempData["GuestReservationMessage"] = "Trang này dành cho khách thuê đã có hợp đồng. Bạn có thể theo dõi yêu cầu xem phòng và đặt cọc tại đây.";
            return Redirect("/tai-khoan/yeu-cau-phong");
        }

        [AllowAnonymous]
        [BoQuaYeuCauDoiMatKhau]
        [Route("QuanLyNhaTro/DangXuat")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangXuat()
        {
            var isCustomer = User.Identity?.IsAuthenticated != true ||
                User.IsInRole("KhachVangLai") || User.IsInRole("KhachThue");
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            if (isCustomer) return Redirect("/phong");
            return RedirectToAction("DangNhap", "NguoiDung", new { area = "QuanLyNhaTro" });
        }

        [Authorize(Roles = "Admin")]
        [Route("QuanLyNhaTro/QuanLyTaiKhoanDangNhap")]
        public IActionResult QuanLyTaiKhoanDangNhap()
        {
            // Trả về View tĩnh, dữ liệu sẽ được Datatable gọi Ajax nạp lên sau
            return View();
        }

        // 1. API: Lấy danh sách tài khoản
        [Authorize(Roles = "Admin")]
        [HttpGet]
        [Route("QuanLyNhaTro/NguoiDung/GetAllApi")]
        public async Task<IActionResult> GetAllApi()
        {
            var danhSach = await _nguoiDungService.GetAllAsync();
            return Json(danhSach);
        }

        // 2. API: Lấy chi tiết tài khoản theo ID
        [Authorize(Roles = "Admin")]
        [HttpGet]
        [Route("QuanLyNhaTro/NguoiDung/GetByIdApi/{id}")]
        public async Task<IActionResult> GetByIdApi(int id)
        {
            var nguoiDung = await _nguoiDungService.GetByIdAsync(id);
            if (nguoiDung == null)
            {
                return NotFound();
            }
            return Json(nguoiDung);
        }

        // 3. API: Thêm mới tài khoản
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [Route("QuanLyNhaTro/NguoiDung/CreateApi")]
        public async Task<IActionResult> CreateApi([FromBody] QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.DTOs.CreateNguoiDungReq nguoiDung)
        {
            if (nguoiDung.Role == QuanLyChoThuePhongTroWeb.Application.Common.Enums.AppRole.KhachThue && !nguoiDung.NguoiThueId.HasValue)
            {
                return Json(new { success = false, message = "Vui lòng chọn người thuê khi tạo tài khoản Khách Thuê." });
            }

            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Dữ liệu biểu mẫu gửi lên không hợp lệ." });
            }

            try
            {
                var result = await _nguoiDungService.AddAsync(nguoiDung);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm mới tài khoản.");
                return Json(ServiceResult.Fail("Lỗi hệ thống khi tạo tài khoản!"));
            }
        }

        // 4. API: Cập nhật tài khoản
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [Route("QuanLyNhaTro/NguoiDung/EditApi/{id}")]
        public async Task<IActionResult> EditApi(int id, [FromBody] QuanLyChoThuePhongTroWeb.Application.Features.NguoiDungs.DTOs.EditNguoiDungReq dataGiaoDien)
        {
            if (id != dataGiaoDien.NguoiDungId)
            {
                return Json(new { success = false, message = "Mã định danh tài khoản bất đồng bộ." });
            }

            if (dataGiaoDien.Role == QuanLyChoThuePhongTroWeb.Application.Common.Enums.AppRole.KhachThue && !dataGiaoDien.NguoiThueId.HasValue)
            {
                return Json(new { success = false, message = "Vui lòng chọn người thuê khi đặt quyền thành Khách Thuê." });
            }

            try
            {
                var result = await _nguoiDungService.UpdateUserAsync(CurrentActorId, id, dataGiaoDien.Role, dataGiaoDien.IsActive, dataGiaoDien.MatKhauMoi, dataGiaoDien.NguoiThueId);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật tài khoản {NguoiDungId}.", id);
                return Json(ServiceResult.Fail("Lỗi hệ thống khi lưu trữ thay đổi tài khoản!"));
            }
        }

        // 5. API: Xóa mềm tài khoản
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [Route("QuanLyNhaTro/NguoiDung/DeleteApi/{id}")]
        public async Task<IActionResult> DeleteApi(int id)
        {
            try
            {
                var result = await _nguoiDungService.DeleteAsync(CurrentActorId, id);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa tài khoản {NguoiDungId}.", id);
                return Json(ServiceResult.Fail("Lỗi hệ thống khi xóa tài khoản!"));
            }
        }

        // 6. API: Đặt lại mật khẩu về số điện thoại
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [Route("QuanLyNhaTro/NguoiDung/ResetPasswordToPhoneApi/{id}")]
        public async Task<IActionResult> ResetPasswordToPhoneApi(int id)
        {
            try
            {
                var result = await _nguoiDungService.ResetPasswordToPhoneAsync(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đặt lại mật khẩu cho tài khoản {NguoiDungId}.", id);
                return Json(ServiceResult.Fail("Lỗi hệ thống khi đặt lại mật khẩu!"));
            }
        }
    }
}
