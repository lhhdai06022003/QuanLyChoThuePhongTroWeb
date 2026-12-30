# Tính lại, xóa hóa đơn nháp và chống nhập nhầm kỳ

Từ sự cố thật ngày 29/12/2026 ở chi nhánh Giang Điền: tám phòng bị chốt số tháng 11 vào kỳ 12, và nhiều phòng bị tính dịch vụ từ ngày đăng ký thay vì ngày vào ở. Người dùng duyệt thiết kế ngày 29/12/2026. Nhánh `feature/tinh-lai-hoa-don-nhap`, từ `master` = `2684ba9`. **Không đổi schema, không migration, không đổi cấu hình.**

## Quy tắc

### Cảnh báo nhầm kỳ (màn Chỉ số điện nước)

- Hiện khi phòng tick "Bắt đầu theo dõi từ kỳ này" mà tháng liền trước phòng đã có hợp đồng nhưng chưa chốt số. Các trường hợp khác server đã chặn sẵn ("cần chốt kỳ đó trước").
- Ba lựa chọn: đổi sang tháng trước (mang theo số đang gõ), vẫn chốt tháng đang mở, xem lại. Áp dụng cho chốt một phòng, chốt nhóm và chế độ "Đi ghi số".
- Chỉ mang theo số đã gõ trên máy; ảnh đã tải lên gắn với kỳ cũ nên không chuyển.

### Tính lại hóa đơn nháp

- Nút **Tính lại** trong menu ⋯ của bản nháp. Quyền `Invoice.Draft`.
- Tính tiền phòng, điện nước, dịch vụ, sự cố theo dữ liệu hiện tại, dùng chung `InvoiceDraftLines` với phát sinh hóa đơn nên luôn ra cùng số.
- Hiện số cũ và số mới, đồng ý mới lưu. Dữ liệu đổi trong lúc xem thì không lưu và yêu cầu xem lại (`TongTienDaXem`).
- Dòng tự thêm được giữ, có ô tick để bỏ; tên giống khoản hệ thống vừa tính thì gắn nhãn "Có thể trùng".
- Chỉ dòng điện/nước đầu tiên là dòng theo đồng hồ; truy thu và dòng cùng loại nhập tay là dòng tự thêm.

### Tính lại nhiều bản nháp

- Ô tích có ở bản nháp và hóa đơn đã chốt (tối đa 50). Thanh chọn hiện "Tính lại N bản nháp" và "Công bố N hóa đơn đã chốt", mỗi nút chỉ xử lý đúng loại của nó.
- Hộp thoại hiện số cũ và số mới từng hóa đơn, bỏ tick bản không muốn đổi rồi mới lưu. Dòng tự thêm được giữ nguyên.
- Không lưu hàng loạt bản đã khớp, bản lỗi (hiện lý do) và bản có dòng tự thêm có thể trùng (phải mở riêng).
- Gọi lần lượt `GET/POST /HoaDon/TinhLai/{id}`, nên quyền, khóa và kiểm tổng tiền giống tính lại từng bản; một bản lỗi không chặn bản khác.

### Xóa bản nháp

- Nút **Xóa bản nháp**, quyền `Invoice.Cancel`, chỉ cho hóa đơn nháp chưa thu tiền. Hóa đơn đã chốt hoặc đã gửi vẫn dùng Hủy hóa đơn kèm lý do.
- Bản đã xóa biến mất khỏi web, kể cả mục Đã hủy, và không làm đổi mã bản phát sinh lại (không có `-R1`). Trong DB dòng còn `IsDeleted = true`, `TrangThaiPhatHanh = 0`, kèm lịch sử người xóa.

### Ngày bắt đầu dịch vụ

- Phòng mà khách đang ở chưa đăng ký dịch vụ nào: điền sẵn ngày bắt đầu hợp đồng. Đăng ký thêm, hoặc đăng ký lại sau khi ngừng: hôm nay (nếu không khách bị tính cả những ngày chưa dùng hoặc tính trùng).
- Tạo hợp đồng mới: đổi ngày bắt đầu sau khi chọn phòng thì ngày dịch vụ chưa sửa tay chạy theo. Trước đây giữ ngày hôm nay, là một nguyên nhân tính thiếu tiền dịch vụ.
- Ngày dịch vụ muộn hơn ngày vào ở thì hiện dòng nhắc.
- Đổi dịch vụ khi phòng còn hóa đơn nháp thì có lời nhắc bấm Tính lại. Hóa đơn không tự đổi.

### Bảng hóa đơn không có cột mã

- Mã dài và lặp lại phòng, kỳ nên bảng ở cổng quản lý bỏ cột này. Mã vẫn giữ trong DB, hiện ở màn chi tiết, PDF, email và vẫn tìm được ở ô tìm kiếm.
- Xem nhiều chi nhánh cùng lúc thì tên chi nhánh hiện dưới tên phòng, vì tên phòng có thể trùng nhau.
- Hộp thoại công bố hàng loạt, xóa bản nháp và bảng kết quả công bố gọi hóa đơn theo phòng và kỳ.

## Lỗi sửa kèm

- Lưu dịch vụ ở màn phòng trọ thành công nhưng giao diện báo lỗi và không đóng hộp thoại, vì server không trả cờ `success`.
- Phòng có hai hợp đồng trong tháng: hủy rồi lập lại hóa đơn của người này thì phần điện nước của người kia có thể bị trừ hai lần, vì `PhanBoDienNuoc` cộng cả bản đã hủy. Nay bỏ qua bản đã hủy, đã xóa.

## Không làm

- Chuyển kỳ đã chốt về tháng trước (người dùng bỏ khỏi đợt này): lỡ chốt rồi thì sửa trong DB.
- Tính lại nhiều hóa đơn một lúc.

## Kiểm thử

- `HoaDonNhapTests`, `DichVuNgayBatDauTests` (Infrastructure), `HoaDonNhapEndpointTests` (Web), `InvoiceWorkflowTests` (Domain), `tests/browser/hoadon-tinhlai.test.cjs`, `dang-ky-dich-vu.test.cjs`, `dien-nuoc-kho.test.cjs`.
- Thử tay trên DB test 29/12/2026 (agent), đạt: đăng ký dịch vụ lần đầu điền sẵn 01/11 và hiện lời nhắc khi chọn ngày muộn hơn; tạo hợp đồng mới đổi ngày bắt đầu thì ngày dịch vụ chạy theo; cảnh báo nhầm kỳ ở bảng và ở "Đi ghi số", đổi sang tháng 11 giữ đủ số; tính lại có cảnh báo dòng trùng, bỏ dòng, lưu; xóa nháp rồi phát sinh lại ra đúng mã và số tiền cũ. Ảnh 13–18 trong `hinhanhprojectdemo`. Chưa thử tay với tài khoản nhân viên (có test tự động).
