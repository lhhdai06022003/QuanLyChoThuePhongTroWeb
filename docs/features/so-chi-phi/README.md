# Sổ chi phí và lợi nhuận

Giai đoạn 1 của lộ trình sau triển khai Azure (xem mục "Lộ trình sau triển khai Azure" trong [README danh mục](../README.md)). Mục tiêu: chủ trọ biết **lãi thật** của từng tháng, từng chi nhánh. Hệ thống ghi phiếu chi cho điện nước, sửa chữa, lương, thuế và các khoản vận hành khác; lợi nhuận bằng thực thu trừ chi phí.

| Tài liệu | Trạng thái |
| --- | --- |
| [spec.md](spec.md) | v2, người dùng đã duyệt 13/12/2026 (chốt 4 câu ở mục 9 theo đề xuất) |
| [plan.md](plan.md) | 8 task; mã Task 1–7 đã có trên nhánh, phần kiểm thử DB và trình duyệt còn chờ môi trường test |
| Code | Entity, migration, service/store, màn Phiếu chi, tab Lợi nhuận và Excel, KPI Dashboard, tool AI cho Admin |

- **Nhánh:** `feature/so-chi-phi` (từ `master` = `d3ee3e6`).
- **Schema:** có, thêm một bảng mới `phieu_chi` và một migration mới. Không đổi bảng cũ.
- **Phạm vi:** cổng quản lý. Không đụng cổng khách thuê và cổng khách vãng lai.

## Trạng thái kiểm chứng 23/12/2026

- Build solution thành công; Domain 148/148, Application 2942/2942, test đọc file Excel 5/5 đạt. `node --check` cho ba file JS mới/sửa và `git diff --check` đều đạt.
- Test Web và PostgreSQL đã viết nhưng chưa chạy được: máy không có `QLCTPT_TEST_CONNECTION_STRING`, Docker daemon không hoạt động. Chỉ chạy trên database có tên kết thúc `_test` hoặc `_integration_test`; tuyệt đối không trỏ test vào DB thật.
- Chưa thử giao diện sáng/tối/375px bằng trình duyệt vì Web và DB test chưa chạy. Xem [review.md](review.md) để biết các bước còn cần xác nhận trước khi gộp nhánh.

Ba điểm người dùng đã chốt ngày 09/12/2026, trước khi viết spec:

1. Nhân viên và Admin đều ghi phiếu chi; nhân viên chỉ ghi ở chi nhánh được phân công.
2. Không có bước duyệt phiếu. Ghi là tính ngay; sửa và hủy phải có lý do.
3. Lợi nhuận tính theo dòng tiền: tiền thực thu trong tháng trừ tiền chi trong tháng. Chỉ Admin xem lợi nhuận.

## Bàn giao Task 3–8 (14/12/2026)

Người nhận: Thuận. Làm tiếp trên nhánh `feature/so-chi-phi`, theo [plan.md](plan.md) từ Task 3; spec mục 8 là danh sách ca cần test.

Đã có sẵn:

- Task 1: entity `PhieuChi` (có `Huy`), enum `DanhMucChiPhi`, `HinhThucChi`, `PhieuChiConfiguration`, migration `AddPhieuChi`. Không sửa migration này; cần đổi schema thì tạo migration mới.
- Task 2: quyền `EmployeeActionCodes.ExpenseWrite`; `Application/Features/PhieuChis/` gồm DTO, `IPhieuChiStore`, `IPhieuChiService`, `PhieuChiService`, `PhieuChiNhan` (nhãn danh mục, hình thức chi cho Web dùng mà không tham chiếu Domain). Test `PhieuChiServiceTests` + `Fakes/FakePhieuChiStore`.

Cần biết trước khi làm Task 3:

1. **DI chưa đăng ký.** `IPhieuChiService` chưa có trong `Application/DependencyInjection.cs`. Môi trường Development kiểm DI lúc khởi động, nên phải đăng ký service **cùng lúc** với `IPhieuChiStore` ở Task 3, nếu không web không chạy.
2. **Ranh giới tháng do service tính.** `PhieuChiService.ChuanHoa` đổi tháng giờ VN sang khoảng `[TuUtc, DenUtc)` trong `PhieuChiLoc`; store chỉ lọc `NgayChi >= TuUtc && NgayChi < DenUtc`, không tự cộng giờ.
3. **Hợp đồng của store** ghi trong chú thích `IPhieuChiStore`: `GetChiNhanhAsync`, `GetPhongAsync`, `GetSuCoAsync` trả `null` khi không có hoặc đã xóa mềm; `GetTongAsync` luôn bỏ phiếu đã hủy, kể cả khi `HienPhieuHuy = true`; `allowedBranchIds = null` là Admin, danh sách rỗng là không thấy gì; `GetForUpdateAsync` trả entity được theo dõi, service lưu qua `IUnitOfWork`. `DanhMucText`, `HinhThucChiText`, `CoTheSua` của DTO do service điền, store để trống.
4. **Trùng sự cố:** unique index `IX_phieu_chi_YeuCauSuCoId` (lọc phiếu chưa hủy). `EfUnitOfWork` đổi lỗi này thành `UniqueConstraintViolationException`, service đã bắt.
5. Quy tắc chung của repo vẫn áp dụng: bốn tầng, phân quyền chi nhánh, thời gian UTC, giao diện theo skill `giao-dien-quan-ly`, không chạy hai lượt `dotnet test` song song, test tích hợp chỉ chạy trên DB tên `*_test`.

Kiểm chứng lúc bàn giao (13–14/12/2026): build PASS; `Domain.UnitTests` 148/148; `Application.UnitTests` 2938/2938; `Infrastructure.IntegrationTests` 741 PASS, 1 skip. `Web.IntegrationTests` chưa chạy sau Task 1–2.
