# Plan: Sổ chi phí và lợi nhuận

- **Spec:** [spec.md](spec.md) v2, đã duyệt 13/12/2026.
- **Nhánh:** `feature/so-chi-phi`. Mỗi task một commit (không có dòng Co-Authored-By). Gộp `master` khi người dùng bảo.
- **Cách chạy:** subagent theo task, model theo rủi ro (cột "Model"). Task chạm tiền, quyền hoặc migration giao model lớn; sau mỗi task trưởng nhóm xem diff và chạy test của task trước khi sang task sau.
- **Mẫu để chép:** đường ghi theo `ThanhLyHopDongService` (phạm vi chi nhánh, `EmployeeActionCodes`, unit of work); trang danh sách có lọc theo `LichSuThanhToan` (service, store, controller, `Views/LichSuThanhToan/Index.cshtml`, `wwwroot/js/lich-su-thanh-toan.js`, test cả ba tầng); modal CRUD theo `DieuKhoanMau`.

**Tiến độ 23/12/2026:** xong cả 8 task. Thuận làm Task 3–7; soát lại trên DB test và trình duyệt tìm ra 3 lỗi, đã sửa (xem [review.md](review.md)). Khác plan: test store phiếu chi nằm trong `PhieuChiSchemaTests.cs`; quyền tab/Excel lợi nhuận kiểm ở `BaoCaoPageTests`. Chưa chạy: tải ảnh chứng từ lên Cloudinary thật, hỏi trợ lý AI thật.

## Task 1 — Domain, cấu hình EF, migration (model lớn)

- [x] `Domain/Enums/DanhMucChiPhi.cs`, `Domain/Enums/HinhThucChi.cs` có `[Description]` (spec 3.2).
- [x] `Domain/Entities/PhieuChi.cs`, `[Table("phieu_chi")]`, đủ trường spec 3.1. Phương thức `Huy(nguoiHuyId, lyDo, nowUtc)` không cho hủy lần hai.
- [x] `Infrastructure/Persistence/Configurations/PhieuChiConfiguration.cs`: `SoTien` precision (18,2), check constraint `"SoTien" > 0`, index `(ChiNhanhId, NgayChi)`, unique `YeuCauSuCoId` có `HasFilter("\"YeuCauSuCoId\" IS NOT NULL AND \"IsDeleted\" = false")` (mẫu `HoaDonConfiguration.cs:17-19`), FK `Restrict`.
- [x] `DbSet<PhieuChi>` trong `ApplicationDbContext.cs`.
- [x] Migration `AddPhieuChi` theo skill `kiem-tra-migration`: đọc file migration sinh ra, chỉ có bảng mới; `has-pending-model-changes` sạch; thử `database update` trên DB `*_test`.
- [x] Sửa số bảng 37 → 38 ở `BillingFoundationMappingTests.cs` (dòng ~33, ~141) và `PublicReservationFoundationMappingTests.cs` (dòng ~32, ~288).
- [x] Test Domain: enum có mô tả, `Huy` hai lần ném lỗi.
- **Kiểm:** build; `Domain.UnitTests`; Infrastructure test mapping + một test tạo phiếu, unique sự cố (chặn phiếu thứ hai, cho tạo lại sau khi hủy), check constraint.

## Task 2 — Application: quyền và service phiếu chi (model lớn)

- [x] `EmployeeActionCodes.ExpenseWrite = "Expense.Write"`, thêm vào `ValidActionsSet`.
- [x] `Application/Features/PhieuChis/`: `DTOs/` (danh sách, lọc, tạo/sửa, gợi ý sự cố), `Persistence/IPhieuChiStore.cs` (nhận `allowedBranchIds`), `Services/IPhieuChiService.cs` + `PhieuChiService.cs`. Mọi phương thức public có `int actorId` đầu tiên, trả `ServiceResult`.
- [x] Quy tắc spec 4 và 5.2: tiền nguyên > 0 (`InvoiceMoney.IsWholeVnd`), ngày chi không sau hôm nay, phòng thuộc chi nhánh, chi nhánh/phòng chưa xóa, lý do sửa/hủy bắt buộc, khóa sổ với nhân viên (tháng hiện tại và tháng trước theo giờ VN, qua `TimeProvider`; khi sửa thì xét cả ngày cũ và ngày mới), sự cố đã có phiếu → lỗi rõ ràng.
- [x] `MaPhieu` = `PC-{MaChiNhanh}-{yyMM}-{seq:D3}`, theo `HopDongService.GenerateMaHopDongAsync` (`HopDongService.cs:100-110`), có thử lại khi trùng.
- [x] Ảnh chứng từ qua `IMeterImageStorageService` (thư mục `expense-proofs`, JPG/PNG/WebP ≤ 5 MB); đổi ảnh thì xóa ảnh cũ sau khi lưu thành công; lỗi lưu DB thì xóa ảnh vừa tải lên.
- [x] Gợi ý sự cố theo spec 5.3: cả hai loại `CongVaoHoaDon`, cờ "Khách trả qua hóa đơn".
- [x] Thêm `IPhieuChiService` vào `ScopedServices` của `BranchScopeArchitectureTests.cs`. DI của service dời sang Task 3: môi trường Development kiểm DI lúc khởi động, đăng ký service khi chưa có store thì web không chạy.
- [x] Test `Application.UnitTests/PhieuChiServiceTests.cs` với `FakePhieuChiStore` (mới, trong `Fakes/`), `FakeEmployeeAccessService`, `FixedTimeProvider`, `FakeProofStorage` (`PaymentTestHarness.cs`): đủ các ca ở spec 8.
- **Kiểm:** `Application.UnitTests` toàn bộ.

## Task 3 — Infrastructure: store phiếu chi (model vừa)

- [x] `Infrastructure/Persistence/Features/PhieuChiStore.cs`: danh sách lọc (chi nhánh được phép, khoảng `[TuUtc, DenUtc)` do service tính sẵn theo ranh giới tháng giờ VN, danh mục, từ khóa, có/không phiếu hủy), tổng tiền, lấy theo id, đếm mã theo tiền tố, lưu; gợi ý sự cố.
- [x] DI: `IPhieuChiStore` ở `Infrastructure/DependencyInjection.cs` và `IPhieuChiService` ở `Application/DependencyInjection.cs` (dời từ Task 2).
- [x] `Infrastructure.IntegrationTests/Persistence/PhieuChiStoreTests.cs`: lọc chi nhánh, phiếu 23:30 ngày cuối tháng giờ VN thuộc đúng tháng, bỏ phiếu hủy, gợi ý sự cố đúng điều kiện và biến mất khi có phiếu.
- **Kiểm:** Infrastructure test của lớp mới, theo skill `chay-test-tich-hop`.

## Task 4 — Web: màn Phiếu chi (model vừa, đọc skill `giao-dien-quan-ly` trước)

- [x] `Areas/QuanLyNhaTro/Controllers/PhieuChiController.cs`: `Index`, `DuLieu` (JSON cho DataTables), `Tao`, `Sua`, `Huy`, `GoiYSuCo`; POST có `[ValidateAntiForgeryToken]`; lỗi qua `this.ToErrorResult(...)`; không tham chiếu Domain.
- [x] ViewModel trong `ViewModels/`, đổi ngày VN ↔ UTC bằng `Helpers/VietnamTime.cs`.
- [x] `Views/PhieuChi/Index.cshtml` + `wwwroot/js/phieu-chi.js` (khối gợi ý, bảng, modal, SweetAlert hủy); tiền qua `VndFormat.Money`/`Intl.NumberFormat('vi-VN')`, ngày JS có `timeZone: 'Asia/Ho_Chi_Minh'`; script có `asp-append-version`; Select2/flatpickr qua partial.
- [x] Menu "Phiếu chi" trong `Web/Services/MenuService.cs`, nhóm tiền (gần "Lịch sử thanh toán"), cho cả nhân viên; cập nhật tập URL `NhanVien` trong `MenuNhomTheoViecTests.cs`.
- [x] `Web.IntegrationTests/PhieuChiTests.cs`: nhân viên tạo phiếu ở chi nhánh khác bị chặn, POST thiếu antiforgery bị chặn, nhân viên sửa phiếu tháng đã khóa bị chặn.
- **Kiểm:** script soát giao diện cho file đã sửa; `Web.IntegrationTests`; trình duyệt sáng/tối/375px, chụp `NN-phieu-chi-*.png` vào `hinhanhprojectdemo`.

## Task 5 — Báo cáo: tab Lợi nhuận + Excel (model lớn)

- [x] `BaoCaoTab.LoiNhuan` + slug `loi-nhuan` (`BaoCaoTab.cs`).
- [x] `IBaoCaoStore` + `BaoCaoStore`: thực thu gom theo (tháng VN, chi nhánh), cùng điều kiện với `AiAssistantStore.GetRevenueAsync`; phiếu chi gom theo (tháng VN, chi nhánh, danh mục). Gom nhóm ở DB.
- [x] `BaoCaoLoiNhuanBuilder` + `GetLoiNhuanAsync` trong `BaoCaoService` (`KiemTraAsync(chiAdmin: true)`), DTO ba bảng + KPI (spec 6).
- [x] `IBaoCaoExcelExporter.XuatLoiNhuan` + `BaoCaoExcelExporter`, nhánh mới trong `XuatExcelAsync`.
- [x] Web: `BaoCaoController` chặn tab cho nhân viên như DoanhThu; `Views/BaoCao/Index.cshtml` thêm tab/pane ẩn khi không phải Admin; `wwwroot/js/bao-cao.js` thêm vào TABS và hàm `renderLoiNhuan` (KPI, biểu đồ cột + đường, ba bảng).
- [x] Test: `BaoCaoServiceTests` (nhân viên 403 trước kiểm tham số, lợi nhuận âm, tỷ suất khi thực thu = 0, ca tab/exporter dòng ~174-181 và slug ~282; `FakeBaoCaoStore`, `FakeBaoCaoExcelExporter`); Infrastructure cho hai truy vấn gom nhóm; `BaoCaoPageTests` và `AdminScreenAuthorizationTests` cho URL tab/Excel lợi nhuận.
- **Kiểm:** ba tầng test liên quan; mở Excel thật; trình duyệt sáng/tối/375px.

## Task 6 — Bảng điều khiển (model vừa)

- [x] `DashboardDataDto.ChiPhiThangNay`, `LoiNhuanThangNay` (`decimal?`), tính trong khối `if (laAdmin)` của `DashboardService` (dòng ~84-99); store thêm tổng phiếu chi tháng.
- [x] Đi qua `DashboardController`, `ViewModels/Responses/Dashboard.cs`, `Views/Dashboard/Index.cshtml` (hàng KPI ~138), `wwwroot/js/dashboard.js`; hai ô bấm tới `/QuanLyNhaTro/BaoCao?tab=loi-nhuan` tháng hiện tại.
- [x] Test: nhân viên nhận `null`; Admin đúng số (`FakeDashboardStore`).
- **Kiểm:** Application + Web test Dashboard; trình duyệt cho Admin và nhân viên.

## Task 7 — Trợ lý AI (model vừa)

- [x] `AiToolNames.LoiNhuanChiNhanh`, định nghĩa trong `ManagerTools`, loại khỏi `StaffTools` cùng `DoanhThuChiNhanh`; thực thi trong `AiToolExecutor` dùng store mới của `AiAssistantStore`.
- [x] Sửa số tool: `AiToolExecutorTests.cs` ~468/470 (Admin 9 → 10, nhân viên giữ 8), `AiAssistantServiceTests.cs` ~53/55.
- [x] Test: nhân viên gọi tool bị từ chối; Admin nhận đúng ba số mỗi chi nhánh.
- **Kiểm:** `Application.UnitTests`, Infrastructure test của truy vấn mới.

## Task 8 — Rà soát cuối và bàn giao (model lớn)

- [x] `dotnet build` cả solution; Domain, Application chạy riêng; Infrastructure rồi Web chạy **lần lượt** trên DB test (không song song).
- [x] `has-pending-model-changes` sạch; `git diff --check`; script soát giao diện cho mọi view/JS đã sửa.
- [x] Review theo `.agents/rules/backend_code_review.md` và `frontend_code_review.md`, ghi `review.md`.
- [x] Cập nhật README module, `docs/features/README.md`, `.agents/hien-trang.md`, báo cáo ngày.
