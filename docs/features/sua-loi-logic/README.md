# Sửa lỗi logic sau đợt rà soát 28/12/2026

Rà soát toàn dự án tìm ra 14 lỗi logic, người dùng duyệt sửa cả 14 (lỗi 1 theo phương án "tính đủ số đồng hồ"). Nhánh `feature/sua-loi-logic`, từ `master` = `e3e713b`. **Không đổi schema, không migration, không đổi cấu hình.**

| # | Lỗi | Quy tắc sau khi sửa |
| --- | --- | --- |
| 1 | Tiền điện nước bị nhân tỷ lệ ngày ở | Một hợp đồng trong tháng thì tính đủ số đồng hồ, kể cả vào hoặc ra giữa tháng. Nhiều hợp đồng thì chia theo ngày ở của từng hợp đồng trên tổng ngày có người ở, và không tính quá phần hóa đơn khác của kỳ đã tính (`PhanBoDienNuoc`) |
| 2 | Tạo hợp đồng trên phòng khách khác đã đặt cọc | Phòng đang giữ chỗ (đã nhận đủ tiền) chỉ ký được từ màn Đặt cọc phòng |
| 3 | Đơn giá điện nước lấy nhầm dịch vụ | Ưu tiên đúng loại, rồi tên/đơn vị theo đồng hồ; loại "điện thoại", "nước uống"... (`MeterServiceClassifier.ThuTuLayDonGia`) |
| 4 | Trả phòng đúng ngày 1 không lập được hóa đơn | Ngày 1 là một ngày ở, hợp đồng vẫn vào danh sách lập hóa đơn |
| 5 | Dịch vụ đã xóa khỏi bảng giá vẫn tính tiền | Xóa bảng giá thì đóng đăng ký của các phòng: tính tới ngày xóa. Đăng ký còn mở trên bảng giá đã xóa từ trước thì không tính |
| 6 | Mở hợp đồng/phòng cũ tự tick dịch vụ | Chỉ tick sẵn khi tạo mới |
| 7 | Không đổi lại được ảnh đồng hồ cũ hơn | Lưu việc bỏ chọn ảnh cũ trước khi chọn ảnh mới |
| 8 | Form sửa hợp đồng đổi ngày kết thúc khi đã có hóa đơn | Chặn như màn trả phòng (`NgayTraPhongPolicy` dùng chung) |
| 9 | Hợp đồng mới chồng ngày hợp đồng cũ | Chặn; cho trùng đúng ngày bàn giao. Hợp đồng cũ thanh lý trước hạn thì tính tới lúc thanh lý |
| 10 | Xóa chi nhánh, phòng đang dùng | Chặn khi còn hợp đồng hoạt động hoặc khách đang giữ chỗ; phòng đang giữ chỗ cũng không chuyển Bảo trì hay chi nhánh |
| 11 | Xóa rồi tạo lại báo lỗi hệ thống | Bảng giá: khôi phục dòng cũ, phòng phải đăng ký lại. Chi nhánh: dòng đã xóa đổi mã thành `#{id}` để nhả mã |
| 12 | Lọc hợp đồng theo ngày bắt đầu lệch 7 giờ | Lọc theo ngày Việt Nam |
| 13 | Đổi số lượng dịch vụ áp ngược về ngày cũ | Giữ nguyên ngày trên form thì áp dụng từ hôm nay; chọn ngày muộn hơn thì từ ngày đó; chọn sớm hơn thì sửa cả đăng ký |
| 14 | Admin tự khóa, tự hạ quyền, tự xóa | Chặn trên tài khoản của chính mình; Admin khác vẫn làm được |

## Người thuê không có email (28/12/2026, theo phản hồi người dùng thử)

- Email không bắt buộc; không có thì lưu chuỗi rỗng (cột không cho NULL nên không cần migration). Có nhập thì vẫn kiểm định dạng và trùng.
- Màn sửa người thuê từng gõ sai tên trường nên quê quán hiện trống và bị ghi đè khi lưu; đã sửa.
- Ký hợp đồng thì tự tạo tài khoản cho người đứng tên: tên đăng nhập là số điện thoại (kể cả khi có email), mật khẩu ban đầu là 6 số cuối CCCD, bị ép đổi ở lần đăng nhập đầu. Số đã là tên đăng nhập của người khác thì vẫn ký được hợp đồng, có thông báo để Admin tạo tay. Tài khoản cấp trước đây bằng email giữ nguyên.
- Màn quản lý tài khoản điền sẵn số điện thoại khi chọn người thuê, sửa được.
- Đặt lại mật khẩu cho tài khoản đăng nhập bằng số điện thoại: về 6 số cuối CCCD thay vì số điện thoại.
- Không gửi được hóa đơn, biên lai, nhắc hết hạn qua email cho người không có email; hệ thống bỏ qua, không báo lỗi.
- Test: `NguoiThueKhongEmailTests` (Web), `HopDongServiceTests`, `NguoiDungServiceTests`, `tests/browser/quan-ly-nguoi-thue.test.cjs`.

## Lưu ý khi dùng

- Hóa đơn đã lập giữ nguyên tiền. Hóa đơn nháp lập trước bản sửa chỉ tự tính lại khi sửa chỉ số; muốn tính lại thì bấm Tính lại trên bản nháp ([tinh-lai-hoa-don-nhap](../tinh-lai-hoa-don-nhap/README.md)).
- Hóa đơn đã phát hành khóa chỉ số của kỳ. Khách mới vào cùng tháng sau đó không bị tính điện nước trong tháng này, phần dùng thật nằm ở kỳ sau.

## Kiểm thử

- Thử tay trên trình duyệt với DB test 28/12/2026 (agent), đạt: ký hợp đồng không email rồi đăng nhập bằng số điện thoại và bị bắt đổi mật khẩu; hóa đơn khách vào 16/12 tính đủ 100 kWh và 10 m³; sửa hợp đồng không tự tick dịch vụ; phòng đã đặt cọc bị chặn. Ảnh 07–12 trong `hinhanhprojectdemo`.

- `Infrastructure.IntegrationTests/Persistence/SuaLoiLogicTests.cs`: 24 ca, 21 ca đỏ trước khi sửa, 3 ca còn lại giữ hành vi đúng sẵn có.
- `Application.UnitTests/NguoiDungServiceTests.cs`: 5 ca cho lỗi 14. `InvoiceAdjustmentServiceTests`: ca xem trước điều chỉnh đổi theo quy tắc 1.
- `tests/browser/dang-ky-dich-vu.test.cjs`: 3 ca cho lỗi 6.
