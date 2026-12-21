# Review đợt 1: Bảng nhập

- **Ngày soát:** 20/12/2026, trên nhánh `feature/ghi-dien-nuoc` (code chưa commit), đối chiếu [plan.md](plan.md) Task 1 đến Task 6.
- **Kết luận:** lượt 1 **chưa đạt** (5 lỗi phải sửa, 4 lỗi nhỏ, liệt kê bên dưới). Lượt 2 cùng ngày **ĐẠT**, cả 9 mục đã hết, xem [Soát lại lượt 2](#soát-lại-lượt-2). Chờ người dùng kiểm tay.
- **Cách kiểm:** đọc toàn bộ file đã đổi, chạy lại test, và thao tác trên trình duyệt với DB test (11 phòng đủ các trạng thái).

## Phải sửa trước khi người dùng kiểm tay

### 1. Hộp "Chốt n phòng" không hiện ô tick

- **Thấy gì:** danh sách phòng chỉ có chữ, không thấy ô tick nào. Bấm vào chữ vẫn bỏ chọn được nhưng không có dấu hiệu gì, nên dễ chốt nhầm phòng.
- **Nguyên nhân:** `.dn-ds-chot-muc` đặt `padding: 0.25rem 0`, xóa phần lề trái của `.form-check`. Ô tick có `margin-left: -2rem` nên bị đẩy ra ngoài khung, khung lại có `overflow-y: auto` nên cắt mất.
- **Sửa:** `padding: 0.25rem 0 0.25rem 2rem` cho `.dn-ds-chot-muc`.
- **Đạt khi:** thấy ô tick ở cả sáng, tối, 1366px và 375px; bỏ tick một phòng thì ô đổi rõ ràng.

### 2. Bố cục thẻ trên điện thoại chưa có hiệu lực

- **Thấy gì (375px):** phòng khóa có tên xếp dọc từng chữ cái, thẻ cao 887px. Thẻ thường cao khoảng 280 đến 320px, tên phòng và số bị dồn sang phải, nút "Ảnh" nằm dưới nhãn trạng thái thay vì ở hàng cuối.
- **Nguyên nhân:** `trosync-nen.css` đặt `display: flex !important` và `text-align: right` cho `table.ts-bang-the tbody td`. Trong `diennuoc.css`, `display: block` của ô và `display: contents` của `.dn-o-trang-thai` thiếu `!important` nên bị đè.
- **Sửa:**
  - Thêm `!important` cho hai `display` đó, đặt `text-align: left` cho ô.
  - Lý do khóa và link "Sửa qua hóa đơn" phải nằm ở hàng riêng rộng hết thẻ, không ở chung cột với nhãn trạng thái. Nếu không, câu dài vẫn ép cột tên phòng.
  - Nhãn "Điện", cặp số và mức dùng nằm trên một dòng (Nước cũng vậy), đúng plan Task 3. Cảnh báo xuống dòng dưới.
  - Không sửa `trosync-nen.css` vì các màn khác đang dùng.
- **Đạt khi:** ở 375px tên phòng bên trái, nhãn trạng thái bên phải cùng dòng; không có chữ xếp dọc; phòng chưa ghi cao không quá khoảng 200px.

### 3. Chốt lại xong, phòng vẫn mở ô nhập

- **Thấy gì:** phòng đã chốt bấm "Sửa số", đổi số, "Chốt lại" thành công nhưng dòng vẫn là ô nhập với nút "Chốt lại" và "Hủy sửa". Tải lại trang mới về dạng chữ.
- **Nguyên nhân:** trong `moHopXacNhanChot`, `Kho.chot` tải lại và vẽ dòng **trước** khi `dangSuaPhong[id]` bị xóa; xóa xong không vẽ lại.
- **Sửa:** sau khi xóa `dangSuaPhong[id]` thì gọi `veDong(id)`.
- **Đạt khi:** chốt lại xong dòng về dạng chữ, còn nút "Sửa số".

### 4. Đi bằng Enter thì ô đang nhập bị thanh đáy che

- **Thấy gì (1366×768, đang có thanh "n phòng chờ chốt"):** bắt đầu từ phòng đầu, sang phòng thứ ba thì cả hai ô nằm sau thanh đáy, gõ mà không thấy số.
- **Nguyên nhân:** trình duyệt coi ô nằm sau thanh cố định là đang nhìn thấy nên không cuộn.
- **Sửa:** sau khi chuyển con trỏ (Enter, mũi tên, "Sửa số", báo thiếu số), nếu mép dưới của dòng vượt mép trên của `#stickyActionBar` thì cuộn dòng lên. Gom thành một hàm dùng chung.
- **Đạt khi:** đi Enter từ phòng đầu tới phòng cuối ở 1366×768 và 375px, ô đang nhập luôn nhìn thấy.

### 5. Báo thiếu số nhưng con trỏ không về ô thiếu

- **Thấy gì:** bấm "Chốt lại" khi còn thiếu số nước, đóng thông báo thì con trỏ quay về nút "Chốt lại".
- **Nguyên nhân:** SweetAlert2 trả con trỏ về phần tử cũ sau khi đóng, ghi đè lệnh `focus()` trong `.then`.
- **Sửa:** ở chỗ này gọi `Swal.fire` trực tiếp với `returnFocus: false` và đặt con trỏ trong `didClose`. Không đổi `showWarning` chung trong `_Layout`.
- **Đạt khi:** đóng thông báo xong, con trỏ ở đúng ô thiếu và gõ được ngay.

## Sửa luôn vì nhỏ

| # | Chỗ | Sửa |
|---|---|---|
| 6 | Nút lọc hiện `Tất cả11`, `Chưa ghi6`: chữ và số dính nhau (nút là `flex` nên mất khoảng trắng) | Thêm `margin-left: 0.375rem` cho `.dn-loc-dem` |
| 7 | 375px: ô tháng bị cắt chữ "Tháng 12", không đọc được tháng | Thu hẹp phần đệm của ô tháng và ô năm, hoặc cho ô năm hẹp lại |
| 8 | 375px: ô chọn chi nhánh cao 40px, plan yêu cầu từ 44px | Thêm `#filterChiNhanh` vào nhóm `min-height: 44px` |
| 9 | Đọc code, chưa chạy thử: phòng đang có cảnh báo mà tick "Bắt đầu theo dõi" thì cảnh báo ẩn nhưng bộ lọc "Bất thường" vẫn đếm | Khi tick cũng gọi `Kho.kiemBatThuong` cho cả hai đồng hồ; hàm này tự xóa cảnh báo khi `batDau` |

## Test FAIL có sẵn

`MeterAnomalyEndpointTests.KiemTraBatThuong_Rollover_ReturnsRolloverHintForBothMeters` **không phải do đợt 1**. Test cố định kỳ 10/2026 và ghi rõ hợp đồng phải phủ trọn tháng 10, nhưng dữ liệu mẫu cho hợp đồng bắt đầu "hôm nay trừ 2 tháng". Từ ngày 19/12 hợp đồng chỉ phủ 13 ngày của tháng 10 nên trần nước tụt dưới 13 m³. Để lâu thì các test khác cùng file cũng có thể hỏng.

**Người dùng đồng ý sửa ngày 20/12/2026, làm cùng lượt sửa lỗi đợt 1:**

- Chỉ sửa `SeedPeriodAsync` trong `MeterAnomalyEndpointTests.cs`. Không đụng `BranchScopeKit.cs`, không đổi số kỳ vọng hay `Assert` nào.
- Trước `SaveChangesAsync` của hàm đó, lấy hợp đồng `w.ContractA` và đặt `ThoiDiemBatDau = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc)`. Bắt buộc `DateTimeKind.Utc` vì cột lưu UTC.
- Ghi chú ngắn trong code: kỳ test cố định 10/2026 nên hợp đồng phải cố định theo, không tính từ ngày chạy.
- **Đạt khi:** `dotnet test tests/QuanLyChoThuePhongTroWeb.Web.IntegrationTests --filter "FullyQualifiedName~MeterAnomalyEndpointTests"` PASS hết.

## Đã kiểm và đạt

| Việc | Kết quả |
|---|---|
| Enter: điện → nước → phòng kế, bỏ qua phòng khóa và đã chốt | Đạt |
| Ô số mới trống khi chưa ghi; gõ lại số cũ thành "Không dùng", chờ chốt | Đạt |
| Phòng chỉ có ảnh điện đã xác nhận: "Thiếu số nước", không vào danh sách chốt | Đạt |
| Ảnh chờ duyệt: có nút "Duyệt ảnh", không hiện số máy đọc | Đạt |
| Lọc, tìm kiếm; gõ đủ số thì dòng không biến mất | Đạt |
| Tải lại trang, đổi kỳ 12/2026 ↔ 01/2027: còn nguyên số nháp, có dòng báo khôi phục | Đạt |
| "Bắt đầu theo dõi": 2316 → 2401, 412 → 418 chốt được | Đạt |
| Chốt 4 phòng, bỏ chọn 1: đúng 3 phòng được chốt, phòng kia còn số | Đạt (phần logic) |
| Bấm nút xác nhận hai lần liền: chỉ gửi một yêu cầu | Đạt |
| Mất mạng lúc chốt: báo `Mất kết nối. Số đã giữ trên máy này.`, số còn nguyên | Đạt |
| 1366px và 1024px không kéo ngang; chế độ tối đọc được | Đạt |
| Nháp chỉ chứa số và id phòng, không có tên khách | Đạt |

## Lệnh đã chạy

| Lệnh | Kết quả | Ghi chú |
|---|---|---|
| `node --test tests/browser/` | PASS | 34/34 |
| `soat-giao-dien.js` cho 5 file | PASS | 0 LỖI, 10 XEM LẠI, theo plan |
| `git diff --check` | PASS | |
| `dotnet test` project Web | FAIL 1 | 1073/1074; test FAIL duy nhất là `KiemTraBatThuong_Rollover...`, do ngày của dữ liệu mẫu, không do đợt 1 |
| Duyệt ảnh thật, trang khách thuê và Đối chiếu thanh toán trên trình duyệt | CHƯA CHẠY | Đã kiểm bằng đọc code: hai trang này không dùng class nào bị đổi |

Ảnh chụp: `ghi-dien-nuoc-01` đến `05` trong thư mục `hinhanhprojectdemo`.

## Soát lại lượt 2

Kiểm lại trên trình duyệt với DB test, dữ liệu mẫu mới gồm 12 phòng.

| # | Mục | Kết quả |
|---|---|---|
| 1 | Ô tick trong hộp chốt | Đạt ở sáng và tối, 1366px và 375px. Bỏ tick 1 trong 3 phòng thì đúng 2 phòng được chốt |
| 2 | Thẻ điện thoại | Đạt. Thẻ chưa ghi cao 201px, phòng khóa 173 đến 232px (trước là 887px), không kéo ngang |
| 3 | Chốt lại xong về dạng chữ | Đạt |
| 4 | Ô đang nhập bị thanh đáy che | Lượt sửa đầu **chưa hết**, từ phòng thứ ba trở đi vẫn bị che. Đã sửa tiếp, giờ đạt |
| 5 | Con trỏ về ô thiếu số | Đạt |
| 6 đến 9 | Nút lọc, ô tháng, ô chi nhánh, đếm "Bất thường" | Đạt |

**Phần sửa thêm ở mục 4** (hàm `focusO` và `cuonKhoiThanhDay` trong `chot-dien-nuoc.js`): trang đặt `scroll-behavior: smooth`, nên `focus()` tự cuộn tranh với `scrollBy()` gọi ngay sau đó. Nay gọi `focus({ preventScroll: true })` rồi cuộn với `behavior: 'instant'`. Đã đi Enter qua 8 phòng và đi ngược bằng ↑, ở 1366×768 và 375px, ô đang nhập luôn thấy. **Đợt 2 và 3 cần cuộn tới ô nhập thì làm giống vậy.**

| Lệnh | Kết quả | Ghi chú |
|---|---|---|
| `node --test tests/browser/` | PASS | 34/34 |
| `soat-giao-dien.js` cho 5 file | PASS | 0 LỖI, 10 XEM LẠI, theo plan |
| `git diff --check` | PASS | |
| `dotnet test` project Web | PASS | 1074/1074, gồm cả test hỏng vì ngày đã sửa |
| Trang Đối chiếu thanh toán | PASS | Mở trên trình duyệt ở 1024px, bố cục bình thường |
| Trang Chỉ số điện nước của khách thuê | CHƯA CHẠY | Chưa mở trên trình duyệt. So file: phần CSS trang này dùng giống hệt bản cũ |
| Ảnh đồng hồ thật | CHƯA CHẠY | Cần Cloudinary thật, để người dùng kiểm tay |

Ảnh chụp: `ghi-dien-nuoc-06` đến `09`.

## Đợt 2 và 3 (20/12/2026)

Người dùng yêu cầu làm liền hai đợt. Kiểm trên trình duyệt với DB test, 10 phòng mẫu: đủ lịch sử, "Bắt đầu theo dõi", ảnh đọc được, không đọc được, bất thường, nhỏ hơn số cũ.

**Kết luận: đạt phần kiểm được trên máy.** Chưa kiểm được việc tải ảnh thật lên Cloudinary.

| Việc | Kết quả |
|---|---|
| Đi ghi: điện → nước → nút chính bằng Enter; đủ số thì chốt rồi sang phòng kế | Đạt |
| Bấm Chốt ba lần liền: chỉ gửi một yêu cầu | Đạt |
| Thiếu số: "Để sau", nháp còn, bảng phía sau cập nhật theo | Đạt |
| Số nhỏ hơn cũ: báo tại ô, không chốt được; số bất thường: hỏi lại trước khi chốt | Đạt |
| Mất mạng lúc chốt: báo lỗi, số còn nguyên, "Thử lại" chốt được | Đạt |
| "Bắt đầu theo dõi" 2316 → 2401, 412 → 418 | Đạt |
| Sửa số → Chốt lại (1410 → 1415 lưu đúng), Hủy sửa; tổng kết; Xem phòng còn lại | Đạt |
| Nút Quay lại chỉ đóng chế độ, không rời trang; tải lại trang giữa chừng không sót mục lịch sử | Đạt |
| Chụp ảnh: lỗi tải có "Tải lại ảnh", số gõ tay còn; "Dùng số này"; ghi chú bắt buộc khi máy không đọc được; sang phòng khác lúc đang tải thì kết quả không hiện nhầm | Đạt, bước tải lên được giả lập |
| Duyệt ảnh: mở từ một phòng, Ảnh khác, Mở chi tiết rồi quay lại, Bỏ qua, mất mạng, tổng kết | Đạt |
| 375px, 1024px, 1366px không kéo ngang; chế độ tối đọc được | Đạt |
| Trang Chỉ số điện nước của khách thuê ở 375px và 1366px | Đạt, không đổi |

### Lỗi tìm ra khi làm và đã sửa

1. **Kho đọc sai kết quả xác nhận ảnh (có từ đợt 1).** Server trả về một ảnh, `timLoaiAnh` lại tìm trong `anhDien`/`anhNuoc` của cả kỳ; test cũ giả lập sai cùng kiểu nên không phát hiện. Đã sửa hàm và test.
2. **Popup thông báo che nút chính và đóng mất hộp hỏi lại.** Mỗi lần chốt có thể sinh thông báo hóa đơn tự động, SweetAlert2 chỉ giữ một hộp. `thongbao.js` nay không bật popup khi đang ở hai chế độ này, thông báo vẫn vào chuông.
3. **Ảnh được server tự xác nhận ngay khi tải lên** (chỉ xảy ra khi bật `AutoInvoiceOptions:TuXacNhanAnhAi`, mặc định tắt). Kết quả tải lên là trạng thái trước khi tự xác nhận, nên đi ghi hỏi lại trạng thái ảnh sau khi tải.

### Khác với plan

- Thêm `dien-nuoc-dung-chung.js` để hai chế độ không viết trùng khung toàn màn hình và khung xác nhận số.
- Thêm vào kho `kiemNgay(id)` (đợi kết quả kiểm bất thường trước khi chốt), vào logic thuần `boSoSai(phong, nhap)`; `openAnhChiSoModal` nhận thêm `anhId` để mở đúng ảnh.
- Enter ở ô nước đưa con trỏ tới nút chính chứ không bấm luôn, để không chốt hoặc bỏ qua phòng ngoài ý muốn.
- "Phòng i/n" giữ cố định theo danh sách lúc mở, vì phòng vừa chốt có thể bị khóa và làm số thứ tự nhảy.

### Điều cần biết

Plan ghi "duyệt ảnh không tự chốt kỳ", nhưng server đã có luồng hóa đơn tự động: phòng xác nhận đủ ảnh điện và nước thì tự chốt kỳ và tạo hóa đơn nháp. Không đổi quy tắc này, chỉ sửa lại câu trong spec.

Trang của khách thuê ở 375px: nhãn "AI gợi ý: ... (chưa phải số chính thức)" dài hơn khung nên bị cắt. Có từ trước, ngoài phạm vi, chưa sửa.

### Lệnh đã chạy

| Lệnh | Kết quả | Ghi chú |
|---|---|---|
| `node --test tests/browser/` | PASS | 40/40 |
| `dotnet build` | PASS | 0 lỗi |
| `dotnet test` Domain, Application | PASS | 143/143, 2891/2891 |
| `dotnet test` Infrastructure | PASS | 735/736, 1 bỏ qua như cũ |
| `dotnet test` Web | PASS | 1083/1083 |
| `soat-giao-dien.js` cho 12 file | PASS | 0 LỖI, 17 XEM LẠI |
| `git diff --check` | PASS | |
| Tải ảnh thật lên Cloudinary và đọc số | CHƯA CHẠY | Để người dùng kiểm tay |

Ảnh chụp: `ghi-dien-nuoc-10` đến `18`.

## Soát và sửa ngày 21/12/2026

Kiểm trên trình duyệt với **DB phát triển**, vì DB test vừa dọn trống, không còn tài khoản. Phòng P.106, chi nhánh Gò Vấp2, kỳ 12/2026: chốt thật, sau đó Sửa số rồi Chốt lại. Thay đổi này đã ghi vào DB phát triển: P.106 có chỉ số kỳ 12/2026 (điện 2.401 → 2.490, nước 418 → 425) và một hóa đơn nháp 1.977.306 ₫.

| Việc | Kết quả |
|---|---|
| Enter từ ô điện sang ô nước; nháp còn sau khi tải lại; "Bỏ thay đổi" hỏi lại rồi mới xóa | Đạt |
| Đi ghi số ở 375px; bảng ở chế độ tối | Đạt |
| Chốt P.106: hộp xác nhận bắt chọn ghi chú vì nhập tay, dòng về **Đã chốt**, hóa đơn nháp tính đúng (79 kWh, 7 m³, rác 16/31 ngày) | Đạt |
| Sửa số → Chốt lại (2.480 → 2.490): vẫn là hóa đơn cũ, tiền điện tính lại thành 311.500 ₫ | Đạt |

### Lỗi tìm ra và đã sửa

1. **Bảng nhập: nút "Hủy sửa" biến mất ngay khi gõ số khác.** Review đợt 2 và 3 ghi "Hủy sửa: Đạt" nhưng khi đó chỉ kiểm ở chế độ Đi ghi số. Ở bảng nhập, `htmlHanhDong` chỉ hiện nút khi số chưa đổi, vì bấm nút chỉ đóng ô nhập mà không bỏ số đã gõ trong nháp. Đã sửa trong `chot-dien-nuoc.js`:
   - Nút hiện suốt lúc đang sửa phòng đã chốt.
   - Bấm nút thì gọi `Kho.boNhap([id])`, dòng trở về số đã chốt, giống chế độ Đi ghi số.
   - Khi `Kho.dangChot()` thì bấm không có tác dụng, giống nút "Bỏ thay đổi".
2. **Hóa đơn đổi tên dòng sau khi chốt lại.** Lúc tạo hóa đơn, dòng tên "Điện (…)"/"Nước (…)"; lúc chốt lại hoặc điều chỉnh hóa đơn thì tên thành "Tiền điện (…)"/"Tiền nước (…)". Lỗi này có từ trước, không do module này gây ra. Đã thống nhất về **"Tiền điện"/"Tiền nước"**, cùng kiểu với "Tiền phòng", ở `InvoiceIssuanceService` (tạo hóa đơn) và `HoaDonService` (xem trước, không dùng tên). Chọn hướng này vì chỉ phải sửa 3 chỗ kiểm trong `InvoiceDraftWorkflowTests`; đổi theo hướng ngược lại phải sửa hàng chục test.
   - Không hỏng chỗ khác: `InvoiceMeterLine.IsMeterLine` nhận cả hai kiểu tên, nên hóa đơn cũ tên "Điện (…)" vẫn được tính lại đúng dòng, không sinh dòng trùng. Các chỗ suy ra đơn vị kWh/m³ chỉ kiểm tên có chứa "điện"/"nước".
   - Dữ liệu cũ: hóa đơn nháp đổi sang tên mới ở lần tính lại kế tiếp, hóa đơn đã phát hành giữ tên cũ.

| Lệnh | Kết quả | Ghi chú |
|---|---|---|
| `dotnet test` Application | PASS | 2891/2891. Ba test đã đổi FAIL trên code cũ, PASS trên code mới |
| `node --test tests/browser/` | PASS | 41/41, chạy trước khi thêm dòng chặn `dangChot` |
| `soat-giao-dien.js chot-dien-nuoc.js` | PASS | 0 LỖI, 1 XEM LẠI (dòng 178, code cũ) |
| `git diff --check` | PASS | |
| Hủy sửa trên trình duyệt (gõ 2500 → bấm Hủy sửa → về 2.490, tải lại không còn nháp) | PASS | Chưa kiểm dòng chặn `dangChot` trên trình duyệt |
| `dotnet test` Infrastructure, Web | CHƯA CHẠY | Người dùng bảo dừng lượt chạy sau khi đổi tên dòng |

### Còn mở

- Người dùng chưa kiểm tay mục nào trong [kiem-thu-tay.md](kiem-thu-tay.md) (23 mục).
- Chưa thử tải ảnh thật lên Cloudinary (mục 18).
- Có từ trước, ngoài phạm vi: console báo `Please use show on visible elements` của Tabler khi bấm nút đổi sáng/tối ở thanh đầu trang.
