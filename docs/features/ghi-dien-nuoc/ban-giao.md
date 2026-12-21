# Bàn giao: thực thi cải tiến giao diện ghi điện nước

Dành cho AI nhận việc. Viết ngày 19/12/2026. Đọc theo thứ tự: `AGENTS.md` → file này → [spec.md](spec.md) → [plan.md](plan.md).

## 1. Việc được giao

**Chỉ thực thi thay đổi mã nguồn theo [plan.md](plan.md).** Kế hoạch và quyết định thiết kế đã xong, không viết lại. Làm từng đợt, hết đợt thì dừng cho người dùng kiểm tay. Gặp chỗ plan không khớp code hoặc phải đổi quyết định thì dừng và hỏi người dùng.

Hiện trạng: mới có tài liệu trong thư mục này, **chưa commit**. Chưa có dòng code nào. Nhánh đang đứng `feature/chi-so-dau-ky` (`32dfe21`, hơn `master` 1 commit, chưa push). Nhánh `feature/ghi-dien-nuoc` **chưa tạo** (Task 1 tạo).

## 2. Người dùng muốn gì

Người dùng nói cả ba cách ghi đều xảy ra: cầm điện thoại đi ghi, ghi giấy rồi nhập, dùng hình ảnh. Khách thuê cũng chụp được ảnh, nhưng lần này **chỉ cải tiến trang của người quản lý**.

| Đã đồng ý | Nội dung |
|---|---|
| Bố cục | Một màn, ba phần: bảng nhập, đi ghi số, duyệt ảnh |
| Nháp | Lưu trên từng máy (trình duyệt), không lưu trên server |
| Đi ghi số | **Chốt luôn từng phòng**, đủ hai số thì "Chốt, sang phòng kế"; sai thì Chốt lại |
| Tên ô | Giữ "Bắt đầu theo dõi từ kỳ này" |

Người dùng đã duyệt plan ngày 19/12/2026, gồm cả sáu điểm sau:

1. Số máy đọc từ ảnh chưa duyệt không hiện trong bảng, chỉ có nút "Duyệt ảnh".
2. Bỏ cột STT, cột ô chọn phòng và nút "Chốt tất cả"; thay bằng "Chốt n phòng", hộp xác nhận cho bỏ tick từng phòng.
3. Phòng không dùng điện hoặc nước phải gõ lại số cũ; để trống là chưa ghi.
4. Phòng đã chốt chỉ hiện số, bấm "Sửa số" mới sửa được.
5. Enter đi điện → nước → phòng kế (hiện nay Enter đi dọc theo cột).
6. Thứ tự ba đợt: bảng, đi ghi số, duyệt ảnh; mỗi đợt dừng cho người dùng kiểm tay.

## 3. Bản phác người dùng đã xem

Bảng trên máy tính:

```
Khu trọ A · Tháng 11/2026                    [Đi ghi số] [Duyệt ảnh (2)]
[Tất cả 5] [Chưa ghi 1] [Chờ duyệt ảnh 1] [Chờ chốt 2] [Đã chốt 1]
Phòng            Điện (cũ → mới)     Nước (cũ → mới)   Trạng thái
A101 Ng. V. An   2316 → [2401] +85   412 → [418] +6    Chờ chốt
A102 Tr. T. Bình 1310 → [    ]       306 → [   ]       Chưa ghi
A105 V. M. Em    760 → 812 +52       150 → 154 +4      Đã chốt
2 phòng chờ chốt · đã lưu nháp trên máy             [Chốt 2 phòng]
```

Đi ghi số (điện thoại) và duyệt ảnh:

```
‹  A102  Phòng 2/5  ›          A103 · Điện   Ảnh 1/2 · khách gửi
Điện  cũ 1310 [ảnh] [1398]     [        ảnh đồng hồ        ]
              +88 kWh          Số đọc được  cũ 980   [1052]
Nước  cũ 306  [ảnh] [ 311]     +72 kWh
              +5 m³            [Bỏ qua] [Đúng, ảnh kế tiếp]
[ Chốt, sang A103        ]
```

## 4. Code cần biết

| Chỗ | Ghi chú |
|---|---|
| `src/…Web/Areas/QuanLyNhaTro/Views/DienNuoc/Index.cshtml`, `_AnhChiSoModal.cshtml` | View của màn và modal ảnh |
| `src/…Web/wwwroot/js/chot-dien-nuoc.js` | `isRowLocked` 13, phím 50, `loadData` 97, `renderRow` 170, `defaultsOf` 410, `refreshRooms` 513, `collectPayload` 636, `runChot` 712, `chotAll` 872 |
| `src/…Web/wwwroot/js/anh-chi-so-modal.js` | Xác nhận ảnh 330, `applyAnomaly` 418, `checkAnomaly` 497, đổi mốc 544, nén và tải ảnh 738 |
| `src/…Web/wwwroot/css/diennuoc.css` | Dùng chung với trang khách thuê và Đối chiếu thanh toán |
| `src/…Web/Areas/QuanLyNhaTro/Controllers/DienNuocController.cs` | Mọi endpoint cần dùng đã có |
| `src/…Application/Features/DienNuocs/Services/` | `DienNuocService` (danh sách, khóa dòng), `MeterReadingWorkflowService.ApprovePeriodsAsync` 1129, `MeterUploadRules` |

Những chỗ dễ làm sai:

- Kỳ nháp sinh ra khi có người gửi ảnh có **số mới = số cũ**, không phải 0. "Chưa ghi" phải xét cả hai trường hợp.
- `chotAll` hiện nhận phòng chỉ có ảnh của một đồng hồ và gửi đồng hồ kia bằng số cũ (tiêu thụ 0). Spec yêu cầu đủ hai số.
- `GetDanhSachPhongs` không trả số máy đọc được; số này chỉ có ở `AnhChiSo` của từng phòng.
- Xác nhận ảnh ghi số vào kỳ ngay trên server nhưng chưa chốt kỳ. Chốt kiểu nhập tay sẽ bỏ chọn ảnh chính thức.
- `KiemTraBatThuong` tính theo số cũ đã lưu, không dùng được cho phòng đang tick "Bắt đầu theo dõi".
- Phòng khóa vì kỳ trước chưa chốt thì không tải ảnh được, kể cả khi đã tick.
- Chốt tạo hóa đơn nháp ngay. Chốt lại bị khóa khi hóa đơn chờ duyệt, đã chốt, đã phát hành, hoặc kỳ sau đã chốt.
- `MeterReadingSubmissionTests` kiểm trang nạp `chot-dien-nuoc.js` và có lớp `chip-reason`.

## 5. Ràng buộc

- Không đổi schema, endpoint, quy tắc tính tiền, `Program.cs`, `.csproj`, `appsettings*`, fixture test.
- Không commit, push, gộp khi người dùng chưa bảo; commit không có dòng ghi công AI. Người dùng không thích worktree: làm trên nhánh thường trong thư mục dự án.
- Giao diện: đọc skill `giao-dien-quan-ly` trước, chạy script soát trước khi bàn giao, xem sáng, tối, 375px.
- Kiểm trình duyệt bằng DB test (`web-test-db`); kiểm nhánh đang đứng trước khi chạy, vì web tự chạy migration lúc khởi động.
- Không chạy hai lượt `dotnet test` song song. Không có DB test thì ghi CHƯA CHẠY.
