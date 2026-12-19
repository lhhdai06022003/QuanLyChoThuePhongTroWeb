# Kiểm thử tay: Bắt đầu theo dõi từ kỳ này

Nhánh `feature/chi-so-dau-ky`. Kiểm ở máy trước khi gộp `master`. Ghi kết quả vào cột cuối: Đạt / Lỗi (mô tả) / Chưa kiểm.

## Chạy web

```powershell
dotnet run --project src/QuanLyChoThuePhongTroWeb.Web/QuanLyChoThuePhongTroWeb.Web.csproj --launch-profile http -- --BackgroundJobs:Enabled=false
```

Mở `http://localhost:5009/QuanLyNhaTro/DangNhap`, đăng nhập Admin (hoặc nhân viên được phân công chi nhánh kiểm).

## Chuẩn bị dữ liệu (làm qua giao diện)

Tạo riêng một chi nhánh để không lẫn dữ liệu cũ. Các số dưới đây chỉ là gợi ý, quan trọng là **ngày bắt đầu hợp đồng** và **phòng chưa có kỳ điện nước nào**.

| Dữ liệu | Màn hình | Gợi ý |
|---|---|---|
| Chi nhánh "Khu kiểm đầu kỳ" | Chi nhánh | |
| Giá điện, nước cho chi nhánh | Dịch vụ | Điện 3.800 đ/kWh, nước 18.000 đ/m³ |
| Phòng **P1** + khách + hợp đồng bắt đầu **01/01/2026** | Phòng trọ, Người thuê, Hợp đồng | Khách đã ở từ trước, chưa chốt điện nước kỳ nào |
| Phòng **P2** + khách + hợp đồng bắt đầu **01/11/2026** | như trên | Khách mới vào tháng 11 |
| Phòng **P3** + khách + hợp đồng bắt đầu **01/06/2026** | như trên | Sau khi tạo, chốt kỳ **10/2026** cho P3 bằng ô tick (bước 0 bên dưới) để P3 có kỳ trước |

**Bước 0 (cho P3):** màn Điện nước, chọn chi nhánh, kỳ 10/2026. Dòng P3 tick "Bắt đầu theo dõi từ kỳ này", nhập điện cũ 1200, mới 1310, nước cũ 300, mới 306, bấm **Chốt phòng**.

## Bảng tiến độ

Người dùng kiểm ngày 19/12/2026 trên máy, DB phát triển: kết quả đúng như mong đợi.

| # | Việc kiểm | Kết quả |
|---|---|---|
| 1 | Hiện ô tick đúng phòng (kỳ 11/2026) | Đạt |
| 2 | Không tick thì P1 vẫn bị khóa | Đạt |
| 3 | Tick thì mở khóa, nhập chỉ số đầu kỳ, chênh lệch tính lại | Đạt |
| 4 | Nhập sai bị chặn | Đạt |
| 5 | Bỏ tick, "Bỏ thay đổi" trả về như cũ | Đạt |
| 6 | Chốt P1 | Đạt |
| 7 | Hóa đơn nháp tự tạo tính đúng tiền | Đạt |
| 8 | Chốt lại P1 với chỉ số đầu kỳ khác | Đạt |
| 9 | Kỳ sau (12/2026) lấy chỉ số cũ từ kỳ bắt đầu | Đạt |
| 10 | Kỳ trước kỳ bắt đầu (10/2026) bị khóa | Đạt |
| 11 | Phòng đã có kỳ trước (P3) chốt như cũ | Đạt |
| 12 | Giao diện tối và điện thoại | Đạt |

## 1. Hiện ô tick đúng phòng

Màn **Điện nước**, chọn chi nhánh kiểm, Tháng 11, Năm 2026.

Mong đợi:
- **P1:** dòng mờ, trạng thái **Đã khóa**, lý do: "Kỳ 10/2026 chưa được chốt. Phòng chưa có kỳ nào trong hệ thống: tick "Bắt đầu theo dõi từ kỳ này" và nhập chỉ số đầu kỳ, hoặc chốt kỳ trước." Dưới tên phòng có ô tick (bấm được dù dòng mờ).
- **P2:** không khóa, có ô tick (khách mới, chưa có kỳ nào).
- **P3:** không có ô tick, điện cũ 1310, nước cũ 306 (lấy từ kỳ 10).

## 2. Không tick thì P1 vẫn bị khóa

Không tick P1. Mong đợi: ô chỉ số mới của P1 bị khóa, cột Thao tác chỉ có dấu "—", nút "Chốt tất cả" bỏ qua P1.

## 3. Tick ô, nhập chỉ số đầu kỳ

1. Tick "Bắt đầu theo dõi từ kỳ này" ở P1.
2. Mong đợi: dòng P1 hết mờ, ô **Điện cũ**, **Nước cũ** đổi thành ô nhập viền nét đứt, có nút **Chốt phòng**; chữ ô tick chuyển màu xanh.
3. Nhập điện cũ **2316**, điện mới **2401**, nước cũ **412**, nước mới **418**.
4. Mong đợi: dưới ô mới hiện **+85 kWh** và **+6 m³**; thanh dưới đáy hiện "1 phòng có chỉ số mới chưa chốt".

## 4. Nhập sai bị chặn

1. Ở P1 (đang tick), đổi điện mới thành **2300** (nhỏ hơn 2316). Mong đợi: ô viền đỏ, dòng "Mới phải ≥ cũ"; bấm **Chốt phòng** báo lỗi "Chỉ số điện sai lệch".
2. Sửa lại 2401. Xóa trống ô **Nước cũ**, bấm **Chốt phòng**. Mong đợi: báo "Thiếu chỉ số đầu kỳ", ô nước cũ viền đỏ.
3. Nhập lại nước cũ 412.

## 5. Bỏ tick và "Bỏ thay đổi"

1. Tick ô ở P2, nhập điện cũ 50. Bỏ tick. Mong đợi: ô cũ về dạng chỉ đọc, giá trị trở lại 0.
2. Tick P2 lần nữa, nhập vài số, bấm **Bỏ thay đổi** trên thanh dưới. Mong đợi: mọi dòng về như lúc mới tải, P1 và P2 hết tick (P1 khóa lại). Nếu cần, làm lại bước 3 cho P1.

## 6. Chốt P1

1. Với P1 đang tick (2316 → 2401, 412 → 418), bấm **Chốt phòng**.
2. Mong đợi hộp xác nhận: khung xanh "Bắt đầu theo dõi từ kỳ này: P1. Chỉ số cũ lấy theo số đầu kỳ bạn đã nhập, các tháng trước coi như đã tính ngoài hệ thống.", bên dưới là phần chọn lý do nhập tay như thường.
3. Bấm **Chốt phòng** trong hộp. Mong đợi: báo thành công; P1 thành **Đã chốt**, nút đổi thành **Chốt lại**, ô tick vẫn được tick, điện cũ 2316, nước cũ 412.

## 7. Hóa đơn nháp

Màn **Hóa đơn**, lọc Tháng 11/2026, chi nhánh kiểm.

Mong đợi: P1 có hóa đơn **Nháp**, nhãn **Tự động**. Mở chi tiết:
- Tiền điện: 85 kWh × 3.800 = **323.000 ₫** (không phải 2.401 kWh).
- Tiền nước: 6 m³ × 18.000 = **108.000 ₫**.
- Tổng = tiền phòng + 431.000 ₫ (+ dịch vụ khác nếu phòng có đăng ký).

## 8. Chốt lại với chỉ số đầu kỳ khác

1. Quay lại Điện nước kỳ 11/2026. P1 vẫn tick; đổi điện cũ thành **2300**, bấm **Chốt lại**.
2. Mong đợi: chênh lệch +101 kWh; sau khi chốt, hóa đơn nháp P1 cập nhật tiền điện 101 × 3.800 = **383.800 ₫**.
3. (Nếu muốn giữ số cũ) chốt lại với 2316.

## 9. Kỳ sau lấy chỉ số cũ từ kỳ bắt đầu

Chọn Tháng 12/2026. Mong đợi: P1 **không** có ô tick, không khóa, điện cũ = 2401, nước cũ = 418.

## 10. Kỳ trước kỳ bắt đầu bị khóa

Chọn Tháng 10/2026. Mong đợi: P1 **Đã khóa**, lý do "Kỳ sau đã chốt hoặc kỳ này đã có hóa đơn phát hành.", **không** có ô tick (không chốt chen được kỳ sớm hơn kỳ bắt đầu).

## 11. Phòng đã có kỳ trước

Kỳ 11/2026, nhập P3 điện mới 1400, nước mới 312, bấm **Chốt phòng**. Mong đợi: chốt như trước đây, hộp xác nhận không có khung "Bắt đầu theo dõi", chênh lệch +90 kWh, +6 m³.

## 12. Giao diện tối và điện thoại

1. Bật chế độ tối (biểu tượng mặt trăng góc trên). Mong đợi: chữ ô tick, ô viền nét đứt đọc rõ trên nền tối.
2. Mở DevTools (F12), chế độ thiết bị 375px. Mong đợi: mỗi phòng thành một thẻ; ô chọn phòng nằm ngang tên phòng, ô tick nằm dưới tên, không đè nhau; trang không cuộn ngang.

## Ghi chú

- Ô tick chỉ có ở phòng **chưa có kỳ điện nước nào trước kỳ đang xem** (kể cả kỳ nháp do khách gửi ảnh). Phòng đã có lịch sử muốn đặt lại mốc thì dùng "Đổi mốc" trong modal ảnh đồng hồ.
- Không đổi schema, không có migration.
