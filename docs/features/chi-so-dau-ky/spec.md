# Spec: Bắt đầu theo dõi điện nước từ một kỳ (chỉ số đầu kỳ)

- **Trạng thái:** v2 (15/12/2026): bỏ cột mới theo ý người dùng, suy ra kỳ bắt đầu từ dữ liệu có sẵn. Người dùng duyệt 16/12/2026 (giữ tên ô "Bắt đầu theo dõi từ kỳ này", Q2: không bắt buộc lý do).
- **Nhánh:** `feature/chi-so-dau-ky` (từ `master` = `d3ee3e6`).
- **Phạm vi:** cổng quản lý, màn Chốt điện nước, và các quy tắc "kỳ trước chưa chốt" ở Application/Infrastructure.
- **Schema:** không đổi. Không thêm cột, không migration.

## 1. Vấn đề

Một chủ trọ bắt đầu dùng TroSync khi khách đã ở từ trước (hoặc nhập lại dữ liệu sau khi deploy) không chốt được kỳ đầu tiên đúng:

| Chỗ chặn | Code hiện tại | Hậu quả |
|---|---|---|
| Chỉ số cũ của kỳ đầu luôn bằng 0 | `CreateDraftPeriodAsync` lấy cũ từ `GetNearestPreviousReadingAsync`, phòng chưa có kỳ nào thì trả `(0, 0)`. `DienNuocPhongReq.ChiSoDienCu/ChiSoNuocCu` gửi lên nhưng `DienNuocService` không chuyển cho workflow | Kỳ đầu tính tiền điện nước từ 0: đồng hồ 2.401 kWh thành tiêu thụ 2.401 kWh |
| Phòng có hợp đồng tháng trước thì kỳ trước phải chốt | `ApprovePeriodsAsync` (dòng ~1272), `DienNuocService.GetDanhSachDienNuocAsync` (khóa dòng), `MeterUploadRules` (chặn tải ảnh), `AutoInvoiceStore` (2 chỗ, `KyTruocChuaChot`) | Hợp đồng bắt đầu 01/2026 mà tới 12/2026 mới dùng hệ thống thì phải chốt lần lượt từ kỳ 01, mỗi kỳ đều tính từ 0 |

## 2. Khái niệm

**Kỳ bắt đầu theo dõi** của một phòng: kỳ chốt điện nước đầu tiên của phòng trong hệ thống, có chỉ số cũ do người chốt nhập (số đọc trên đồng hồ đầu kỳ), và được đánh dấu là kỳ bắt đầu. Các tháng trước đó coi như đã tính tiền ngoài hệ thống.

Chỉ đặt được kỳ bắt đầu khi phòng **chưa có kỳ điện nước nào trước kỳ đang chốt** (kể cả kỳ nháp). Đã có lịch sử thì chỉ số cũ luôn lấy từ kỳ trước như hiện nay; muốn đặt lại mốc thì dùng "Đổi mốc" có sẵn.

## 3. Hành vi

### 3.1 Màn Chốt điện nước

- Với phòng chưa có kỳ nào trước kỳ đang xem, dòng của phòng có ô **"Bắt đầu theo dõi từ kỳ này"**:
  - Tick vào thì hai ô chỉ số cũ (điện, nước) mở để nhập, mặc định 0, và dòng không còn bị khóa vì "kỳ trước chưa chốt".
  - Không tick thì giữ đúng hành vi cũ (cũ = 0, và nếu có hợp đồng tháng trước thì vẫn khóa với lý do cũ).
- Khi đã tick, câu lý do của dòng bị khóa được đổi thành gợi ý: "Phòng chưa có kỳ nào trong hệ thống: tick Bắt đầu theo dõi và nhập chỉ số đầu kỳ, hoặc chốt kỳ trước."
- Phần chênh lệch (kWh, m³) và tiền tạm tính trên dòng tính lại theo chỉ số cũ vừa nhập.

### 3.2 Server khi chốt (`ApprovePeriodsAsync`)

Mỗi phòng trong lô nhận thêm `BatDauTheoDoi` (bool), `ChiSoDienDauKy`, `ChiSoNuocDauKy` (decimal?). Khi `BatDauTheoDoi = true`:

1. Bắt buộc có cả hai chỉ số đầu kỳ, ≥ 0, tối đa 3 chữ số thập phân.
2. Trong transaction, sau khi khóa phòng: nếu phòng đã có kỳ nào trước kỳ này (kể cả nháp, chưa xóa mềm) thì **từ chối cả lô**: "Phòng X đã có kỳ MM/YYYY, chỉ số cũ lấy theo kỳ trước, không đặt kỳ bắt đầu được."
3. Kỳ đã có hóa đơn khóa hoặc kỳ sau đã chốt: giữ các kiểm tra hiện có (từ chối).
4. Bỏ qua kiểm tra "kỳ trước chưa chốt" cho phòng này.
5. Đặt cũ của kỳ = chỉ số đầu kỳ (phương thức domain mới), rồi kiểm tra mới ≥ cũ như hiện nay.
6. Thêm ghi chú duyệt: `[Bắt đầu theo dõi: điện 2.316, nước 412]`.
7. Tính lại hóa đơn nháp liên kết như hiện có.

Khi `BatDauTheoDoi = false` (mặc định): hành vi giữ nguyên hoàn toàn, chỉ số đầu kỳ gửi lên bị bỏ qua.

Chốt lại một kỳ bắt đầu đã duyệt (chưa có hóa đơn khóa, chưa có kỳ sau): được sửa chỉ số đầu kỳ, vẫn qua bước 2.

### 3.3 Các chỗ kiểm tra "kỳ trước chưa chốt" khác

Coi như kỳ trước đã chốt khi **kỳ đang xét là kỳ bắt đầu theo dõi** (định nghĩa ở mục 4):

- `DienNuocService.GetDanhSachDienNuocAsync`: không khóa dòng.
- `AutoInvoiceStore` (2 chỗ): `KyTruocChuaChot = false`, để hóa đơn nháp tự tạo ngay sau khi chốt kỳ bắt đầu.
- `MeterUploadRules` / nơi dựng dữ kiện cho nó: tải ảnh kỳ bắt đầu sau khi đã chốt không bị chặn.

Kỳ ngay sau kỳ bắt đầu: kỳ trước (kỳ bắt đầu) đã chốt nên đi theo quy tắc thường.

### 3.4 Tiền

Không đổi công thức. Tiền điện = (mới − cũ) × đơn giá × tỷ lệ ngày ở, như `HoaDonCalculatorService` hiện nay; chỉ có cũ không còn bị ép về 0.

## 4. Nhận biết kỳ bắt đầu (không thêm cột)

Kỳ bắt đầu theo dõi = kỳ **đã duyệt** (`TrangThaiGhiNhan = DaDuyet`) và **không có kỳ nào trước nó** của cùng phòng (chưa xóa mềm). Không lưu cờ riêng.

Vì sao đúng:

- Kỳ sớm nhất của phòng chỉ duyệt được khi (a) tháng trước phòng không có hợp đồng, nên vốn không cần kiểm kỳ trước, hoặc (b) người chốt đã tick "Bắt đầu theo dõi" (mục 3.2). Cả hai trường hợp đều không cần kỳ trước đã chốt.
- Sau khi kỳ bắt đầu đã duyệt, không chốt chen được kỳ sớm hơn: `ApprovePeriodsAsync` đã từ chối khi phòng có kỳ sau đã chốt (`GetRoomsWithLockingSubsequentPeriodAsync`).
- Kỳ sớm nhất còn nháp (ví dụ tạo do khách tải ảnh) chưa duyệt nên không được miễn: các chỗ ở mục 3.3 vẫn chặn như cũ cho tới khi người chốt tick và duyệt.

Ở Infrastructure, mỗi chỗ ở mục 3.3 thêm điều kiện "không tồn tại kỳ của phòng trước kỳ đang xét" (một `AnyAsync`/truy vấn theo lô, cùng cách lọc `IsDeleted` như `GetNearestPreviousReadingAsync`).

## 5. Không làm

- Không tự đặt kỳ bắt đầu cho phòng: người chốt phải tick (tránh trường hợp quên chốt tháng đầu của hợp đồng mới mà hệ thống tự bỏ qua).
- Không cho đặt chỉ số đầu kỳ qua luồng tải ảnh của khách thuê; chỉ ở màn chốt của quản lý.
- Không sửa việc nhân lượng tiêu thụ với tỷ lệ ngày ở khi hợp đồng bắt đầu giữa tháng (`TinhTienDienNuoc`): ghi nhận là vấn đề riêng, cần quyết định nghiệp vụ.
- Không đổi quyền: dùng `EmployeeActionCodes.MeterReview` như chốt hiện nay.

## 6. Test

- `Domain.UnitTests`: phương thức đặt chỉ số đầu kỳ (âm, mới < cũ, giữ nguyên loại còn lại).
- `Application.UnitTests` (`MeterReadingWorkflowService`, fake store):
  - Phòng chưa có kỳ, có hợp đồng tháng trước, `BatDauTheoDoi = true` → duyệt được, cũ = số nhập, có ghi chú, đánh dấu kỳ bắt đầu.
  - Cùng tình huống, `BatDauTheoDoi = false` → vẫn bị chặn "kỳ trước chưa chốt" (không hồi quy).
  - Phòng đã có kỳ trước, `BatDauTheoDoi = true` → từ chối cả lô.
  - Thiếu hoặc âm chỉ số đầu kỳ → từ chối.
  - Mới < chỉ số đầu kỳ → từ chối.
  - `BatDauTheoDoi = false` kèm chỉ số đầu kỳ → bị bỏ qua, cũ lấy như cũ.
- `Infrastructure.IntegrationTests`: `AutoInvoiceStore` trả `KyTruocChuaChot = false` cho kỳ bắt đầu đã duyệt và vẫn `true` khi kỳ sớm nhất còn nháp; `has-pending-model-changes` không báo thay đổi.
- `Web.IntegrationTests`: POST chốt với `BatDauTheoDoi` từ nhân viên đúng chi nhánh → 200 và hóa đơn nháp đúng tiền; nhân viên chi nhánh khác → bị từ chối.
- Giao diện: soát bằng `soat-giao-dien.js`, xem màn chốt ở sáng/tối/375px, chụp ảnh lưu `hinhanhprojectdemo`.

## 7. Câu hỏi cần chốt

- **Q1.** Đã chốt (15/12/2026): không thêm cột, dùng cách suy ra ở mục 4.
- **Q2.** Đã chốt (16/12/2026): không bắt buộc lý do riêng khi bắt đầu theo dõi, vì ghi chú tự sinh đã ghi chỉ số đầu kỳ; lý do nhập tay của chỉ số mới vẫn bắt buộc như hiện nay.
