# Plan: chỉ số đầu kỳ (bắt đầu theo dõi)

Theo [spec.md](spec.md) v2. Không đổi schema.

| # | Tầng | Việc | Test |
|---|---|---|---|
| 1 | Domain | `DichVuDienNuocCuaPhong.DatChiSoDauKy(dien, nuoc)`: chặn âm, đặt `ChiSoDienCu`/`ChiSoNuocCu` | `Domain.UnitTests` |
| 2 | Application DTO | `ApproveMeterPeriodItem` và `DienNuocPhongReq` thêm `BatDauTheoDoi`, `ChiSoDienDauKy`, `ChiSoNuocDauKy`; `DienNuocPhongRes` thêm `CoTheBatDauTheoDoi`, `LaKyBatDau`, `KhoaViKyTruoc` | |
| 3 | Application store | `IMeterImageStore.GetRoomsWithEarlierPeriodAsync`, `IDienNuocStore.GetRoomIdsWithEarlierPeriodAsync` (một truy vấn cho cả danh sách, kỳ chưa xóa) | fake trong `Fakes/` và fake riêng của từng file test |
| 4 | Application | `ApprovePeriodsAsync`: kiểm chỉ số đầu kỳ; từ chối khi phòng có kỳ trước; miễn kiểm kỳ trước cho kỳ bắt đầu (tick hoặc kỳ đã duyệt không có kỳ trước); đặt cũ; ghi chú `[Bắt đầu theo dõi: …]` | `Application.UnitTests` (6 ca spec mục 6) |
| 5 | Application | `DienNuocService`: chuyển 3 trường mới; danh sách đánh cờ mới, không khóa kỳ bắt đầu đã duyệt | `Application.UnitTests` |
| 6 | Application | `MeterUploadFacts.LaKyBatDau` (mặc định false); `MeterUploadRules` miễn rule 6; nơi dựng dữ kiện cho nhân viên tính cờ này | `Application.UnitTests` |
| 7 | Infrastructure | Hai store mới; `AutoInvoiceStore` (2 chỗ) `KyTruocChuaChot = false` cho kỳ bắt đầu đã duyệt | `Infrastructure.IntegrationTests` |
| 8 | Web | `chot-dien-nuoc.js`: ô tick dưới tên phòng, mở ô chỉ số cũ, mở khóa dòng chỉ bị khóa vì kỳ trước, gửi 3 trường; CSS nhỏ nếu cần | `Web.IntegrationTests` (POST chốt), soát giao diện, trình duyệt |
