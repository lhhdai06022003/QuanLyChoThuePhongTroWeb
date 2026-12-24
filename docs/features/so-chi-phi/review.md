# Rà soát sổ chi phí và lợi nhuận — 23/12/2026

## Đã kiểm tra

- Nhánh `feature/so-chi-phi`: Task 1–2 có sẵn; Task 3–7 đã thêm store và DI, màn Phiếu chi, báo cáo Lợi nhuận/Excel, KPI Dashboard và tool AI. Không đổi migration cũ.
- Quyền: service phiếu chi dùng phạm vi chi nhánh; báo cáo lợi nhuận chặn nhân viên trước khi kiểm khoảng tháng; controller ẩn tab và trả về tab Công nợ khi nhân viên mở URL trực tiếp; tool AI chỉ có trong danh sách Admin.
- Tiền: thực thu lấy sổ thanh toán chưa xóa và hóa đơn chưa xóa, theo `NgayThanhToan`; chi phí lấy phiếu chưa hủy, theo `NgayChi`. Hai khoảng tháng dùng ranh giới UTC+7. Lợi nhuận âm và trường hợp thực thu bằng 0 có unit test.
- Giao diện: Phiếu chi có bộ lọc, tổng, gợi ý sự cố, danh sách và modal; các yêu cầu POST có antiforgery. Tab Lợi nhuận có KPI, biểu đồ, bảng tháng/danh mục/chi nhánh. Dashboard chỉ hiển thị KPI mới với Admin. JavaScript có kiểm tra cú pháp; CSS có bố cục mobile và dark mode.
- Build solution đạt; Domain 148/148, Application 2942/2942, Excel exporter 5/5; `git diff --check` sạch.

## Soát lại sau khi gộp `master` (cùng ngày)

Chạy trên DB test và trình duyệt. Ba lỗi phải sửa, đều tái hiện được trước khi sửa:

| Lỗi | Nguyên nhân | Cách sửa |
| --- | --- | --- |
| Bảng điều khiển và công cụ AI bỏ sót tiền ngày cuối tháng 5, 7, 10, 12 và ba ngày cuối tháng 3 (phiếu 7.000.000 ngày 31/10: Báo cáo đúng, hai chỗ kia ra 0) | Cộng một tháng trên mốc UTC đã lùi 7 giờ (`tuUtc.AddMonths(1)`) | Cộng tháng trên lịch Việt Nam rồi mới đổi sang UTC, ở `DashboardService` và `AiAssistantStore.GetProfitByBranchAsync` |
| Lọc chi nhánh và danh mục ở màn Phiếu chi không có tác dụng | Select2 phát sự kiện `change` của jQuery, code nghe bằng `addEventListener` | Nghe bằng `$(...).on('change')` |
| Phiếu thường bị gắn vào sự cố vừa mở trước đó, phiếu sau bị từ chối "Sự cố này đã có phiếu chi" | `form.reset()` không xóa ô ẩn `YeuCauSuCoId` | `openForm()` luôn đặt lại ô này |

Sửa thêm giao diện: bảng cuộn trong thẻ (hết tràn ngang ở 375px), vừa thẻ ở 1440px; DataTables tiếng Việt; ngày hiện `dd/MM/yyyy HH:mm` và không chọn được ngày sau hôm nay trên máy tính (server vẫn kiểm); ô Chi nhánh có dòng "Chọn chi nhánh"; ô "Lỗ" màu đỏ, số tiền không gãy dòng; bỏ màu gõ cứng trong `phieu-chi.css`; nhãn "Chi phí T12/2026".

Test thêm: `DashboardServiceTests.Admin_ChiPhiLoiNhuan_LayTronThangGioVietNam` (5 tháng) và mốc cuối tháng trong `AiAssistantStoreTests` (đều FAIL trước khi sửa); hai truy vấn lợi nhuận trong `BaoCaoStoreTests`. Hai lỗi JavaScript chỉ kiểm bằng trình duyệt, chưa có test tự động.

| Kiểm chứng | Kết quả |
| --- | --- |
| Build, `has-pending-model-changes`, `git diff --check` | PASS |
| Domain / Application / Infrastructure / Web | PASS 151 / 2968 / 747 (1 bỏ qua) / 1087 |
| `soat-giao-dien.js` cho file đã sửa | 0 LỖI |
| Trình duyệt: Admin tạo, sửa, hủy, ghi từ sự cố, lọc; nhân viên đúng phạm vi và khóa sổ; sáng, tối, 375px | PASS |
| Tải ảnh lên Cloudinary thật | PASS (người dùng tải, AI mở lại được ảnh trên trình duyệt) |
| Quyền nhân viên: chi nhánh khác, tháng khóa sổ, tab, API và Excel lợi nhuận | PASS trên trình duyệt, DB test |
| Hỏi trợ lý AI thật | PASS trên Azure 24/12/2026 (người dùng thử): hỏi lợi nhuận theo chi nhánh sau khi hủy phiếu thử, trả đúng 0; chưa hỏi lúc có số liệu khác 0 |

## Chuẩn hóa tiếng Việt (23/12/2026)

Quét các file khác `master`: đều UTF-8 dạng NFC, một kiểu đặt dấu ("hủy", "hóa"), không còn tiếng Anh do web sinh ra. Người dùng duyệt sửa 7 câu ở màn Phiếu chi:

- Bảng trống: "Không có phiếu chi nào khớp bộ lọc." (câu cũ nói "trong tháng này" cả khi đang lọc hoặc xem tháng khác).
- Lỗi: "Số tiền phải là số nguyên VND lớn hơn 0.", "Ngày chi không hợp lệ."
- Hộp thoại hủy: "Lý do hủy", "Vui lòng nhập lý do hủy."
- Bộ lọc: "Tất cả chi nhánh", "Tất cả danh mục".
- Mô tả trang: "Ghi các khoản chi để theo dõi chi phí của từng chi nhánh."
- Ngày giờ trong bảng: `dd/MM/yyyy HH:mm`.

Kiểm chứng sau khi sửa: Application 2968 PASS; 65 test Web liên quan PASS (không chạy lại toàn bộ Web); soát giao diện 0 LỖI; cả 7 câu đã xem trên trình duyệt.
