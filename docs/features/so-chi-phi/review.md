# Rà soát sổ chi phí và lợi nhuận — 23/12/2026

## Đã kiểm tra

- Nhánh `feature/so-chi-phi`: Task 1–2 có sẵn; Task 3–7 đã thêm store và DI, màn Phiếu chi, báo cáo Lợi nhuận/Excel, KPI Dashboard và tool AI. Không đổi migration cũ.
- Quyền: service phiếu chi dùng phạm vi chi nhánh; báo cáo lợi nhuận chặn nhân viên trước khi kiểm khoảng tháng; controller ẩn tab và trả về tab Công nợ khi nhân viên mở URL trực tiếp; tool AI chỉ có trong danh sách Admin.
- Tiền: thực thu lấy sổ thanh toán chưa xóa và hóa đơn chưa xóa, theo `NgayThanhToan`; chi phí lấy phiếu chưa hủy, theo `NgayChi`. Hai khoảng tháng dùng ranh giới UTC+7. Lợi nhuận âm và trường hợp thực thu bằng 0 có unit test.
- Giao diện: Phiếu chi có bộ lọc, tổng, gợi ý sự cố, danh sách và modal; các yêu cầu POST có antiforgery. Tab Lợi nhuận có KPI, biểu đồ, bảng tháng/danh mục/chi nhánh. Dashboard chỉ hiển thị KPI mới với Admin. JavaScript có kiểm tra cú pháp; CSS có bố cục mobile và dark mode.
- Build solution đạt; Domain 148/148, Application 2942/2942, Excel exporter 5/5; `git diff --check` sạch.

## Cần xác nhận trên môi trường test

- Chạy các test tích hợp `PhieuChiSchemaTests`, `PhieuChiTests`, `BaoCaoPageTests`, `AiAssistantStoreTests` và toàn bộ Infrastructure/Web **lần lượt** trên database `_test`. Hiện `QLCTPT_TEST_CONNECTION_STRING` không được cấu hình và Docker daemon không hoạt động.
- Mở trang Phiếu chi, tab Lợi nhuận và Dashboard bằng Admin/nhân viên ở chế độ sáng, tối, màn 375px. Kiểm modal, bộ lọc, ảnh chứng từ và chụp ảnh nếu cần cho báo cáo.
- Kiểm `has-pending-model-changes` khi có `dotnet-ef` và chuỗi kết nối design-time. Máy hiện chưa có lệnh `dotnet ef`.

Chưa gộp `master`; chỉ gộp khi có yêu cầu. Thư mục dữ liệu `Web/App_Data` và `Web/wwwroot/uploads` có sẵn trên máy, không nằm trong thay đổi của module.
