# Spec: Cải tiến giao diện ghi điện nước (cổng quản lý)

- **Trạng thái:** v2, người dùng duyệt cùng [plan.md](plan.md) ngày 19/12/2026. Người dùng đã đồng ý: bố cục ba phần, nháp trên từng máy, và **chốt luôn từng phòng khi đi ghi số** (v1 chỉ lưu nháp).
- **Nhánh dự kiến:** `feature/ghi-dien-nuoc`, tách từ `feature/chi-so-dau-ky` (cùng sửa `chot-dien-nuoc.js`).
- **Phạm vi:** màn `QuanLyNhaTro/ChotDienNuoc`. Không đụng trang của người thuê.
- **Schema, API, quy tắc tính tiền:** không đổi.

## 1. Vì sao làm

Người quản lý ghi điện nước theo ba cách, cả ba đều xảy ra: cầm điện thoại đi từng phòng, ghi giấy rồi về nhập trên máy tính, hoặc dùng ảnh đồng hồ (quản lý chụp hoặc khách gửi). Màn hiện tại chỉ là một bảng dùng chung cho cả ba.

| Vướng | Nguyên nhân trong code hiện tại |
|---|---|
| Không biết phòng nào chưa ghi | Ô số mới điền sẵn số cũ (`renderRow`), nên phòng chưa ghi và phòng không dùng đều hiện "Chưa dùng" |
| Dễ chốt thiếu số | "Chốt tất cả" nhận cả phòng mới có ảnh của một đồng hồ, đồng hồ kia gửi đi bằng số cũ, tức tiêu thụ 0 |
| Mất số đã gõ | Đổi chi nhánh, tháng, năm là `loadData()` vẽ lại ngay, không lưu nháp |
| Phải kéo ngang | Bảng 11 cột, ở màn 1366px không thấy hết |
| Điện thoại phải cuộn nhiều | Mỗi phòng là một thẻ cao; Enter nhảy sang điện của phòng sau, không sang nước cùng phòng |
| Duyệt ảnh chậm | Mở modal từng phòng, từng đồng hồ |

**Đạt khi:** nhìn vào biết ngay còn phòng nào chưa ghi; ghi xong một dãy phòng trên điện thoại không phải cuộn tìm; duyệt hết ảnh của chi nhánh mà không phải đóng mở từng phòng; không mất số khi lỡ tải lại trang.

## 2. Các hướng đã cân nhắc

| Hướng | Được | Mất |
|---|---|---|
| Chỉ dọn lại bảng | Ít việc, sửa được lỗi dễ gây sai số | Đi ghi bằng điện thoại và duyệt ảnh vẫn chậm |
| Chia đôi màn hình (danh sách, ảnh và ô nhập) | Hợp duyệt ảnh | Nhập hàng loạt từ giấy chậm hơn bảng, không hợp điện thoại |
| **Một màn, ba phần (đã chọn)** | Mỗi cách ghi có chỗ phù hợp, chung một danh sách và một luồng chốt | Nhiều việc hơn, nên chia ba đợt |

**Đưa số từ điện thoại về máy tính:** đã cân nhắc lưu nháp trên server, nhưng chọn chốt luôn từng phòng. Chốt rồi vẫn Chốt lại được khi hóa đơn còn nháp, nên không cần thêm endpoint và quy tắc cho số nháp. Đánh đổi: hóa đơn nháp của phòng được tạo ngay, và khách không gửi thêm ảnh cho kỳ đó được nữa.

## 3. Phần 1: Bảng nhập

### 3.1 Đầu màn

- Chọn chi nhánh; kỳ có nút lùi, tiến một tháng cạnh ô tháng và năm. Nhớ chi nhánh chọn lần trước trên máy; nếu chỉ có một chi nhánh thì tự chọn. Link từ Việc cần làm và thông báo (`chiNhanhId`, `thang`, `nam`, `phongTroId`) được ưu tiên và vẫn nháy đúng phòng.
- Hai nút: **Đi ghi số** (phần 2) và **Duyệt ảnh (n)** (phần 3, ẩn khi n = 0).
- Thanh tiến độ "Đã chốt x/y phòng" giữ lại.

### 3.2 Trạng thái phòng và nút lọc

Mỗi phòng có đúng một trạng thái, xét từ trên xuống:

| Trạng thái | Điều kiện |
|---|---|
| Đã khóa | `isRowLocked` như hiện nay, kèm lý do |
| Đã chốt | `isDaChot` và không có số sửa dở |
| Chờ chốt | Có đủ số điện và số nước hợp lệ (gõ tay hoặc từ ảnh đã xác nhận) |
| Chờ duyệt ảnh | Chưa đủ số, và đồng hồ còn thiếu có ảnh đang chờ người xác nhận |
| Chưa ghi | Còn lại. Đã có một trong hai số thì ghi rõ "Thiếu số nước" hoặc "Thiếu số điện" |

Nút lọc kèm số đếm: Tất cả, Chưa ghi, Chờ duyệt ảnh, Chờ chốt, Đã chốt, Đã khóa; thêm **Bất thường** lọc các phòng đang có cảnh báo (phòng này vẫn giữ trạng thái ở trên). Nút có số đếm 0 thì ẩn, trừ Tất cả. Ô tìm kiếm vẫn có và kết hợp với nút lọc. Đang gõ số mà phòng đổi trạng thái thì dòng **không biến mất ngay**; chỉ lọc lại khi bấm nút lọc.

### 3.3 Cột

Bốn cột: **Phòng** (tên phòng, người đại diện, ô "Bắt đầu theo dõi từ kỳ này" nếu có), **Điện (cũ → mới)**, **Nước (cũ → mới)**, **Trạng thái** (kèm nút ảnh đồng hồ và nút Chốt của riêng phòng đó). Từ 1024px trở lên không kéo ngang.

- **Ô số mới để trống khi chưa ghi.** Coi là chưa ghi khi kỳ chưa chốt, số mới trên server bằng 0 hoặc bằng số cũ, và không có ảnh chính thức (kỳ nháp tạo lúc khách gửi ảnh có số mới bằng số cũ).
- **Không dùng điện hoặc nước:** gõ lại đúng số cũ, màn hiện "Không dùng" và tính là đã ghi.
- **Số từ ảnh:** chỉ điền vào ô khi ảnh đã xác nhận, kèm biểu tượng máy ảnh. Ảnh chưa xác nhận thì ô để trống, có nút "Duyệt ảnh" mở phần 3 ngay tại phòng đó. Máy đọc chưa ai xem thì không hiện như một số đã ghi.
- **Phòng đã chốt** hiện số dạng chữ, có nút **Sửa số** để mở ô nhập rồi **Chốt lại**. Tránh gõ nhầm vào số đã chốt.
- Cảnh báo bất thường và gợi ý giữ nguyên nội dung, hiện dưới ô.

### 3.4 Bàn phím

- **Enter:** điện → nước cùng phòng → điện phòng kế chưa khóa, theo thứ tự đang hiển thị. Hợp với nhập từ giấy.
- **↑ ↓:** cùng cột, sang phòng trên hoặc dưới. **← →:** đổi giữa điện và nước như hiện nay.

### 3.5 Chốt

- Một thanh dưới đáy: "n phòng chờ chốt", nút **Chốt n phòng**, nút **Bỏ thay đổi** (hỏi lại trước khi xóa nháp). Bỏ nút "Chốt tất cả" phía trên vì trùng việc.
- **Bỏ cột STT và cột ô chọn phòng.** Thay vào đó hộp xác nhận liệt kê các phòng sắp chốt, tick sẵn, bỏ tick phòng nào muốn để lại.
- Chỉ phòng **đủ cả hai số** mới vào danh sách. Bấm Chốt riêng một phòng còn thiếu thì báo thiếu số nào và đưa con trỏ tới ô đó.
- Giữ nguyên: lý do khi nhập tay, khung "Bắt đầu theo dõi", một phòng lỗi thì cả nhóm không được chốt, dữ liệu gửi `SaveChotDienNuoc`. Chốt lỗi thì nháp còn nguyên.

### 3.6 Nháp

- Lưu trong trình duyệt của từng máy, theo tài khoản + chi nhánh + kỳ: số điện, số nước đang gõ, ô "Bắt đầu theo dõi" và chỉ số đầu kỳ. Không lưu tên người thuê.
- Mở lại đúng kỳ thì số nháp hiện lại, kèm dòng "Đã khôi phục số đang ghi dở". Đổi kỳ, đổi chi nhánh, tải lại trang đều không mất.
- **Nháp cũ không được đè số mới:** nếu số cũ, số đã chốt hoặc trạng thái chốt trên server đã khác lúc lưu nháp, hoặc phòng đã bị khóa, thì bỏ nháp của phòng đó và báo tên phòng.
- Chốt xong phòng nào thì xóa nháp phòng đó. Nháp quá 60 ngày tự xóa. Trình duyệt chặn bộ nhớ thì màn vẫn chạy, chỉ không có nháp và không hiện chữ "đã lưu nháp".
- Giới hạn đã thống nhất: nháp trên điện thoại chưa thấy được ở máy tính cho tới khi chốt. Đi ghi số chốt từng phòng nên chỉ phòng còn thiếu số hoặc chốt chưa được mới nằm ở nháp. Riêng số từ ảnh đã xác nhận nằm trên server nên máy nào cũng thấy.

### 3.7 Điện thoại (dưới 768px)

Mỗi phòng là một thẻ gọn: tên và trạng thái một dòng, điện một dòng, nước một dòng. Nút **Đi ghi số** nổi bật ở đầu màn.

## 4. Phần 2: Đi ghi số

Mở toàn màn hình, dùng chung danh sách, nháp và quy tắc kiểm tra với bảng.

- Mỗi lần một phòng: tên phòng, người đại diện, "Phòng 3/20"; điện rồi nước, mỗi dòng có số cũ, ô nhập lớn (bàn phím số) và nút chụp ảnh; bên dưới là mức dùng hoặc cảnh báo.
- **Đủ cả hai số:** nút chính là **Chốt, sang phòng kế**. Chốt đúng phòng đang đứng bằng `SaveChotDienNuoc`, server nhận xong mới sang phòng sau. Đang gửi thì khóa nút để không chốt hai lần.
  - Số gõ tay tự kèm lý do "Nhân viên ghi số trực tiếp tại phòng", không hỏi từng phòng. Số từ ảnh đã xác nhận không cần lý do.
  - Có cảnh báo bất thường, hoặc phòng đang tick "Bắt đầu theo dõi từ kỳ này", thì hỏi lại một lần trước khi chốt.
- **Còn thiếu số:** nút chính đổi thành **Để sau, sang phòng kế**. Số đã gõ giữ ở nháp, phòng vẫn là "Chưa ghi".
- **Số nhỏ hơn số cũ:** báo tại chỗ, không chốt được; sửa số, hoặc bấm "Để sau" để bỏ số sai và đi tiếp.
- **Chốt không được** (mất mạng, không có quyền, phòng vừa bị khóa): hiện lý do, giữ nháp, ở lại phòng đó, có nút **Thử lại** và **Để sau**.
- **Sửa phòng vừa chốt:** lùi lại phòng đó, bấm **Sửa số** rồi **Chốt lại**, theo đúng điều kiện khóa hiện nay.
- Mở vào phòng chưa ghi đầu tiên theo thứ tự danh sách, bỏ qua phòng đã chốt và phòng khóa. Phòng khóa chỉ vì kỳ trước mà có ô "Bắt đầu theo dõi" thì không bỏ qua. Có nút lùi, tiến và danh sách chọn nhanh phòng. Vuốt ngang không làm trong đợt này.
- Phòng có ô "Bắt đầu theo dõi từ kỳ này" thì ô đó có ở đây, tick vào thì nhập được số đầu kỳ.
- Hết danh sách: màn tổng kết "Đã chốt x, còn y phòng" với nút **Xem phòng còn lại** và **Về bảng**.
- Nút Quay lại của điện thoại đóng chế độ này, không rời trang.

**Chụp ảnh:** chụp xong thì nén và tải lên bằng luồng sẵn có, rồi hiện "Máy đọc được 1398" với nút **Dùng số này**; sửa được trước khi bấm. Bấm là xác nhận ảnh, vì người ghi đang đứng trước đồng hồ; sau đó vẫn phải bấm Chốt, trừ khi phòng đủ hai ảnh và server đã tự chốt. Máy không đọc được hoặc số bất thường thì hiện ô ghi chú bắt buộc như modal hiện nay. Mất mạng lúc tải ảnh thì báo lỗi, cho thử lại, số gõ tay vẫn còn. Không có hàng đợi ảnh khi mất mạng.

Nút chụp bị tắt kèm lý do khi server không cho tải ảnh. Phòng bị khóa vì kỳ trước chưa chốt, dù đã tick "Bắt đầu theo dõi", cũng chưa tải ảnh được cho tới khi chốt kỳ này (`MeterUploadRules` hiện tại); gõ tay vẫn được.

## 5. Phần 3: Duyệt ảnh

- Gom mọi ảnh đang chờ xác nhận của chi nhánh trong kỳ, đi theo phòng, điện rồi nước. Nguồn gửi (khách hay nhân viên) và giờ gửi hiện rõ.
- Mỗi lần một ảnh: ảnh lớn có phóng to và xoay, số cũ, ô số điền sẵn số máy đọc, mức dùng, cảnh báo. Máy tính: ảnh bên trái, số bên phải. Điện thoại: ảnh trên, số dưới.
- Nút **Đúng, ảnh kế tiếp** xác nhận rồi sang ảnh sau; **Bỏ qua** để lại chờ duyệt. Ghi chú bắt buộc khi máy không đọc được hoặc số bất thường, như hiện nay. Số nhỏ hơn số cũ thì không xác nhận được.
- Một đồng hồ có nhiều ảnh chờ: hiện ảnh mới nhất, có lối xem ảnh khác. Xác nhận xong một ảnh thì không hỏi tiếp các ảnh còn lại của đồng hồ đó.
- Việc ít gặp (đổi đồng hồ, quay vòng, sửa số đã xác nhận, đọc lại ảnh, tải ảnh thay khách) vẫn ở modal hiện có, có nút **Mở chi tiết** để sang.
- Duyệt xong hiện "Đã duyệt x, bỏ qua y" và về bảng. Màn duyệt ảnh **không** gọi chốt kỳ. Riêng phòng đã xác nhận đủ ảnh điện và nước thì server tự chốt kỳ và tạo hóa đơn nháp, theo luồng [hóa đơn tự động](../hoa-don-tu-dong/spec.md) có từ trước (ghi rõ 20/12/2026).
- Tài khoản không có quyền duyệt thì không xác nhận được: theo cờ `coTheXacNhan` server trả về, màn không tự suy quyền.

## 6. Kỹ thuật

- **Không thêm endpoint.** Danh sách phòng: `GetDanhSachPhongs`. Ảnh: `AnhChiSo`, `AnhChiSo/TaiLen`, `AnhChiSo/{id}/XacNhan`. Cảnh báo: `KiemTraBatThuong`. Phần 3 tìm phòng có ảnh chờ từ `trangThaiAnhDien/Nuoc` (đọc được, lỗi, không đọc được) khi chưa có ảnh chính thức, rồi tải ảnh từng phòng lúc tới lượt, tải trước một phòng.
- **Một nguồn số liệu:** cả ba phần đọc và ghi cùng một trạng thái trong JS; hàm tính trạng thái phòng và kiểm hợp lệ viết một lần.
- **Tách file JS** theo việc: trạng thái và nháp, bảng, đi ghi số, duyệt ảnh. `chot-dien-nuoc.js` vẫn được trang nạp (test hiện có kiểm tên file này).
- **CSS:** `diennuoc.css` dùng chung với trang người thuê và Đối chiếu thanh toán, nên kiểu mới chỉ áp trong `.dn-page` và các khung mới.
- Chuỗi từ server đưa vào HTML qua `escapeHtml` hoặc `.text()`. Theo skill `giao-dien-quan-ly`: sáng, tối, 375px, nút trên điện thoại cao từ 44px.

## 7. Không làm

- Trang gửi ảnh của người thuê (để đợt sau).
- Nháp chung giữa các máy, ghi khi mất mạng hoàn toàn, nhập từ Excel.
- Đổi quy tắc chốt, hóa đơn tự động, mô hình đọc ảnh.

## 8. Thứ tự làm và kiểm tra

| Đợt | Nội dung | Người dùng kiểm tay |
|---|---|---|
| 1 | Bảng, nút lọc, nháp, chốt (mục 3) | Nhập từ giấy, tải lại trang, chốt nhiều phòng, chốt lại, ô "Bắt đầu theo dõi" |
| 2 | Đi ghi số (mục 4) | Đi hết một dãy phòng trên điện thoại, chốt từng phòng, chụp ảnh, mở máy tính thấy đủ số |
| 3 | Duyệt ảnh (mục 5) | Duyệt ảnh khách gửi và ảnh quản lý chụp |

Mỗi đợt xong thì dừng cho người dùng kiểm rồi mới sang đợt sau.

- **Tự động:** build; test hiện có của màn và của luồng chốt phải đạt; thêm test Web kiểm trang có các khung mới và file JS được nạp. Logic trạng thái và nháp có test JS chạy bằng `node --test` trong `tests/browser/` (cách dự án đang dùng), không thêm công cụ mới.
- **Trình duyệt:** sáng, tối, 375px, 1024px, 1366px; script `soat-giao-dien.js` không còn LỖI.
- **Ca bắt buộc kiểm:** phòng chỉ có ảnh điện đã xác nhận không được chốt với nước bằng 0; nháp cũ không đè số đã chốt ở máy khác; phòng không dùng nước gõ lại số cũ thì chốt được; bỏ tick một phòng trong hộp xác nhận thì phòng đó không bị chốt; đi ghi số mà mất mạng lúc chốt thì số còn nguyên và thử lại được; bấm nhanh hai lần chỉ chốt một lần.
