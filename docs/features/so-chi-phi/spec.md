# Spec: Sổ chi phí và lợi nhuận

- **Trạng thái:** v2, người dùng đã duyệt (13/12/2026), chốt cả 4 câu hỏi ở mục 9 theo đề xuất. Ba điểm ở [README](README.md) chốt từ 09/12/2026.
- **Nhánh:** `feature/so-chi-phi` (từ `master` = `d3ee3e6`).
- **Phạm vi:** cổng quản lý (`Areas/QuanLyNhaTro`) và tầng Application/Infrastructure tương ứng.
- **Schema:** thêm bảng `phieu_chi`, hai enum lưu `int`, một migration mới `AddPhieuChi`. Không đổi bảng hay migration cũ.

## 1. Bối cảnh trong code hiện tại

| Điểm | Hiện trạng | Ảnh hưởng |
|---|---|---|
| Chi phí | Không có bảng hay khái niệm chi phí. Chỉ có `YeuCauSuCo.ChiPhiSuaChua` (decimal 18,2), và khoản này chỉ được thêm vào hóa đơn của khách khi `CongVaoHoaDon = true` (`InvoiceIncidentLines`) | Không biết chủ trọ đã chi bao nhiêu, nên không tính được lãi |
| Thu tiền | Sổ `LichSuThanhToan` gắn với hóa đơn: `SoTienThanhToan`, `PhuongThucThanhToan` (`TienMat`, `ChuyenKhoan`, `CanTruTienCoc`), `NgayThanhToan` (UTC), `IsDeleted` | Là nguồn "thực thu" cho lợi nhuận |
| Thực thu đã có | `AiAssistantStore.GetRevenueAsync`: cộng dòng `LichSuThanhToan` chưa xóa mềm, hóa đơn chưa xóa, theo khoảng `NgayThanhToan`, lọc chi nhánh qua `HoaDon.HopDong.PhongTro.ChiNhanhId` | Lợi nhuận dùng đúng cách tính này, không đặt định nghĩa thứ hai |
| Báo cáo | `BaoCaoService`, 5 tab (`BaoCaoTab`), tab Doanh thu chặn Admin ở `KiemTraAsync(chiAdmin: true)`; Excel qua `BaoCaoExcelExporter` | Thêm tab thứ sáu theo đúng mẫu |
| Bảng điều khiển | `DashboardService`: `DoanhThuThangNay` chỉ có giá trị với Admin (`CoXemDoanhThu`) | KPI chi phí và lợi nhuận theo cùng mẫu |
| Trợ lý AI | `AiToolCatalog`: `StaffTools` = `ManagerTools` bỏ `DoanhThuChiNhanh` | Tool lợi nhuận theo cùng mẫu chỉ Admin |
| Quyền | Hằng số trong `EmployeeActionCodes` (`ValidActionsSet`, `AdminOnlySet`), không lưu DB. Nhân viên có mọi quyền không thuộc nhóm Admin ở chi nhánh được phân công | Thêm quyền mới không cần migration |
| Ảnh chứng từ | `IMeterImageStorageService.UploadAsync` trả `(Url, PublicId)`, đã dùng cho minh chứng giữ chỗ (`hold-payment-proofs`) | Dùng lại cho ảnh hóa đơn/biên nhận của phiếu chi |

## 2. Khái niệm

- **Phiếu chi:** một lần chủ trọ hoặc nhân viên chi tiền cho việc vận hành nhà trọ. Ví dụ: trả tiền điện nước cho EVN/công ty nước, trả thợ sửa, trả lương, nộp thuế phí, trả internet, mua thiết bị.
- **Không phải phiếu chi:** hoàn tiền cọc cho khách khi thanh lý và hoàn tiền giữ chỗ. Đây là trả lại tiền của khách, không phải chi phí vận hành, và đã có luồng riêng.
- **Thực thu của tháng:** tổng `LichSuThanhToan` chưa xóa mềm, hóa đơn chưa xóa, có `NgayThanhToan` nằm trong tháng theo giờ Việt Nam. Tổng này **gồm cả dòng cấn trừ cọc**: tiền cọc chỉ thành doanh thu khi được cấn trừ (quyết định 05/11/2026). Tiền đặt cọc và giữ chỗ chưa cấn trừ không tính.
- **Chi phí của tháng:** tổng phiếu chi chưa hủy có `NgayChi` nằm trong tháng theo giờ Việt Nam.
- **Lợi nhuận của tháng** = thực thu − chi phí. Có thể âm; khi âm thì hiện rõ "Lỗ".

## 3. Dữ liệu

### 3.1 Entity `PhieuChi` (bảng `phieu_chi`)

| Trường | Kiểu | Ghi chú |
|---|---|---|
| `PhieuChiId` | int identity | Khóa chính |
| `MaPhieu` | text, bắt buộc | Dạng `PC-{MaChiNhanh}-{yyMM}-{seq}` theo tháng của `NgayChi`, giống cách sinh `MaHopDong`. Chỉ để hiển thị, không unique ở DB |
| `ChiNhanhId` | int, FK `chi_nhanh` | Bắt buộc. Chi phí chung cũng phải chọn một chi nhánh (mục 9.1) |
| `PhongTroId` | int?, FK `phong_tro` | Không bắt buộc. Nếu có thì phòng phải thuộc `ChiNhanhId` |
| `DanhMuc` | enum `DanhMucChiPhi` (int) | Mục 3.2 |
| `SoTien` | decimal(18,2) | Số VND nguyên, > 0 (`InvoiceMoney.IsWholeVnd`); check constraint `"SoTien" > 0` |
| `NgayChi` | timestamptz (UTC) | Người dùng nhập ngày giờ Việt Nam, Web đổi sang UTC qua `VietnamTime`. Không cho chọn ngày sau hôm nay |
| `NoiDung` | text, bắt buộc, ≤ 500 ký tự | Ví dụ "Tiền điện tháng 11 – EVN" |
| `HinhThucChi` | enum `HinhThucChi` (int) | `TienMat = 0`, `ChuyenKhoan = 1` |
| `AnhChungTuUrl`, `AnhChungTuPublicId` | text? | Ảnh hóa đơn/biên nhận, không bắt buộc. Tối đa 1 ảnh, JPG/PNG/WebP ≤ 5 MB, thư mục Cloudinary `expense-proofs` |
| `YeuCauSuCoId` | int?, FK `yeu_cau_su_co` | Khi tạo từ gợi ý sự cố (mục 5.3). Unique index có lọc `"IsDeleted" = false`: mỗi sự cố có tối đa một phiếu chi còn hiệu lực |
| `NguoiTaoId`, `NgayTao` | int FK `nguoi_dung`, UTC | Ai ghi, lúc nào |
| `NguoiSuaId`, `NgaySua`, `LyDoSua` | int?, UTC?, text? | Lần sửa gần nhất. Lịch sử đầy đủ để GĐ2 (nhật ký thao tác) |
| `IsDeleted`, `NguoiHuyId`, `NgayHuy`, `LyDoHuy` | bool, int?, UTC?, text? | Hủy = xóa mềm, bắt buộc có lý do |

Index: `(ChiNhanhId, NgayChi)` cho báo cáo theo tháng, `YeuCauSuCoId` (unique có lọc).

### 3.2 Enum `DanhMucChiPhi`

| Giá trị | Tên hiển thị |
|---|---|
| `DienNuoc = 0` | Điện nước trả nhà cung cấp |
| `SuaChuaBaoTri = 1` | Sửa chữa, bảo trì |
| `Luong = 2` | Lương, thù lao |
| `ThuePhi = 3` | Thuế, phí, lệ phí |
| `InternetVeSinh = 4` | Internet, rác, vệ sinh |
| `MuaSamThietBi = 5` | Mua sắm thiết bị |
| `Khac = 99` | Khác |

`Domain.Enums` chứa enum, có `[Description]` như `PhuongThucThanhToan`. Thêm danh mục sau này chỉ thêm giá trị enum, không đổi schema.

## 4. Quyền

- Thêm hằng `Expense.Write` (`EmployeeActionCodes.ExpenseWrite`) vào `ValidActionsSet`, **không** vào `AdminOnlySet`.
- Mọi phương thức service phía quản lý nhận `actorId` làm tham số đầu, lấy phạm vi qua `IEmployeeAccessService.GetScopeAsync`, từ chối khi không xác định được phạm vi. Store nhận `allowedBranchIds` (`null` = Admin).

| Việc | Admin | Nhân viên |
|---|---|---|
| Xem danh sách phiếu chi | Mọi chi nhánh | Mọi phiếu ở chi nhánh được phân công, kể cả phiếu người khác ghi (mục 9.4) |
| Tạo phiếu chi | Mọi chi nhánh | Chi nhánh được phân công, cần `Expense.Write` |
| Sửa, hủy phiếu chi | Mọi phiếu | Phiếu ở chi nhánh được phân công, `NgayChi` thuộc tháng hiện tại hoặc tháng trước theo giờ Việt Nam (mục 9.3). Khi sửa, cả ngày chi cũ và ngày chi mới đều phải nằm trong khoảng này |
| Tab Lợi nhuận, Excel lợi nhuận | Có | Không: 403, chặn ở Application bằng `EmployeeAccessScope.IsAdmin`, đứng trước kiểm tham số như tab Doanh thu |
| KPI chi phí và lợi nhuận ở Bảng điều khiển | Có | `null`, không hiện ô |
| Tool AI `LoiNhuanChiNhanh` | Có | Không có trong `StaffTools` |

Nhân viên **được** thấy tổng chi phí của chi nhánh mình trên màn Phiếu chi (họ là người ghi), nhưng không thấy thực thu và lợi nhuận.

## 5. Màn Phiếu chi `/QuanLyNhaTro/PhieuChi`

Controller mới `PhieuChiController`, chỉ điều phối; lỗi đổi sang HTTP bằng `this.ToErrorResult(...)`. Thêm mục "Phiếu chi" vào menu, đặt gần "Lịch sử thanh toán". Giao diện theo skill `giao-dien-quan-ly`.

### 5.1 Danh sách

- Bộ lọc: chi nhánh (Select2, chỉ chi nhánh được phép), tháng (mặc định tháng hiện tại theo giờ Việt Nam), danh mục, ô tìm theo nội dung/mã phiếu.
- Ô tổng phía trên: tổng chi theo bộ lọc và số phiếu.
- Bảng DataTables: Mã phiếu, Ngày chi, Chi nhánh, Phòng, Danh mục (badge), Nội dung, Số tiền (`VndFormat.Money`), Hình thức, Người ghi, biểu tượng ảnh chứng từ, nút Sửa/Hủy.
- Không hiện phiếu đã hủy. Thêm công tắc "Hiện phiếu đã hủy" để đối chiếu, dòng hủy hiện lý do.

### 5.2 Tạo và sửa (modal)

- Trường: chi nhánh, phòng (không bắt buộc, lọc theo chi nhánh), danh mục, số tiền, ngày chi, hình thức, nội dung, ảnh chứng từ.
- Sửa: hiện đủ trường như khi tạo, thêm ô "Lý do sửa" bắt buộc. Đổi ảnh thì xóa ảnh cũ trên Cloudinary sau khi lưu thành công.
- Hủy: hộp thoại SweetAlert hỏi lý do (bắt buộc). Hủy không xóa ảnh, để còn đối chiếu.
- Kiểm tra ở Application: số tiền nguyên > 0, ngày chi không sau hôm nay, phòng thuộc chi nhánh, chi nhánh và phòng chưa xóa mềm, nội dung không rỗng. Nhân viên sửa/hủy phiếu ngoài tháng hiện tại và tháng trước thì nhận lỗi "Phiếu chi của tháng đã khóa sổ, liên hệ Admin"; nút Sửa/Hủy của các dòng đó ẩn với nhân viên.
- Nhân viên tạo phiếu mới với ngày chi cũ hơn tháng trước cũng bị chặn với cùng lý do; Admin không bị giới hạn.

### 5.3 Gợi ý từ sự cố

Khối thu gọn phía trên bảng: **"Sự cố đã sửa chưa ghi phiếu chi"**.

- Điều kiện: `YeuCauSuCo` chưa xóa, `TrangThai = DaHoanThanh`, `ChiPhiSuaChua > 0`, phòng thuộc chi nhánh được phép, chưa có phiếu chi còn hiệu lực trỏ tới. Gồm **cả hai** loại `CongVaoHoaDon` (mục 9.2): sự cố khách trả qua hóa đơn có nhãn "Khách trả qua hóa đơn", vì chủ trọ vẫn trả thợ còn tiền khách trả đã nằm trong thực thu.
- Mỗi dòng: phòng, tiêu đề sự cố, ngày xử lý, chi phí, nút **Ghi phiếu chi**. Bấm thì mở modal đã điền sẵn: chi nhánh và phòng của sự cố, danh mục `SuaChuaBaoTri`, số tiền = `ChiPhiSuaChua`, ngày chi = `NgayXuLy` (trống thì hôm nay), nội dung "Sửa chữa: {tiêu đề sự cố}". Người dùng vẫn sửa được trước khi lưu.
- Lưu thành công thì sự cố biến khỏi gợi ý. Hủy phiếu thì sự cố quay lại gợi ý.
- Nếu hai người cùng bấm, unique index chặn phiếu thứ hai; service trả lỗi "Sự cố này đã có phiếu chi".

## 6. Báo cáo: tab "Lợi nhuận"

- Thêm `BaoCaoTab.LoiNhuan`, slug `loi-nhuan`. Tab chỉ hiện với Admin. Nhân viên gõ thẳng URL thì bị chuyển về tab Công nợ, như cách tab Doanh thu đang làm.
- Bộ lọc dùng chung của màn Báo cáo: khoảng tháng (từ – đến) và chi nhánh.
- Khối KPI: tổng thực thu, tổng chi phí, lợi nhuận (âm thì ghi "Lỗ" màu đỏ), tỷ suất lợi nhuận = lợi nhuận / thực thu (thực thu = 0 thì hiện "—").
- Biểu đồ Chart.js: cột thực thu và chi phí theo tháng, đường lợi nhuận.
- Bảng 1, theo tháng: Tháng, Thực thu, Chi phí, Lợi nhuận.
- Bảng 2, chi phí theo danh mục trong khoảng: Danh mục, Số phiếu, Số tiền, Tỷ lệ %.
- Bảng 3, chỉ khi chọn "Tất cả chi nhánh": theo chi nhánh, gồm Chi nhánh, Thực thu, Chi phí, Lợi nhuận.
- Ranh giới tháng tính theo giờ Việt Nam: đầu tháng 00:00 UTC+7 đổi sang UTC rồi lọc `>= from` và `< to`, giống `GetRevenueAsync`.
- Mỗi con số ghi rõ cách tính bằng dòng chú thích nhỏ, theo quy ước "số liệu không đá nhau" của `bang-dieu-khien-van-hanh`. Ví dụ: "Thực thu: tiền khách đã trả theo ngày thanh toán, gồm cấn trừ cọc. Khác tab Doanh thu (tính theo kỳ hóa đơn)."
- Xuất Excel: thêm `XuatLoiNhuan` vào `BaoCaoExcelExporter`, ba sheet giống ba bảng, tên file `BaoCao_loi-nhuan_{yyyyMM}_{yyyyMM}.xlsx`.
- Store: thêm vào `IBaoCaoStore` hai truy vấn gom nhóm ở DB: thực thu theo (tháng VN, chi nhánh) và phiếu chi theo (tháng VN, chi nhánh, danh mục). Không tải từng dòng lên bộ nhớ. Phần ghép số ở builder mới `BaoCaoLoiNhuanBuilder`.

## 7. Bảng điều khiển và trợ lý AI

- `DashboardDataDto`: thêm `decimal? ChiPhiThangNay` và `decimal? LoiNhuanThangNay`, chỉ tính khi `laAdmin` (trong khối `if (laAdmin)` đang có), nhân viên nhận `null`. Hai ô KPI mới bấm tới tab Lợi nhuận của tháng hiện tại.
- Trợ lý AI: tool `LoiNhuanChiNhanh(thang, nam)` trả thực thu, chi phí, lợi nhuận theo từng chi nhánh của một tháng. Thêm vào `ManagerTools`, loại khỏi `StaffTools` cùng `DoanhThuChiNhanh`. `AiToolExecutor` kiểm lại vai trò như các tool khác.

## 8. Kiểm thử

| Tầng | Nội dung |
|---|---|
| `Domain.UnitTests` | Enum `DanhMucChiPhi`, `HinhThucChi` có `Description`; phương thức hủy trên entity (nếu đặt ở entity) không cho hủy lần hai |
| `Application.UnitTests` (fake `FakeEmployeeAccessService`, `FixedTimeProvider`, `FakeProofStorage`) | Tạo/sửa/hủy: số tiền không nguyên hoặc ≤ 0, ngày chi ở tương lai, phòng khác chi nhánh, thiếu lý do sửa/hủy, nhân viên ghi chi nhánh không được phân công (Forbidden), phạm vi không xác định (fail closed), nhân viên tạo/sửa/hủy phiếu ngoài tháng hiện tại và tháng trước (bị chặn; Admin được). Lợi nhuận: nhân viên 403 trước kiểm tham số; tháng không có thu hoặc chi; lợi nhuận âm; tỷ suất khi thực thu = 0. Gợi ý sự cố: chỉ đúng điều kiện mục 5.3. Dashboard: nhân viên nhận `null` |
| `Infrastructure.IntegrationTests` | Migration tạo đúng bảng, index, check constraint; unique index sự cố chặn phiếu thứ hai nhưng cho tạo lại sau khi hủy; truy vấn gom nhóm theo tháng giờ Việt Nam (phiếu lúc 23:30 ngày cuối tháng giờ VN thuộc tháng đó); thực thu bỏ dòng thanh toán xóa mềm và hóa đơn đã xóa; lọc `allowedBranchIds` |
| `Web.IntegrationTests` | Nhân viên GET tab `loi-nhuan` và Excel lợi nhuận bị chặn; nhân viên POST phiếu chi vào chi nhánh khác bị 403; chống giả mạo (antiforgery) trên POST; test kiến trúc vẫn xanh |
| Trình duyệt | Màn Phiếu chi, modal, gợi ý sự cố, tab Lợi nhuận, Bảng điều khiển: sáng, tối, 375px; chụp ảnh vào `hinhanhprojectdemo` |

`has-pending-model-changes` phải sạch sau khi thêm migration; migration thử trên DB test trước (skill `kiem-tra-migration`).

## 9. Quyết định khi duyệt (13/12/2026)

1. **Chi phí chung** (thuế chung, phần mềm): bắt chọn một chi nhánh; `ChiNhanhId` bắt buộc.
2. **Sự cố khách trả** (`CongVaoHoaDon = true`) mà chủ trọ đã trả thợ: có hiện trong gợi ý, kèm nhãn "Khách trả qua hóa đơn".
3. **Khóa sổ tháng cũ:** nhân viên chỉ tạo/sửa/hủy phiếu có `NgayChi` thuộc tháng hiện tại hoặc tháng trước (giờ Việt Nam); Admin không giới hạn.
4. **Nhân viên xem phiếu:** thấy mọi phiếu chi ở chi nhánh được phân công, kể cả phiếu người khác ghi.

## 10. Ngoài phạm vi

- Duyệt phiếu chi (người dùng đã chốt không duyệt).
- Chi định kỳ tự động (ví dụ lương hằng tháng tự sinh phiếu).
- Phân bổ một khoản chi cho nhiều chi nhánh.
- Nhật ký sửa đầy đủ từng lần: để GĐ2 "Nhật ký thao tác". GĐ1 chỉ giữ lần sửa gần nhất và lần hủy.
- Lợi nhuận theo kỳ hóa đơn (người dùng chọn theo dòng tiền).
- Đổi cách tính tab Doanh thu hiện có.
