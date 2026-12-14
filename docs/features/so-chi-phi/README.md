# Sổ chi phí và lợi nhuận

Giai đoạn 1 của lộ trình sau triển khai Azure (xem mục "Lộ trình sau triển khai Azure" trong [README danh mục](../README.md)). Mục tiêu: chủ trọ biết **lãi thật** của từng tháng, từng chi nhánh. Hiện app chỉ biết tiền thu vào, không ghi được tiền chi ra (trả tiền điện nước cho nhà cung cấp, sửa chữa, lương, thuế...).

| Tài liệu | Trạng thái |
| --- | --- |
| [spec.md](spec.md) | v2, người dùng đã duyệt 13/12/2026 (chốt 4 câu ở mục 9 theo đề xuất) |
| [plan.md](plan.md) | 8 task, viết 13/12/2026; xong Task 1 (commit `0f87f7a`), Task 2 (chưa commit) |
| Code | Task 1: entity, migration `AddPhieuChi`. Task 2: quyền `Expense.Write`, `PhieuChiService` |

- **Nhánh:** `feature/so-chi-phi` (từ `master` = `d3ee3e6`).
- **Schema:** có, thêm một bảng mới `phieu_chi` và một migration mới. Không đổi bảng cũ.
- **Phạm vi:** cổng quản lý. Không đụng cổng khách thuê và cổng khách vãng lai.

Ba điểm người dùng đã chốt ngày 09/12/2026, trước khi viết spec:

1. Nhân viên và Admin đều ghi phiếu chi; nhân viên chỉ ghi ở chi nhánh được phân công.
2. Không có bước duyệt phiếu. Ghi là tính ngay; sửa và hủy phải có lý do.
3. Lợi nhuận tính theo dòng tiền: tiền thực thu trong tháng trừ tiền chi trong tháng. Chỉ Admin xem lợi nhuận.
