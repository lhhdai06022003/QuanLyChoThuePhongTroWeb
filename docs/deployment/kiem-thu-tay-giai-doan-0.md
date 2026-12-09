# Kiểm thử tay Giai đoạn 0 (ổn định trước khi chạy thật)

Nhánh `feature/on-dinh-chay-that`. Kiểm ở máy (profile `http`, cổng 5009) trước khi gộp `master`, rồi kiểm lại các mục đánh dấu **[Azure]** sau khi deploy. Ghi kết quả vào cột cuối: Đạt / Lỗi (mô tả) / Chưa kiểm.

Lưu ý chung: bản này thêm dấu phiên vào cookie đăng nhập, nên lần đầu mở bản mới **mọi tài khoản đang đăng nhập đều bị đưa về trang đăng nhập một lần**. Đó là hành vi đúng.

| # | Việc kiểm | Kết quả |
|---|---|---|
| 1 | Đăng xuất phiên cũ khi đổi mật khẩu (quản lý) | |
| 2 | Đăng xuất phiên cũ khi đổi mật khẩu (khách thuê) | |
| 3 | Admin đặt lại mật khẩu khách thuê | |
| 4 | `/healthz` | |
| 5 | Giới hạn đăng ký khách 5 lần / 15 phút | |
| 6 | Nhãn "Chưa hiệu lực" của hợp đồng | |
| 7 | Email hóa đơn: tiền vi-VN, chữ "Đơn giá" | |
| 8 | Trợ lý AI chạy với Gemini 2.5 | |

## 1. Đổi mật khẩu phía quản lý

1. Mở hai trình duyệt khác nhau (ví dụ Chrome và Edge, hoặc một cửa sổ ẩn danh), đăng nhập **cùng một tài khoản** nhân viên/Admin ở cả hai.
2. Ở trình duyệt A, vào `/QuanLyNhaTro/DoiMatKhau`, đổi mật khẩu.
3. Mong đợi:
   - Trình duyệt A vẫn dùng tiếp bình thường, không bị đăng xuất.
   - Trình duyệt B: tải lại trang bất kỳ thì bị đưa về trang đăng nhập.
   - Đăng nhập lại ở B bằng mật khẩu mới thì vào được; mật khẩu cũ bị từ chối.
4. Nhớ đổi mật khẩu về giá trị cũ nếu là tài khoản thật.

## 2. Đổi mật khẩu phía khách thuê

Như mục 1, với tài khoản khách thuê, đổi ở trang Hồ sơ (`/KhachThue/HoSo`). Mong đợi giống mục 1.

Thêm: tài khoản khách thuê mới tạo (đang bị ép đổi mật khẩu mặc định) đổi xong thì được chuyển về `/KhachThue/Dashboard` và dùng tiếp, không bị đăng xuất.

## 3. Admin đặt lại mật khẩu khách thuê

1. Khách thuê đăng nhập ở trình duyệt B.
2. Admin ở trình duyệt A đặt lại mật khẩu khách đó về số điện thoại (nút đặt lại mật khẩu ở màn **Tài khoản đăng nhập**, `/QuanLyNhaTro/QuanLyTaiKhoanDangNhap`).
3. Mong đợi: trình duyệt B tải lại trang thì bị đăng xuất; đăng nhập lại bằng số điện thoại thì bị ép đổi mật khẩu.

## 4. `/healthz` [Azure]

1. Mở `http://localhost:5009/healthz` (Azure: `https://<tên-web>.azurewebsites.net/healthz`), không cần đăng nhập.
2. Mong đợi: trang trắng chỉ có chữ `Healthy`, mã 200.
3. (Tùy chọn, chỉ ở máy) Tắt dịch vụ PostgreSQL rồi tải lại: chữ `Unhealthy`, mã 503. Bật lại PostgreSQL.
4. [Azure] Bật Health check trong App Service theo `azure.md` Bước 5 mục 7; sau vài phút mục **Health check** trên portal hiện trạng thái khỏe.

## 5. Giới hạn đăng ký khách [Azure]

1. Đăng xuất, mở trang đăng ký tài khoản khách (`/dang-ky-khach`).
2. Gửi form 5 lần liên tiếp (dữ liệu sai cũng tính, vì giới hạn đếm mọi lần gửi).
3. Lần thứ 6 trong vòng 15 phút: trang chỉ hiện dòng chữ "Bạn đã đăng ký quá nhiều lần. Vui lòng thử lại sau khoảng 15 phút."
4. Bộ đếm nằm trong bộ nhớ: khởi động lại web thì đếm lại từ đầu. Trên Azure, giới hạn theo IP thật chỉ đúng khi đã đặt `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (đã có ở Bước 3).
5. Xóa các tài khoản khách thử nếu đã tạo được.

## 6. Nhãn "Chưa hiệu lực"

1. Chọn một hợp đồng đang hiệu lực, **gia hạn** với ngày bắt đầu ở tương lai (hoặc tạo hợp đồng có ngày bắt đầu sau hôm nay).
2. Màn **Hợp đồng** phía quản lý (`/QuanLyNhaTro/QuanLyHopDong`): dòng đó có nhãn xanh "Chưa hiệu lực" và dòng "Từ dd/MM/yyyy" đúng ngày đã nhập.
3. Đăng nhập khách thuê của hợp đồng, vào trang Hợp đồng của khách: cùng nhãn, và **ngày bắt đầu/kết thúc khớp ngày đã nhập** (trước bản này danh sách phía khách hiện lùi một ngày).
4. Xem thêm ở chế độ tối và trên điện thoại.

## 7. Email hóa đơn [Azure]

Cần SMTP đã cấu hình (ở máy có thể chưa có; khi đó kiểm trên Azure).

1. Mở một hóa đơn của khách thuê có email là hộp thư bạn đọc được, bấm gửi email hóa đơn.
2. Mong đợi trong thư: số tiền dạng `1.500.000 đ` (dấu chấm ngăn nghìn), cột ghi "Đơn giá" (không còn "Don giá"), mã QR vẫn quét được với đúng số tiền còn lại.

## 8. Trợ lý AI [Azure]

1. Kiểm cấu hình: nếu `Gemini__Model` (Azure) hoặc `Gemini:Model` (máy) đang là `gemini-1.5-*` thì xóa hoặc đổi thành `gemini-2.5-flash`. Bỏ trống thì code dùng `gemini-2.5-flash`.
2. Mở trợ lý AI ở cổng quản lý, hỏi một câu (ví dụ "Tháng này còn bao nhiêu hóa đơn chưa thanh toán?"). Mong đợi có câu trả lời, không báo lỗi.
3. Khi Google quá tải (lỗi 502/503/504) app tự thử lại 2 lần (sau 1 giây và 2 giây) trước khi báo lỗi; không cần kiểm tay mục này, đã có test tự động.
