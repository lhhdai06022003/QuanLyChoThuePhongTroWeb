# Plan: Cải tiến giao diện ghi điện nước

> **Cho AI thực thi:** làm lần lượt từng task, tick `- [x]` khi xong và có bằng chứng. Plan đã chốt tên file, tên hàm, câu chữ và ca test; phần thân hàm bạn tự viết. Gặp chỗ plan sai với code thật hoặc phải đổi quyết định thì **dừng và hỏi người dùng**, không tự đổi hướng.

**Trạng thái:** người dùng duyệt 19/12/2026. Đợt 1 soát đạt, đợt 2 và 3 làm xong 20/12/2026 ([review.md](review.md)); người dùng yêu cầu làm liền, không dừng giữa hai đợt. Còn lại: người dùng kiểm tay, gồm ảnh đồng hồ thật.

**Mục tiêu:** một màn Điện nước phục vụ ba cách ghi: nhập bảng từ giấy, cầm điện thoại đi ghi, duyệt ảnh đồng hồ.

**Kiến trúc:** logic thuần nằm ở một file không đụng DOM, có test. Một "kho" giữ danh sách phòng, số đang gõ, nháp và mọi lời gọi server. Ba giao diện (bảng, đi ghi số, duyệt ảnh) chỉ đọc và ghi qua kho.

**Công nghệ:** Razor, Tabler 1.4 (Bootstrap 5), jQuery, SweetAlert2, `node --test`, xUnit.

**Spec:** [spec.md](spec.md) (v2). **Bối cảnh và chỗ dễ sai:** [ban-giao.md](ban-giao.md).

## Ràng buộc chung

- Không đổi schema, endpoint, code C# ngoài view và test, `Program.cs`, `.csproj`, `appsettings*`, fixture test. Không thêm gói hay thư viện.
- Nhánh `feature/ghi-dien-nuoc`, làm trong thư mục dự án, **không dùng worktree**. Không commit, push, gộp khi người dùng chưa bảo; commit không có dòng ghi công AI.
- Hết mỗi đợt thì **dừng** cho người dùng kiểm tay. Chỉ sang đợt sau khi người dùng đồng ý.
- Đọc skill `giao-dien-quan-ly` trước khi viết giao diện. File nguồn đang dùng CRLF, giữ nguyên.
- Ẩn, hiện bằng `classList.toggle('d-none', ...)`. Không dùng `style="display: none;"`, `.show()`, `.hide()` trong file mới hoặc viết lại.
- Chuỗi từ server: `escapeHtml(...)` của `site.js` hoặc `.text()`. Không khai báo lại `escapeHtml`.
- POST không tự gắn token: `_Layout` đã gắn qua `$.ajaxSetup`.
- Nút và ô nhập trên điện thoại cao từ 44px.
- `diennuoc.css` còn dùng ở trang khách thuê và Đối chiếu thanh toán: kiểu mới phải nằm dưới `.dn-page`, `#modalDiGhi` hoặc `#modalDuyetAnh`.
- Không chạy hai lượt `dotnet test` cùng lúc.

## Điểm cần chú ý khi review

Các tình huống dễ gặp mà spec không nói rõ, đã gắn test vào task tương ứng:

1. Đổi tháng liên tiếp, phản hồi của tháng cũ về sau: không được đè danh sách tháng mới (Task 2).
2. Nháp trong trình duyệt bị hỏng, hoặc trình duyệt chặn/đầy bộ nhớ: màn vẫn chạy (Task 2).
3. Bấm Chốt hai lần: chỉ gửi một yêu cầu (Task 2).
4. Mất mạng sau khi server đã lưu: tải lại thấy "Đã chốt", không báo nhầm là bỏ nháp khi số giống nhau (Task 1, 2).
5. Hai tab cùng mở một kỳ: ghi nháp phòng này không xóa nháp phòng kia (Task 2).

## File

| File (`W` = `src/QuanLyChoThuePhongTroWeb.Web`) | Việc |
|---|---|
| `W/wwwroot/js/dien-nuoc-trang-thai.js` (mới) | Logic thuần: kiểm số, trạng thái phòng, nháp có còn dùng được không, dữ liệu chốt |
| `W/wwwroot/js/dien-nuoc-kho.js` (mới) | Dữ liệu đang mở, localStorage, AJAX |
| `W/wwwroot/js/chot-dien-nuoc.js` (viết lại) | Bảng, bộ lọc, hộp xác nhận chốt |
| `W/wwwroot/js/dien-nuoc-dung-chung.js` (mới, đợt 2, thêm ngoài plan gốc) | Khung toàn màn hình có nút Quay lại và khung xác nhận số từ ảnh, dùng chung cho đợt 2 và 3 |
| `W/wwwroot/js/dien-nuoc-di-ghi.js` (mới, đợt 2) | Đi ghi số |
| `W/wwwroot/js/dien-nuoc-duyet-anh.js` (mới, đợt 3) | Duyệt ảnh |
| `W/Areas/QuanLyNhaTro/Views/DienNuoc/Index.cshtml` (sửa) | Khung màn |
| `.../DienNuoc/_DiGhiSo.cshtml`, `_DuyetAnh.cshtml` (mới) | Hai khung toàn màn hình |
| `W/wwwroot/css/diennuoc.css` (sửa) | Kiểu của màn |
| `tests/browser/dien-nuoc-trang-thai.test.cjs`, `dien-nuoc-kho.test.cjs` (mới) | Test JS |
| `tests/QuanLyChoThuePhongTroWeb.Web.IntegrationTests/GhiDienNuocTests.cs` (mới) | Soát tĩnh view và script |
| `.../NhomThuTienDot3Tests.cs`, `.../ViewSource.cs` (sửa) | Khớp bảng mới |

## Kiểu dữ liệu dùng chung

- **`phong`**: nguyên một phần tử JSON của `GET /DienNuoc/GetDanhSachPhongs` (`DienNuocPhongRes`, camelCase). Không thêm trường vào đối tượng này.
- **`nhap`**: `{ dien, nuoc, batDau, dienCu, nuocCu }`. Bốn số là **chuỗi** đúng như trong ô nhập, `''` là chưa ghi; `batDau` là boolean.
- **`loai`**: `'dien'` hoặc `'nuoc'`.
- **Trạng thái phòng**: `'da-khoa' | 'da-chot' | 'cho-chot' | 'cho-duyet-anh' | 'chua-ghi'`.

---

# Đợt 1: Bảng nhập

### Task 1: Logic thuần

**File:** tạo `dien-nuoc-trang-thai.js`, `tests/browser/dien-nuoc-trang-thai.test.cjs`.

**Cung cấp** `window.DienNuocTrangThai` (và `module.exports` khi có `module`):

| Hàm | Trả về |
|---|---|
| `docSo(chuoi)` | `null` nếu rỗng; `NaN` nếu không phải số, âm hoặc quá 3 chữ số thập phân; còn lại là số |
| `daCoSo(phong, loai)` | `true` khi `isDaChot`, hoặc có ảnh chính thức của loại đó, hoặc số mới khác 0 và khác số cũ |
| `nhapMacDinh(phong)` | `nhap` từ server: ô số mới là `''` khi `daCoSo` sai; `batDau = laKyBatDau`; `dienCu`, `nuocCu` là số cũ của server |
| `biKhoa(phong, nhap)` | `isLocked && !(khoaViKyTruoc && nhap.batDau)` |
| `ghiDuoc(phong)` | `!isLocked \|\| (khoaViKyTruoc && coTheBatDauTheoDoi)`: phòng ghi được ngay, hoặc ghi được sau khi tick "Bắt đầu theo dõi" |
| `chiSoCu(phong, nhap, loai)` | `docSo` của số đầu kỳ khi `nhap.batDau`, ngược lại là số cũ của server |
| `kiemSo(phong, nhap, loai)` | `'thieu-dau-ky' \| 'trong' \| 'sai' \| 'nho-hon-cu' \| 'hop-le'`, xét theo thứ tự này. `'thieu-dau-ky'` khi `batDau` mà số đầu kỳ rỗng hoặc sai |
| `daSua(phong, nhap)` | Khác `nhapMacDinh`, so bằng **giá trị số** (`"0412"` bằng `"412"`); số đầu kỳ chỉ xét khi `batDau` |
| `coAnhCho(phong, loai)` | Chưa có ảnh chính thức và `trangThaiAnhDien/Nuoc` là 2, 3 hoặc 4 |
| `trangThai(phong, nhap)` | Theo bảng ở mục 3.2 của spec |
| `nhanThieu(phong, nhap)` | `'Thiếu số nước'`, `'Thiếu số điện'` hoặc `'Chưa ghi'` |
| `sapXepPhong(ds)` | Mảng mới, xếp tên phòng theo `localeCompare('vi', { numeric: true })` |
| `vetDongHo(phong, loai)` | Chuỗi gồm số cũ, `isDaChot`, và số mới (chỉ khi đã chốt hoặc có ảnh chính thức) |
| `khoiPhuc(phong, luu)` | `{ nhap, boQua }`. `luu = { nhap, vetDien, vetNuoc, luc }` |
| `taoMucChot(phong, nhap, lyDo)` | Một phần tử của `danhSachPhong` |
| `phongKe(ds, layNhap, idHienTai)` | Id phòng kế **đứng sau** phòng hiện tại có `ghiDuoc` và trạng thái khác `da-chot`; không có thì `null`. `idHienTai = null` thì tìm từ đầu |

Quy tắc của `khoiPhuc`:
- Vết của đồng hồ nào không khớp thì đồng hồ đó về mặc định, đồng hồ kia giữ nháp.
- Ô nháp `''` mà server đã có số thì lấy số server.
- `batDau` và số đầu kỳ bị bỏ khi `!coTheBatDauTheoDoi`. Sau đó phòng vẫn khóa thì bỏ cả nháp.
- `boQua` chỉ là `true` khi có số đã gõ bị bỏ **và khác giá trị** số server.

Quy tắc của `taoMucChot`: giữ đúng tên trường đang gửi trong `collectPayload`/`runChot` cũ. `dienMode`/`nuocMode` là `1` khi có ảnh chính thức, giá trị xác nhận khác `null` và bằng số đang nhập; ngược lại là `2` kèm `lyDo`. Chế độ `1` thì lý do là `null`. `chiSoDienDauKy`, `chiSoNuocDauKy` chỉ có giá trị khi `batDau`.

- [x] **Bước 1: Tạo nhánh.** `git status --short` (chỉ được có `docs/features/ghi-dien-nuoc/`), rồi `git checkout -b feature/ghi-dien-nuoc` từ `feature/chi-so-dau-ky`.
- [x] **Bước 2: Viết test** với hàm dựng mẫu và các ca sau:

```js
const phong = (o = {}) => ({ phongTroId: 1, dichVuDienNuocCuaPhongId: 0, tenPhong: 'A101',
  chiSoDienCu: 100, chiSoDienMoi: 0, chiSoNuocCu: 10, chiSoNuocMoi: 0,
  isDaChot: false, isLocked: false, khoaViKyTruoc: false, coTheBatDauTheoDoi: false, laKyBatDau: false,
  coAnhDienChinhThuc: false, coAnhNuocChinhThuc: false, giaTriDienXacNhanTuAnh: null, giaTriNuocXacNhanTuAnh: null,
  trangThaiAnhDien: null, trangThaiAnhNuoc: null, ...o });
const go = (p, o) => ({ ...T.nhapMacDinh(p), ...o });
```

| Test | Khẳng định |
|---|---|
| `docSo` | `''`→`null`; `'412.5'`→`412.5`; `'0412'`→`412`; `'-1'`, `'abc'`, `'1.2345'`→`NaN` |
| Kỳ nháp do khách gửi ảnh | `phong({ chiSoDienMoi: 100, chiSoNuocMoi: 10 })` → hai ô `''`, trạng thái `chua-ghi` |
| Không dùng | gõ `dien: '100', nuoc: '10'` → `cho-chot` |
| Chỉ ảnh điện đã xác nhận | `phong({ chiSoDienMoi: 150, coAnhDienChinhThuc: true, giaTriDienXacNhanTuAnh: 150, chiSoNuocMoi: 10 })` → `chua-ghi`, nhãn `'Thiếu số nước'` |
| Ảnh chờ duyệt | `trangThaiAnhDien: 2` và chưa gõ → `cho-duyet-anh`; gõ đủ hai số → `cho-chot`; trạng thái ảnh 0, 1, 5 → `chua-ghi` |
| Số nhỏ hơn cũ | `dien: '99'` → `kiemSo` là `nho-hon-cu`, phòng không phải `cho-chot` |
| Đã chốt | không sửa → `da-chot`; sửa hợp lệ → `cho-chot`; gõ lại cùng giá trị `'0150'` → vẫn `da-chot` |
| Bắt đầu theo dõi | phòng `isLocked, khoaViKyTruoc, coTheBatDauTheoDoi`: chưa tick → `da-khoa`; tick, đầu kỳ `2316/412`, mới `2401/418` → `cho-chot`; xóa đầu kỳ nước → `thieu-dau-ky` |
| `taoMucChot` gõ tay | `dienMode 2`, `lyDoNhapThuCongDien` là lý do, `chiSoDienDauKy null` |
| `taoMucChot` từ ảnh | số bằng giá trị xác nhận → `dienMode 1`, lý do `null`; sửa khác đi → `2` |
| `khoiPhuc` còn khớp | trả lại đúng số đã gõ, `boQua false` |
| `khoiPhuc` máy khác đã chốt số khác | lấy số server, `boQua true`; chốt **cùng số** → `boQua false` |
| `khoiPhuc` máy khác xác nhận ảnh điện | điện lấy số server, nước đang gõ vẫn giữ |
| `sapXepPhong` | `['A10','A2','A1']` → `['A1','A2','A10']` |
| `phongKe` | bỏ qua phòng đã chốt và phòng khóa hẳn; **dừng ở** phòng khóa vì kỳ trước mà có ô "Bắt đầu theo dõi"; phòng cuối → `null`; không quay vòng |

- [x] **Bước 3:** `node --test tests/browser/dien-nuoc-trang-thai.test.cjs` → FAIL vì chưa có file.
- [x] **Bước 4:** viết `dien-nuoc-trang-thai.js`, chạy lại → PASS.

### Task 2: Kho dữ liệu, nháp và gọi server

**File:** tạo `dien-nuoc-kho.js`, `tests/browser/dien-nuoc-kho.test.cjs`.

**Dùng:** Task 1. **Cung cấp** `window.DienNuocKho`:

| Hàm | Việc |
|---|---|
| `khoiTao({ nguoiDungId })` | Đặt tài khoản; xóa nháp quá 60 ngày |
| `taiDanhSach(chiNhanhId, thang, nam)` | Promise `{ khoiPhuc: number, boQua: string[] }` (tên phòng). Phản hồi của lần gọi đã cũ thì trả `null` và không đổi dữ liệu |
| `boLoc()` | `{ chiNhanhId, thang, nam }` đang mở |
| `dsPhong()`, `layPhong(id)`, `layNhap(id)` | Đọc dữ liệu; danh sách đã `sapXepPhong` |
| `suaNhap(id, thayDoi)` | Gộp vào `nhap`, ghi localStorage, phát `'nhap'`. Không còn khác mặc định thì xóa nháp phòng đó |
| `boNhap(ids)` | Về mặc định và xóa nháp; `ids = null` là tất cả |
| `lamMoi(ids)` | Tải lại danh sách, chỉ thay các phòng trong `ids`, giữ số đang gõ theo quy tắc `khoiPhuc` |
| `chot(ids, lyDo)` | Gửi `POST /DienNuoc/SaveChotDienNuoc`. Thành công: xóa nháp các phòng đó rồi `lamMoi(ids)`. Lỗi: giữ nguyên nháp, reject `{ message, matMang }` (`matMang` khi `xhr.status === 0`) |
| `dangChot()` | `true` khi đang gửi; gọi `chot` lúc này thì reject `{ dangBan: true }`, không gửi |
| `kiemBatThuong(id, loai)` | Chờ 400ms rồi `GET /DienNuoc/KiemTraBatThuong`. Bỏ qua khi `batDau`, khi `kiemSo` là `trong`, `sai`, và khi số đã đổi lúc phản hồi về |
| `kiemSoAnh(id, loai, giaTri)` | Promise cảnh báo (hoặc `null`) cho số đang nhập ở khung ảnh; không chờ 400ms, không ghi vào `canhBao` |
| `canhBao(id, loai)` | Cảnh báo gần nhất (`{ moTa, mucDo, chiSoGoiY, sanLuongTheoGoiY, ... }`), `null` hoặc `{ loiKiem: true }` |
| `layAnh(id)` | `GET /DienNuoc/AnhChiSo`, trả `data` |
| `taiLenAnh(id, loai, file)` | Nén bằng `MeterImageCompress.compress`, chặn trên 5 MB, `POST /DienNuoc/AnhChiSo/TaiLen` (`loaiDongHo` 0 điện, 1 nước), rồi `lamMoi([id])`; trả `data` của ảnh |
| `xacNhanAnh(id, anhId, giaTri, ghiChu)` | `POST /DienNuoc/AnhChiSo/{anhId}/XacNhan`. Thành công: bỏ số đang gõ của đồng hồ đó, `lamMoi([id])` |
| `khi(ten, ham)` | Nghe `'tai'`, `'phong'` (mảng id), `'nhap'` (id), `'canh-bao'` (id) |
| `luuDuoc()` | `false` khi localStorage không ghi được |

- Khóa nháp: `dn-nhap:v1:{nguoiDungId}:{chiNhanhId}:{nam}-{thang}`, giá trị `{ [phongTroId]: luu }`. Mỗi lần ghi phải **đọc lại từ localStorage rồi chỉ thay phòng đang sửa**.
- Không lưu tên phòng, tên khách. Mọi thao tác localStorage nằm trong `try/catch`; JSON hỏng thì coi như không có nháp.
- `window.refreshDienNuocRow = id => lamMoi([id])` đặt ở file này vì modal ảnh đang gọi nó.

- [x] **Bước 1: Viết test**, nạp hai file bằng `vm` với `window`, `localStorage`, `$` giả (mẫu: `tests/browser/guest-dat-coc.test.cjs`):
  - Gọi kỳ 10 rồi kỳ 11, trả lời kỳ 11 trước, kỳ 10 sau → `dsPhong()` là kỳ 11, lần gọi đầu nhận `null`.
  - `suaNhap` rồi tạo kho mới cùng localStorage → `layNhap` ra đúng số, `khoiPhuc` là 1. Đổi `nguoiDungId` → không thấy nháp.
  - Hai kho chung localStorage: kho A sửa phòng 1, kho B sửa phòng 2 → nháp còn đủ cả hai.
  - localStorage chứa `'{hỏng'` → `taiDanhSach` vẫn thành công. `setItem` ném lỗi → `layNhap` vẫn đúng, `luuDuoc()` là `false`.
  - Gọi `chot([1])` hai lần liền → đúng 1 POST, lần hai reject `dangBan`.
  - POST lỗi mạng → `matMang true`, `layNhap(1)` còn nguyên. POST thành công → khóa nháp không còn phòng 1.
  - `xacNhanAnh` điện khi đang gõ dở nước → nước còn nguyên sau `lamMoi`.
  - Nháp có `luc` cách đây 61 ngày → bị xóa khi `khoiTao`.
- [x] **Bước 2:** `node --test tests/browser/` → test mới FAIL, 13 test cũ PASS.
- [x] **Bước 3:** viết `dien-nuoc-kho.js`, chạy lại → PASS hết.

### Task 3: Khung màn và bảng bốn cột

**File:** sửa `Index.cshtml`, `diennuoc.css`, `NhomThuTienDot3Tests.cs`; viết lại `chot-dien-nuoc.js`; tạo `GhiDienNuocTests.cs`.

**Cung cấp** cho các task sau: `window.DienNuocBang = { veDong(id), capNhatDong(id), chonPhong(id) }`.

Khung `Index.cshtml` (giữ `@inject TimeProvider`, `_ChuaPhanCongBanner`, `_AnhChiSoModal`, `#emptyState`):
- `.dn-page` có `id="dnTrang"` và `data-nguoi-dung-id` lấy từ claim `NameIdentifier`.
- Đầu màn: bỏ `#saveActionArea`, `#btnSaveData`. Giữ id `filterChiNhanh`, `filterThang`, `filterNam`; thêm nút `#btnKyTruoc`, `#btnKySau` (có `aria-label`) ở hai bên.
- `#dnSummary` giữ; thêm `#dnThongBaoNhap`.
- `#dnLoc`: nút `data-loc` = `tat-ca`, `chua-ghi`, `cho-duyet-anh`, `cho-chot`, `bat-thuong`, `da-chot`, `da-khoa`, nút đang chọn có `aria-pressed="true"`. Cạnh đó là ô tìm `#dnTim`.
- `table#dienNuocTable.ts-bang-the`, bốn cột: Phòng, Điện (cũ → mới), Nước (cũ → mới), Trạng thái.
- Thanh đáy `#stickyActionBar` giữ khung, nút `#btnBoThayDoi`, `#btnChotTatCa`.
- Script theo thứ tự: `dien-nuoc-trang-thai.js`, `dien-nuoc-kho.js`, `chot-dien-nuoc.js`, đều có `asp-append-version="true"`.

Bảng:
- **Bỏ DataTables ở màn này**: danh sách không phân trang; tìm và lọc bằng class `d-none` trên dòng.
- Ô có `data-label` `Điện`, `Nước`, `Trạng thái`. Ô tên phòng không có nhãn.
- Giữ class `in-dien-cu`, `in-dien-moi`, `in-nuoc-cu`, `in-nuoc-moi`, `dn-delta`, `dn-anomaly`, `diennuoc-input-td`, `dn-bat-dau-input`, `btn-anh-chi-so`, `row-locked`. Ô nhập `type="number" inputmode="decimal" min="0" step="any"` và có `aria-label` kèm tên phòng.
- Mức dùng: `+85 kWh`, `+6 m³` (`vi-VN`, tối đa 3 số lẻ); bằng 0 là `Không dùng`; trống là `Chưa ghi`; nhỏ hơn cũ là `Mới phải ≥ cũ`.
- Số từ ảnh đã xác nhận có icon `ti-camera`, `title="Số từ ảnh đã xác nhận"`.
- Phòng `da-chot` hiện số dạng chữ và nút **Sửa số**; bấm thì vẽ ô nhập và nút **Chốt lại**. Phòng khóa hiện chữ, lý do, link "Sửa qua hóa đơn" như cũ.
- Phòng `cho-chot` có nút **Chốt**. Phòng `cho-duyet-anh` có nút **Duyệt ảnh**: đợt 1 mở modal ảnh hiện có.
- `veDong` vẽ lại cả dòng, dùng khi tải, tick, sửa số, chốt. `capNhatDong` chỉ đổi mức dùng, cảnh báo, trạng thái và **không thay ô nhập**, để không mất con trỏ khi đang gõ.

- [x] **Bước 1: Sửa và thêm test C#.**
  - `NhomThuTienDot3Tests`: `[InlineData("DienNuoc", "Index.cshtml", 7)]` → `0`; nhãn kiểm của Điện nước đổi thành `"Điện"`, `"Nước"`, `"Trạng thái"`.
  - `GhiDienNuocTests` (không cần DB): `Index_NapBaFileJsDungThuTu`; `Index_BoChotTatCaVaCotChon` (không còn `btnSaveData`, `dnSelectAll`, `>STT<`); `Index_CoDuNutLoc` (đủ 7 `data-loc`); `ManDienNuoc_KhongDungDataTables` (`chot-dien-nuoc.js` không chứa `.DataTable(`); `KhongLuuTenKhachVaoNhap` (`dien-nuoc-kho.js` không chứa `tenNguoiDaiDien`).
- [x] **Bước 2:** `dotnet test tests/QuanLyChoThuePhongTroWeb.Web.IntegrationTests --filter "FullyQualifiedName~GhiDienNuocTests|FullyQualifiedName~NhomThuTienDot3Tests"` → test mới và test vừa sửa FAIL.
- [x] **Bước 3:** viết view và phần vẽ bảng. CSS: từ 1024px không kéo ngang (bỏ `min-width: 1120px` của `.dn-table`); dưới 768px mỗi phòng là thẻ gọn: tên và trạng thái một dòng, điện một dòng, nước một dòng. Xóa luật CSS của cột đã bỏ (`dn-o-chon`, `dn-o-stt`, `dn-selected`, `dn-col-check`). Giữ khối `.diennuoc-input-td .dn-anomaly {` có `min-width: 100%;` vì `RaSoatGiaoDienTests` kiểm.
- [x] **Bước 4:** chạy lại lệnh ở bước 2 → PASS.

### Task 4: Nhập liệu, lọc, nháp

**File:** sửa `chot-dien-nuoc.js`.

- Mở màn: ưu tiên query `chiNhanhId`, `thang`, `nam`, `phongTroId`; rồi chi nhánh nhớ ở `dn-chi-nhanh:{nguoiDungId}`; rồi tự chọn khi chỉ có một chi nhánh. Link từ Việc cần làm chỉ có `thang`, `nam` thì vẫn dùng chi nhánh đã nhớ. `phongTroId` gọi `TroFocus.row(tr, null)`.
- Nút lùi, tiến kỳ qua được ranh giới năm (01/2027 ↔ 12/2026).
- **Enter:** điện → nước cùng phòng → điện phòng kế đang hiện và có ô nhập. **↑ ↓** cùng cột. **← →** đổi điện, nước. Ô vừa tới được chọn hết chữ.
- Lọc và tìm (tên phòng, người đại diện, không phân biệt hoa thường) chạy khi bấm nút lọc, gõ ô tìm, hoặc tải danh sách. **Gõ số không làm dòng biến mất**, chỉ cập nhật số đếm.
- `bat-thuong`: phòng có `canhBao` mang `moTa`. Nút lọc đếm 0 thì ẩn, trừ "Tất cả" và nút đang chọn.
- Tick "Bắt đầu theo dõi": như hành vi hiện có, số đầu kỳ ghi vào `nhap.dienCu`, `nhap.nuocCu`.
- Cảnh báo giữ câu chữ hiện có, gồm nguyên văn `Đổi đồng hồ hoặc quay vòng: mở ảnh đồng hồ.` nằm trong file này. Phòng khôi phục từ nháp thì gọi `kiemBatThuong` lại.
- Thông báo nháp: `Đã khôi phục số đang ghi dở của {n} phòng.` và `Số trên hệ thống đã thay đổi nên bỏ số ghi dở của: {tên phòng}.`
- Thanh đáy hiện khi có phòng `cho-chot` hoặc có số đã sửa: `{n} phòng chờ chốt`, kèm `đã lưu nháp trên máy này` khi `luuDuoc()`. `#btnBoThayDoi` hỏi `Bỏ số đang ghi của {n} phòng?` rồi mới `boNhap(null)`.

- [x] **Bước 1:** viết phần trên.
- [x] **Bước 2:** chạy web bằng cấu hình `web-test-db`, kiểm: gõ 2 phòng rồi tải lại trang, số còn; đổi sang kỳ khác rồi quay lại, số còn; đang lọc "Chưa ghi" mà gõ đủ số thì dòng vẫn ở đó; đi hết 3 phòng chỉ bằng Enter.

### Task 5: Chốt

**File:** sửa `chot-dien-nuoc.js`.

- `#btnChotTatCa` chốt các phòng `cho-chot`, nhãn `Chốt {n} phòng`. Nút trên dòng chốt một phòng.
- Phòng chưa đủ số thì không gửi: báo `Phòng {tên}: thiếu số điện` (hoặc `số nước`, `chỉ số đầu kỳ`), con trỏ về ô đó. Đang lọc làm dòng bị ẩn thì chuyển về "Tất cả" trước.
- Hộp xác nhận (Swal) giữ phần chọn lý do `chip-reason`, khung "Bắt đầu theo dõi từ kỳ này" và câu chữ cũ. Từ 2 phòng trở lên thì thêm danh sách ô tick `.dn-chon-chot`, tick sẵn, dạng `A101: điện 2316 → 2401, nước 412 → 418`. Không tick phòng nào thì báo `Chọn ít nhất một phòng.`
- Phần lý do hiện khi trong danh sách có phòng nhập tay.
- Gửi qua `DienNuocKho.chot`; lúc đang gửi khóa mọi nút chốt. Lỗi thì `showError(message)`, số giữ nguyên.

- [x] **Bước 1:** viết phần trên.
- [x] **Bước 2:** kiểm trên DB test: chốt 3 phòng, bỏ tick 1 → đúng 2 phòng "Đã chốt", phòng kia còn số; phòng chỉ có ảnh điện đã xác nhận không nằm trong danh sách chốt; phòng đã chốt bấm "Sửa số" rồi "Chốt lại" được; kỳ bắt đầu 2316 → 2401, 412 → 418 chốt được.

### Task 6: Kiểm và bàn giao đợt 1

- [x] `node --test tests/browser/` PASS.
- [x] `dotnet build QuanLyChoThuePhongTroWeb.sln`, rồi test toàn bộ theo skill `chay-test-tich-hop`. Không có DB test thì ghi CHƯA CHẠY.
- [x] `node .agents/skills/giao-dien-quan-ly/scripts/soat-giao-dien.js <các file đã sửa>`: 0 LỖI.
- [x] Trình duyệt sáng, tối ở 1366px, 1024px, 375px: không kéo ngang, console không lỗi mới. Mở thêm trang Chỉ số điện nước của khách thuê và Đối chiếu thanh toán để chắc CSS không ảnh hưởng. Ảnh lưu vào `E:\UTE\TieuLuanChuyenNganh\hinhanhprojectdemo`. *(20/12/2026: trang khách thuê đã mở ở 375px và 1366px, bình thường.)*
- [x] Tạo `kiem-thu-tay.md` theo mẫu [chi-so-dau-ky](../chi-so-dau-ky/kiem-thu-tay.md): nhập từ giấy bằng Enter, tải lại trang, đổi kỳ, lọc, chốt nhiều phòng có bỏ tick, chốt lại, phòng không dùng nước, "Bắt đầu theo dõi". Cập nhật `README.md` và báo cáo ngày.
- [x] **DỪNG.** Báo kết quả PASS / FAIL / CHƯA CHẠY và chờ người dùng kiểm tay.

---

# Đợt 2: Đi ghi số

### Task 7: Đi từng phòng và chốt

**File:** tạo `_DiGhiSo.cshtml`, `dien-nuoc-di-ghi.js`; sửa `Index.cshtml` (nút `#btnDiGhi`, nhúng partial), `diennuoc.css`, `ViewSource.cs`, `GhiDienNuocTests.cs`.

**Dùng:** `DienNuocTrangThai`, `DienNuocKho`, `DienNuocBang`. **Cung cấp:** `window.DienNuocDiGhi.mo(phongTroId?)`.

- `#modalDiGhi` là modal Bootstrap `modal-fullscreen`, `data-bs-focus="false"`, `data-bs-keyboard="false"`. Partial nạp script với `asp-append-version="true" defer`.
- Nút **Đi ghi số** hiện khi đã tải danh sách; dưới 768px là `btn-primary` rộng hết hàng.
- Mở thì `history.pushState({ dnCheDo: 'di-ghi' }, '')`; `popstate` đóng modal; nút đóng gọi `history.back()`. Không để sót mục lịch sử khi đóng.
- "Phòng i/n": n là số phòng có `ghiDuoc`, theo thứ tự của bảng. Mở vào `phongKe(ds, layNhap, null)`; không còn phòng nào thì vào thẳng màn tổng kết. Nút lùi, tiến đi qua mọi phòng có `ghiDuoc`, kể cả đã chốt; ô chọn nhanh liệt kê phòng kèm trạng thái.
- Phòng khóa chỉ vì kỳ trước nhưng có ô "Bắt đầu theo dõi": hiện lý do khóa và ô tick, ô nhập mở sau khi tick; chưa tick thì nút chính là `Để sau, sang ...`. Chủ trọ mới dùng hệ thống thì mọi phòng đều ở dạng này, nên không được bỏ qua chúng.
- Đủ hai số hợp lệ: nút `Chốt, sang {tên phòng kế}`; hết phòng thì `Chốt và xem tổng kết`. Gọi `chot([id], 'Nhân viên ghi số trực tiếp tại phòng')`, thành công mới sang.
- Hỏi lại trước khi chốt khi có cảnh báo `Do` hoặc `Vang` (`Số của phòng {tên} bất thường, vẫn chốt?` kèm `moTa`) hoặc đang tick "Bắt đầu theo dõi" (dùng câu của bảng). Cảnh báo đang chờ kiểm thì đợi xong mới chốt.
- Chưa đủ số: nút `Để sau, sang {tên phòng kế}`, giữ nháp. Số sai hoặc nhỏ hơn cũ: báo tại ô, nút `Để sau` xóa số sai đó rồi đi tiếp.
- Chốt lỗi: khung lỗi trong modal có `message`, nút **Thử lại** và **Để sau**, số còn nguyên. Mất mạng: `Mất kết nối. Số đã giữ trên máy này.`
- Phòng đã chốt hiện số dạng chữ và nút **Sửa số** → **Chốt lại**.
- Tổng kết: `Đã chốt {x} phòng, còn {y} phòng`, nút **Xem phòng còn lại** (về `phongKe(..., null)`, ẩn khi y = 0) và **Về bảng**. x là số phòng đang ở trạng thái đã chốt của kỳ.
- Enter: điện → nước → nút chính.

- [x] **Bước 1:** thêm `["Areas/QuanLyNhaTro/Views/DienNuoc/_DiGhiSo.cshtml"] = "dien-nuoc-di-ghi.js"` vào `ViewSource.OwnScripts`; thêm test `DiGhiSo_DungLyDoMacDinh` (file JS chứa đúng câu lý do) và `DiGhiSo_LaModalToanManHinh`. Chạy `--filter "FullyQualifiedName~GhiDienNuocTests|FullyQualifiedName~ViewInlineScriptGuardTests"` → FAIL.
- [x] **Bước 2:** viết view, JS, CSS; chạy lại → PASS.
- [x] **Bước 3:** kiểm ở 375px trên DB test: đi hết 4 phòng (1 đủ số, 1 thiếu nước, 1 số bất thường, 1 "Bắt đầu theo dõi"); tắt mạng trong DevTools lúc chốt rồi bật lại và Thử lại; bấm nhanh hai lần vào Chốt, tab Network chỉ có một POST; nút Quay lại của trình duyệt chỉ đóng chế độ này.

### Task 8: Chụp ảnh khi đi ghi

**File:** sửa `_DiGhiSo.cshtml`, `dien-nuoc-di-ghi.js`.

- Mỗi đồng hồ có nút máy ảnh mở `input type="file" accept="image/jpeg,image/png,image/webp" capture="environment"`.
- Vào phòng thì gọi `layAnh(id)`; `coTheTaiAnh` sai thì tắt nút và hiện `lyDoKhongTheTai` (kỳ khóa thì `lyDoKhoa`).
- Tải xong hiện khung `Máy đọc được {số}` với ô số sửa được và nút **Dùng số này** (gọi `xacNhanAnh`). Không đọc được: `Máy không đọc được số, hãy nhập số trên đồng hồ.`
- Ô ghi chú bắt buộc khi `canLyDo` hoặc cảnh báo `Do`, `Vang` cho số trong khung (gọi `kiemSoAnh`). `Chan` thì khóa nút và nhắc mở ảnh đồng hồ để đổi đồng hồ hoặc quay vòng.
- `coTheXacNhan` sai: `Đã gửi ảnh, chờ người có quyền duyệt.`
- Đang tải mà sang phòng khác: kết quả không hiện ở phòng mới. Phòng cũ tự thành "Chờ duyệt ảnh" nhờ `lamMoi`.
- Xác nhận ảnh xong vẫn phải bấm Chốt, trừ khi phòng đã đủ hai ảnh chính thức: luồng hóa đơn tự động của server tự chốt kỳ (xem review.md), màn hiện "Đã chốt" và nút sang phòng kế.

- [x] **Bước 1:** viết phần trên.
- [x] **Bước 2:** kiểm: chụp, dùng số, chốt → kỳ ghi nguồn từ ảnh (bảng có icon máy ảnh); sang phòng khác khi đang tải; tắt mạng lúc tải, số gõ tay còn nguyên. Môi trường test không có Cloudinary thật thì ghi CHƯA CHẠY và đưa vào kiểm thử tay. *(Bước tải ảnh lên Cloudinary CHƯA CHẠY; phần màn hình và xác nhận ảnh đã kiểm với ảnh có sẵn trong DB test.)*

### Task 9: Kiểm và bàn giao đợt 2

- [x] Lặp lại các lệnh của Task 6 (test JS, build, test toàn bộ, soát giao diện, ảnh chụp).
- [x] Thêm vào `kiem-thu-tay.md`: đi một dãy phòng bằng điện thoại thật hoặc 375px, để sau một phòng, chốt lại phòng ghi nhầm, chụp ảnh, mở máy tính thấy đủ số.
- [x] **DỪNG**, chờ người dùng kiểm tay. *(Người dùng yêu cầu làm liền đợt 3.)*

---

# Đợt 3: Duyệt ảnh

### Task 10: Duyệt lần lượt

**File:** tạo `_DuyetAnh.cshtml`, `dien-nuoc-duyet-anh.js`; sửa `dien-nuoc-trang-thai.js` và test của nó, `Index.cshtml` (nút `#btnDuyetAnh`), `chot-dien-nuoc.js` (nút "Duyệt ảnh" trên dòng), `diennuoc.css`, `ViewSource.cs`, `GhiDienNuocTests.cs`.

**Cung cấp:** `DienNuocTrangThai.hangDoiAnh(ds, layNhap)` → `[{ phongTroId, loai }]`, xếp theo phòng, điện trước nước; chỉ gồm đồng hồ có `coAnhCho` của phòng không khóa và chưa chốt. `window.DienNuocDuyetAnh.mo(phongTroId?)`.

- `#btnDuyetAnh` nhãn `Duyệt ảnh ({n})`, n là độ dài hàng đợi, ẩn khi 0.
- `#modalDuyetAnh`: `modal-fullscreen`, quy tắc lịch sử như Task 7. Từ 768px: ảnh trái, số phải; dưới 768px: ảnh trên, số dưới.
- Hàng đợi chốt lúc mở. Tới mục nào thì `layAnh` phòng đó, tải trước phòng kế. Chọn ảnh mới nhất có `coTheXacNhan`; không còn ảnh nào thì bỏ qua mục. Nhiều ảnh thì có nút `Ảnh khác ({n})`.
- Dùng lại `MeterImageViewer` với id riêng (`duyetAnhStage`, `duyetAnhImg`...), không trùng id của `_AnhChiSoModal`.
- Hiện tên phòng, loại đồng hồ, vị trí `i/n`, nguồn gửi, giờ gửi, số cũ, ô số điền sẵn `giaTriAISo`, mức dùng, cảnh báo. `doTinCayThap` thì nhắc `Độ tin cậy của AI thấp, hãy xem lại số trên ảnh trước khi lưu.`
- Nút `Đúng, ảnh kế tiếp` gọi `xacNhanAnh`; quy tắc ghi chú và `Chan` như Task 8. Enter bằng nút này. `Bỏ qua` sang mục kế, không gọi server.
- Lỗi xác nhận: hiện `message`, ở lại ảnh đó.
- `Mở chi tiết`: ẩn modal này, gọi `openAnhChiSoModal(...)`; modal kia đóng thì mở lại đúng mục và tải lại ảnh, mục đã có ảnh chính thức thì sang mục kế.
- Hết hàng đợi: `Đã duyệt {x} ảnh, bỏ qua {y}`, nút **Về bảng**. Màn không gọi chốt kỳ; server có thể tự chốt theo luồng hóa đơn tự động.

- [x] **Bước 1:** test JS cho `hangDoiAnh`: phòng có cả hai ảnh chờ → điện rồi nước; phòng đã chốt hoặc khóa → không có; đã có ảnh chính thức → không có; đang gõ dở số → vẫn có. Thêm mục `ViewSource` và test `DuyetAnh_KhongTrungIdVoiModalAnh`. Chạy → FAIL.
- [x] **Bước 2:** viết phần trên, chạy lại → PASS.
- [x] **Bước 3:** kiểm trên DB test với ít nhất 3 ảnh chờ (đọc được, không đọc được, bất thường), ở 1366px và 375px, sáng và tối.

### Task 11: Kiểm và bàn giao đợt 3

- [x] Lặp lại các lệnh của Task 6.
- [x] Thêm vào `kiem-thu-tay.md`: duyệt ảnh khách gửi, ảnh quản lý chụp, bỏ qua, mở chi tiết để đổi đồng hồ, duyệt xong rồi chốt.
- [x] Cập nhật `README.md` của module, `docs/features/README.md`, `.agents/hien-trang.md` và báo cáo ngày.
- [ ] **DỪNG**, chờ người dùng kiểm tay và quyết định commit, gộp.
