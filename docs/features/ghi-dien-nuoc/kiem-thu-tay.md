# Kiểm thử tay: Cải tiến giao diện ghi điện nước

Nhánh `feature/ghi-dien-nuoc` (tách từ `feature/chi-so-dau-ky`). Kiểm ở máy trước khi sang đợt sau hoặc gộp nhánh. Ghi kết quả vào cột cuối: Đạt / Lỗi (mô tả) / Chưa kiểm.

## Chạy web (dùng DB test)

```powershell
$cs = [Environment]::GetEnvironmentVariable('QLCTPT_TEST_CONNECTION_STRING','User')
$env:ConnectionStrings__DefaultConnection = $cs
dotnet run --project src/QuanLyChoThuePhongTroWeb.Web/QuanLyChoThuePhongTroWeb.Web.csproj --launch-profile http -- --BackgroundJobs:Enabled=false
```

Mở `http://localhost:5009/QuanLyNhaTro/DangNhap`, đăng nhập Admin hoặc nhân viên được phân công chi nhánh kiểm.

## Đợt 1: Bảng nhập

| # | Việc kiểm | Kết quả |
|---|---|---|
| 1 | Mở màn, nhớ chi nhánh, nút lùi/tiến kỳ qua ranh giới năm | Chưa kiểm |
| 2 | Ô số mới để trống khi chưa ghi (kể cả kỳ nháp khách gửi ảnh) | Chưa kiểm |
| 3 | Nhập từ giấy bằng `Enter` (điện → nước → phòng kế) và phím mũi tên | Chưa kiểm |
| 4 | Tải lại trang và đổi kỳ khác rồi quay lại không mất nháp | Chưa kiểm |
| 5 | Nút lọc trạng thái, tìm kiếm, đang gõ số không làm dòng biến mất | Chưa kiểm |
| 6 | Phòng không dùng nước (gõ lại đúng số cũ) chốt được | Chưa kiểm |
| 7 | Phòng chỉ có ảnh điện đã xác nhận không vào danh sách chốt nếu thiếu nước | Chưa kiểm |
| 8 | Chốt nhiều phòng có bỏ tick một phòng trong hộp xác nhận | Chưa kiểm |
| 9 | Phòng đã chốt bấm "Sửa số" rồi "Chốt lại" | Chưa kiểm |
| 10 | Ô "Bắt đầu theo dõi từ kỳ này" (nhập đầu kỳ, chốt, kiểm hóa đơn nháp) | Chưa kiểm |
| 11 | Nháp cũ không đè số mới đã chốt ở máy/tab khác | Chưa kiểm |
| 12 | Giao diện sáng, tối ở 1366px, 1024px, 375px và CSS khách thuê/Đối chiếu | Chưa kiểm |

### 1. Mở màn, nhớ chi nhánh và nút lùi/tiến kỳ

1. Chọn một chi nhánh ở màn **Chỉ số điện nước**, sau đó tải lại trang. Mong đợi: chi nhánh vừa chọn được nhớ sẵn (nếu chỉ có 1 chi nhánh thì tự chọn).
2. Chọn tháng 1/2027, bấm nút **Lùi một tháng** (`‹`). Mong đợi: chuyển về tháng 12/2026 và tải lại danh sách.
3. Bấm **Tiến một tháng** (`›`). Mong đợi: quay lại tháng 1/2027.
4. Mở liên kết từ **Việc cần làm** hoặc thông báo có `phongTroId`. Mong đợi: ưu tiên tham số URL và làm nổi bật đúng phòng.

### 2. Ô số mới để trống khi chưa ghi

Mở kỳ có phòng chưa ghi, phòng có kỳ nháp do khách gửi ảnh (chưa xác nhận) và phòng có ảnh đang chờ duyệt (đọc được / lỗi / không đọc được). Mong đợi:
- Ô số mới để trống, không điền sẵn số cũ.
- Phòng chưa ghi có nhãn **Chưa ghi**; đã gõ một đồng hồ thì hiện **Thiếu số nước** hoặc **Thiếu số điện**.
- Phòng có ảnh chờ duyệt (chưa đủ số) hiện trạng thái **Chờ duyệt ảnh** và nút **Duyệt ảnh** (đợt 1 mở modal ảnh hiện có). Số máy đọc chưa duyệt không tự điền vào ô nhập.

### 3. Nhập từ giấy bằng `Enter` và phím mũi tên

1. Đặt con trỏ vào ô điện mới của phòng đầu tiên chưa khóa.
2. Nhập số, bấm `Enter`. Mong đợi: chuyển sang ô **nước mới cùng phòng**.
3. Nhập số, bấm `Enter`. Mong đợi: chuyển sang ô **điện mới của phòng kế tiếp** đang hiển thị và có ô nhập.
4. Thử `↑` / `↓` (đi cùng cột qua các phòng đang hiển thị) và `←` / `→` (đổi điện/nước cùng phòng). Ô vừa tới được chọn hết chữ.

### 4. Tải lại trang và đổi kỳ không mất nháp

1. Gõ số điện và nước cho 2 phòng (chưa chốt). Mong đợi: thanh dưới đáy hiện `2 phòng chờ chốt` và `đã lưu nháp trên máy này`.
2. Tải lại trang (F5). Mong đợi: số vừa gõ vẫn còn, hiện dòng `Đã khôi phục số đang ghi dở của 2 phòng.`
3. Đổi sang tháng khác rồi quay lại tháng vừa nhập. Mong đợi: số nháp vẫn còn nguyên.
4. Bấm **Bỏ thay đổi**. Mong đợi: hỏi `Bỏ số đang ghi của 2 phòng?`; đồng ý thì xóa nháp và trả về mặc định.

### 5. Lọc, tìm kiếm và không nhảy dòng khi đang gõ

1. Bấm nút lọc **Chưa ghi**. Mong đợi: chỉ hiện các phòng chưa ghi. Nút lọc đếm 0 bị ẩn (trừ **Tất cả** và nút đang chọn).
2. Gõ đủ số điện và nước cho một phòng trong danh sách đang lọc. Mong đợi: số đếm trên nút lọc cập nhật, **dòng không biến mất ngay** khi đang gõ.
3. Bấm lại nút lọc **Chưa ghi**. Mong đợi: phòng đã đủ số biến mất khỏi danh sách lọc; chuyển sang **Chờ chốt** sẽ thấy phòng đó.
4. Gõ tên phòng hoặc tên người thuê vào ô tìm kiếm. Mong đợi: lọc kết hợp với nút trạng thái đang chọn.

### 6. Phòng không dùng nước

1. Ở một phòng chưa ghi, nhập điện mới lớn hơn điện cũ, nhập nước mới **bằng đúng nước cũ**.
2. Mong đợi: dưới ô nước hiện **Không dùng**, trạng thái phòng là **Chờ chốt**, chốt được.
3. Để trống ô nước thì trạng thái là **Thiếu số nước**, không vào danh sách chốt.

### 7. Phòng chỉ có ảnh điện đã xác nhận

1. Ở phòng đã xác nhận ảnh điện (cột điện có biểu tượng máy ảnh), để trống ô nước.
2. Mong đợi: trạng thái **Thiếu số nước** (hoặc **Chờ duyệt ảnh** nếu nước có ảnh chờ), không nằm trong danh sách `Chốt n phòng` ở thanh đáy.

### 8. Chốt nhiều phòng có bỏ tick

1. Nhập đủ số cho 3 phòng để thanh đáy hiện `3 phòng chờ chốt` và nút **Chốt 3 phòng**.
2. Bấm **Chốt 3 phòng**. Mong đợi: hộp xác nhận liệt kê 3 phòng có ô tick chọn sẵn dạng `P101: điện ... → ..., nước ... → ...`, kèm phần chọn lý do nếu có phòng nhập tay.
3. Bỏ tick cả 3 phòng rồi bấm chốt. Mong đợi: báo `Chọn ít nhất một phòng.`
4. Tick lại 2 phòng (để lại 1 phòng), chọn lý do và bấm **Chốt nhóm**. Mong đợi: đúng 2 phòng thành **Đã chốt**, phòng bỏ tick vẫn ở trạng thái **Chờ chốt** và giữ nguyên số nháp.

### 9. Chốt lại phòng đã chốt

1. Ở phòng **Đã chốt**, kiểm tra số điện và nước hiển thị dạng chữ (không phải ô nhập).
2. Bấm **Sửa số**. Mong đợi: mở ô nhập, hiện nút **Chốt lại** và **Hủy sửa**.
3. Thử gõ lại cùng giá trị số (ví dụ `0150` cho `150`). Mong đợi: trạng thái vẫn là **Đã chốt**.
4. Đổi sang số hợp lệ khác, bấm **Chốt lại**. Mong đợi: cập nhật thành công và khóa lại thành dạng chữ.
5. Bấm **Sửa số** lần nữa, gõ một số khác. Mong đợi: nút **Hủy sửa** vẫn còn. Bấm nút đó thì dòng trở về số đã chốt, tải lại trang không còn nháp.

### 10. Ô "Bắt đầu theo dõi từ kỳ này"

1. Ở phòng bị khóa vì kỳ trước chưa chốt nhưng có ô **Bắt đầu theo dõi từ kỳ này**: tick ô. Mong đợi: mở khóa dòng, hai ô số cũ đổi thành ô nhập viền nét đứt.
2. Nhập điện cũ `2316` → mới `2401`, nước cũ `412` → mới `418`. Mong đợi: `+85 kWh`, `+6 m³`, trạng thái **Chờ chốt**.
3. Xóa trống ô nước cũ. Mong đợi: trạng thái không còn **Chờ chốt**, báo thiếu đầu kỳ.
4. Nhập lại `412`, bấm **Chốt**. Mong đợi: hộp xác nhận hiện khung `Bắt đầu theo dõi từ kỳ này: ...`; chốt xong hóa đơn nháp tính đúng `85` kWh và `6` m³.

### 11. Nháp cũ không đè số đã chốt ở nơi khác

1. Mở cùng chi nhánh và kỳ trên hai tab (hoặc hai trình duyệt). Tab A gõ số phòng P1 nhưng chưa chốt.
2. Tab B chốt phòng P1 bằng số **khác** tab A.
3. Tải lại Tab A. Mong đợi: hiện dòng `Số trên hệ thống đã thay đổi nên bỏ số ghi dở của: P1.` và hiển thị đúng số đã chốt ở Tab B.

### 12. Sáng, tối, 3 độ rộng màn và trang dùng chung CSS

1. Kiểm màn **Chỉ số điện nước** ở chế độ sáng và tối tại `1366px`, `1024px`, `375px`: không kéo ngang trang, chữ đọc rõ, ở `375px` mỗi phòng là thẻ gọn (tên + trạng thái 1 dòng, điện 1 dòng, nước 1 dòng, nút và ô nhập chạm thoải mái cao từ 44px).
2. Mở trang **Chỉ số điện nước** cổng khách thuê và trang **Đối chiếu thanh toán**: giao diện không bị ảnh hưởng bởi CSS mới.

## Đợt 2: Đi ghi số

Kiểm bằng điện thoại thật, hoặc thu cửa sổ trình duyệt về 375px. Chọn kỳ có phòng chưa ghi.

| # | Việc kiểm | Kết quả |
|---|---|---|
| 13 | Đi một dãy phòng, chốt từng phòng | Chưa kiểm |
| 14 | Để sau một phòng, xem tổng kết và phòng còn lại | Chưa kiểm |
| 15 | Số bất thường, số nhỏ hơn cũ, "Bắt đầu theo dõi" | Chưa kiểm |
| 16 | Chốt lại phòng ghi nhầm | Chưa kiểm |
| 17 | Mất mạng lúc chốt rồi thử lại | Chưa kiểm |
| 18 | Chụp ảnh đồng hồ thật | Chưa kiểm |
| 19 | Nút Quay lại của điện thoại; mở máy tính thấy đủ số | Chưa kiểm |

### 13. Đi một dãy phòng

1. Bấm **Đi ghi số**. Mong đợi: mở toàn màn hình ở phòng chưa ghi đầu tiên, có `Phòng i/n`.
2. Gõ số điện, `Enter`, gõ số nước. Mong đợi: hiện mức dùng, nút chính thành `Chốt, sang {phòng kế}`.
3. Bấm nút chính. Mong đợi: báo `Đã chốt phòng ...`, sang phòng kế, con trỏ ở ô điện.

### 14. Để sau và tổng kết

1. Ở một phòng chỉ gõ số điện, bấm `Để sau, sang ...`. Mong đợi: sang phòng kế, phòng kia còn số điện, trạng thái **Thiếu số nước**.
2. Đi hết dãy. Mong đợi: `Đã chốt x phòng, còn y phòng`. Bấm **Xem phòng còn lại** thì về đúng phòng đã để sau.

### 15. Số cần để ý

1. Gõ số nhỏ hơn số cũ. Mong đợi: báo tại ô, không có nút chốt; bấm `Để sau` thì số sai bị bỏ.
2. Gõ số lớn bất thường rồi bấm chốt. Mong đợi: hỏi `Số của phòng ... bất thường, vẫn chốt?`; **Xem lại** thì ở lại phòng.
3. Phòng có ô **Bắt đầu theo dõi từ kỳ này**: tick ô, nhập số đầu kỳ và số mới. Mong đợi: hỏi lại một lần rồi chốt được.

### 16. Chốt lại

Bấm nút lùi về phòng vừa chốt, bấm **Sửa số**, đổi số, bấm `Chốt lại, ...`. Mong đợi: số mới được lưu. Bấm **Hủy sửa** thì về số đã chốt.

### 17. Mất mạng

Tắt mạng rồi bấm chốt. Mong đợi: `Mất kết nối. Số đã giữ trên máy này.`, số còn nguyên. Bật mạng, bấm **Thử lại** thì chốt được.

### 18. Chụp ảnh đồng hồ thật (cần Cloudinary)

1. Bấm nút máy ảnh ở dòng điện, chụp đồng hồ. Mong đợi: hiện `Máy đọc được ...`, sửa được số, bấm **Dùng số này** thì số vào ô điện.
2. Chụp ảnh mờ. Mong đợi: báo máy không đọc được số, bắt buộc nhập ghi chú.
3. Dùng số từ ảnh cho cả điện và nước. Mong đợi: phòng tự thành **Đã chốt** và có hóa đơn nháp (luồng hóa đơn tự động), nút chính thành `Sang {phòng kế}`.
4. Đang tải ảnh thì sang phòng khác. Mong đợi: kết quả không hiện nhầm ở phòng mới.

### 19. Quay lại và đồng bộ

Bấm nút Quay lại của điện thoại. Mong đợi: chỉ đóng chế độ, vẫn ở màn Điện nước. Mở màn này trên máy tính thấy đủ các phòng đã chốt.

## Đợt 3: Duyệt ảnh

| # | Việc kiểm | Kết quả |
|---|---|---|
| 20 | Duyệt lần lượt ảnh khách gửi và ảnh quản lý chụp | Đạt (AI kiểm trên trình duyệt, DB test, 23/12/2026) |
| 21 | Bỏ qua, Ảnh khác, ghi chú bắt buộc | Đạt (AI kiểm trên trình duyệt, DB test, 23/12/2026) |
| 22 | Mở chi tiết để đổi đồng hồ rồi quay lại | Đạt (AI kiểm trên trình duyệt, DB test, 23/12/2026) |
| 23 | Duyệt xong rồi chốt | Đạt (AI kiểm trên trình duyệt, DB test, 23/12/2026). Phòng đủ hai ảnh nhưng có số bất thường thì không tự chốt, chờ chốt tay |

### 20. Duyệt lần lượt

1. Cho khách gửi ảnh điện và nước của vài phòng. Bấm **Duyệt ảnh (n)**. Mong đợi: đi theo phòng, điện trước nước; có người gửi, giờ gửi, số cũ, số máy đọc.
2. So số với ảnh (phóng to, xoay được), bấm **Đúng, ảnh kế tiếp** hoặc `Enter`.
3. Bấm **Duyệt ảnh** trên một dòng của bảng. Mong đợi: bắt đầu từ phòng đó.

### 21. Bỏ qua và ghi chú

1. Bấm **Bỏ qua**. Mong đợi: sang ảnh sau, ảnh bỏ qua vẫn chờ duyệt.
2. Đồng hồ có nhiều ảnh: bấm **Ảnh khác** để đổi ảnh.
3. Ảnh không đọc được hoặc số bất thường: để trống ghi chú thì không xác nhận được. Số nhỏ hơn số cũ thì nút xác nhận bị khóa.

### 22. Mở chi tiết

Ở ảnh có số nhỏ hơn số cũ, bấm **Mở chi tiết**, làm **Đổi đồng hồ**, đóng hộp. Mong đợi: quay lại màn duyệt và sang ảnh kế tiếp.

### 23. Duyệt xong rồi chốt

Mong đợi: hiện `Đã duyệt x ảnh, bỏ qua y`. Phòng đủ hai ảnh được hệ thống tự chốt; phòng mới có một ảnh thì gõ số còn lại rồi chốt ở bảng hoặc khi đi ghi.
