# Chỉ số đầu kỳ: bắt đầu theo dõi điện nước từ một kỳ

Cho phép chốt kỳ điện nước đầu tiên của một phòng với chỉ số cũ đọc trên đồng hồ, khi chủ trọ bắt đầu dùng hệ thống lúc khách đã ở từ trước. Phát hiện ngày 15/12/2026 khi soạn dữ liệu mẫu cho bản Azure: kỳ đầu của phòng luôn tính từ chỉ số 0, và quy tắc "kỳ trước chưa chốt" bắt chốt từ tháng đầu của hợp đồng.

| Tài liệu | Trạng thái |
| --- | --- |
| [spec.md](spec.md) | v2: không đổi schema; người dùng duyệt 16/12/2026 (giữ tên ô, Q2 không bắt buộc lý do) |
| [plan.md](plan.md) | Đã viết 16/12/2026 |
| Code | Xong 16/12/2026, trên nhánh `feature/chi-so-dau-ky` |
| [kiem-thu-tay.md](kiem-thu-tay.md) | 12 mục kiểm thử tay, người dùng kiểm đạt 19/12/2026 |

- **Nhánh:** `feature/chi-so-dau-ky` (từ `master` = `d3ee3e6`).
- **Schema:** không đổi, không migration.
- **Phạm vi:** cổng quản lý, màn Chốt điện nước.

## Cách dùng

1. Mở **Điện nước**, chọn chi nhánh và kỳ (ví dụ 11/2026).
2. Phòng chưa có kỳ điện nước nào trong hệ thống có ô **"Bắt đầu theo dõi từ kỳ này"** dưới tên phòng. Phòng đang khóa vì "kỳ trước chưa chốt" thì lý do khóa gợi ý tick ô này.
3. Tick ô: dòng mở khóa, hai ô **Điện cũ**, **Nước cũ** cho nhập số đọc trên đồng hồ đầu kỳ (viền nét đứt). Nhập chỉ số mới như thường, chênh lệch tính lại ngay.
4. Bấm **Chốt phòng**. Hộp xác nhận ghi rõ phòng nào bắt đầu theo dõi. Sau khi chốt, hóa đơn nháp tự tạo, tiền điện nước tính từ chỉ số đầu kỳ. Ghi chú duyệt có dòng `[Bắt đầu theo dõi: điện …, nước …]`.
5. Từ kỳ sau, phòng chốt như thường, chỉ số cũ lấy từ kỳ bắt đầu.

## Đã làm

| Tầng | Thay đổi |
| --- | --- |
| Domain | `DichVuDienNuocCuaPhong.DatChiSoDauKy` |
| Application | `ApprovePeriodsAsync`: kiểm chỉ số đầu kỳ, từ chối khi phòng đã có kỳ trước, miễn kiểm kỳ trước cho kỳ bắt đầu (tick, hoặc kỳ đã duyệt không có kỳ trước), ghi chú tự sinh (chốt lại thì thay ghi chú cũ). `DienNuocService` chuyển 3 trường mới và trả cờ `CoTheBatDauTheoDoi`, `LaKyBatDau`, `KhoaViKyTruoc`. `MeterUploadRules` miễn quy tắc kỳ trước cho kỳ bắt đầu đã chốt (nhân viên tải ảnh) |
| Infrastructure | `MeterImageStore.GetRoomsWithEarlierPeriodAsync`, `DienNuocStore.GetRoomIdsWithEarlierPeriodAsync`; `AutoInvoiceStore` (bản từng phòng và bản theo lô) không báo `KyTruocChuaChot` cho kỳ bắt đầu đã duyệt |
| Web | `chot-dien-nuoc.js` (ô tick, mở khóa dòng, nhập chỉ số cũ, gửi `batDauTheoDoi`, `chiSoDienDauKy`, `chiSoNuocDauKy`); `diennuoc.css` (ô tick, ô cũ nhập được, bớt đệm ngang ô chỉ số để số 4-5 chữ số không bị cắt, bố cục 375px) |

## Ngoài phạm vi (ghi nhận)

- Hợp đồng bắt đầu giữa tháng thì lượng điện nước bị nhân với tỷ lệ ngày ở (`TinhTienDienNuoc`): đã quyết định và sửa 28/12/2026, tính đủ số đồng hồ, xem [sua-loi-logic](../sua-loi-logic/README.md).
