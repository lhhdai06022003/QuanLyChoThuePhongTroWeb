-- Xóa hẳn chi nhánh CNTEST và dữ liệu đi kèm. Cách chạy: mục "Xóa dữ liệu TEST" trong docs/deployment/nhat-ky-trien-khai-azure.md
-- Script KHÔNG tự COMMIT: đọc kết quả rồi gõ COMMIT; để xóa thật hoặc ROLLBACK; để bỏ.
\set ON_ERROR_STOP on
\pset pager off

BEGIN;

CREATE TEMP TABLE x_cn ON COMMIT DROP AS
  SELECT "ChiNhanhId" AS id FROM chi_nhanh WHERE "MaChiNhanh" = 'CNTEST';
DO $$ BEGIN
  IF (SELECT count(*) FROM x_cn) <> 1 THEN
    RAISE EXCEPTION 'Phải có đúng 1 chi nhánh mã CNTEST, dừng lại.';
  END IF;
END $$;

CREATE TEMP TABLE x_phong ON COMMIT DROP AS
  SELECT "PhongTroId" AS id FROM phong_tro WHERE "ChiNhanhId" IN (SELECT id FROM x_cn);
CREATE TEMP TABLE x_hd ON COMMIT DROP AS
  SELECT "HopDongId" AS id FROM hop_dong WHERE "PhongTroId" IN (SELECT id FROM x_phong);
CREATE TEMP TABLE x_hoadon ON COMMIT DROP AS
  SELECT "HoaDonId" AS id FROM hoa_don WHERE "HopDongId" IN (SELECT id FROM x_hd);
CREATE TEMP TABLE x_dn ON COMMIT DROP AS
  SELECT "DichVuDienNuocCuaPhongId" AS id FROM dich_vu_dien_nuoc_cua_phong WHERE "PhongTroId" IN (SELECT id FROM x_phong);
CREATE TEMP TABLE x_giu ON COMMIT DROP AS
  SELECT "YeuCauGiuChoId" AS id FROM yeu_cau_giu_cho WHERE "PhongTroId" IN (SELECT id FROM x_phong);
CREATE TEMP TABLE x_ttgiu ON COMMIT DROP AS
  SELECT "YeuCauThanhToanGiuChoId" AS id FROM yeu_cau_thanh_toan_giu_cho WHERE "YeuCauGiuChoId" IN (SELECT id FROM x_giu);
CREATE TEMP TABLE x_xem ON COMMIT DROP AS
  SELECT "YeuCauXemPhongId" AS id FROM yeu_cau_xem_phong WHERE "PhongTroId" IN (SELECT id FROM x_phong);

-- Người thuê dính tới CNTEST và không dính tới chi nhánh khác.
CREATE TEMP TABLE x_lk ON COMMIT DROP AS
  SELECT "NguoiThueId" AS nt, "PhongTroId" AS phong FROM hop_dong
  UNION SELECT t."NguoiThueId", h."PhongTroId" FROM chi_tiet_thanh_vien_hop_dong t JOIN hop_dong h USING ("HopDongId")
  UNION SELECT "NguoiThueId", "PhongTroId" FROM yeu_cau_su_co;
CREATE TEMP TABLE x_nt ON COMMIT DROP AS
  SELECT nt AS id FROM x_lk GROUP BY nt
  HAVING bool_and(phong IN (SELECT id FROM x_phong));
-- Giữ lại người có tài khoản không phải khách thuê (Role 2) hoặc còn hồ sơ khách vãng lai.
DELETE FROM x_nt WHERE id IN (
  SELECT u."NguoiThueId" FROM nguoi_dung u
  WHERE u."NguoiThueId" IS NOT NULL
    AND (u."Role" <> 2 OR EXISTS (SELECT 1 FROM khach_vang_lai k WHERE k."NguoiDungId" = u."NguoiDungId")));
CREATE TEMP TABLE x_tk ON COMMIT DROP AS
  SELECT "NguoiDungId" AS id FROM nguoi_dung WHERE "NguoiThueId" IN (SELECT id FROM x_nt);

-- Ảnh chụp số liệu của các chi nhánh còn lại, để so sau khi xóa.
CREATE TEMP TABLE x_truoc ON COMMIT DROP AS SELECT * FROM (VALUES
  ('phòng', (SELECT count(*)::numeric FROM phong_tro WHERE "PhongTroId" NOT IN (SELECT id FROM x_phong))),
  ('hợp đồng', (SELECT count(*) FROM hop_dong WHERE "HopDongId" NOT IN (SELECT id FROM x_hd))),
  ('thành viên', (SELECT count(*) FROM chi_tiet_thanh_vien_hop_dong WHERE "HopDongId" NOT IN (SELECT id FROM x_hd))),
  ('hóa đơn', (SELECT count(*) FROM hoa_don WHERE "HoaDonId" NOT IN (SELECT id FROM x_hoadon))),
  ('tiền hóa đơn', (SELECT coalesce(sum("TongTien"),0) FROM hoa_don WHERE "HoaDonId" NOT IN (SELECT id FROM x_hoadon))),
  ('tiền đã thu', (SELECT coalesce(sum("SoTienThanhToan"),0) FROM lich_su_thanh_toan WHERE "HoaDonId" NOT IN (SELECT id FROM x_hoadon))),
  ('điện nước', (SELECT count(*) FROM dich_vu_dien_nuoc_cua_phong WHERE "PhongTroId" NOT IN (SELECT id FROM x_phong))),
  ('đăng ký dịch vụ', (SELECT count(*) FROM dang_ky_dich_vu WHERE "PhongTroId" NOT IN (SELECT id FROM x_phong))),
  ('sự cố', (SELECT count(*) FROM yeu_cau_su_co WHERE "PhongTroId" NOT IN (SELECT id FROM x_phong))),
  ('phiếu chi', (SELECT count(*) FROM phieu_chi WHERE "ChiNhanhId" NOT IN (SELECT id FROM x_cn))),
  ('giữ chỗ', (SELECT count(*) FROM yeu_cau_giu_cho WHERE "YeuCauGiuChoId" NOT IN (SELECT id FROM x_giu))),
  ('xem phòng', (SELECT count(*) FROM yeu_cau_xem_phong WHERE "YeuCauXemPhongId" NOT IN (SELECT id FROM x_xem)))
) v(muc, gia_tri);

\echo ''
\echo '=== 1. SẼ XÓA người thuê (kiểm kỹ: không được có khách thật) ==='
SELECT n."NguoiThueId", n."HoVaTen", u."TenDangNhap" AS tai_khoan
FROM nguoi_thue n LEFT JOIN nguoi_dung u USING ("NguoiThueId")
WHERE n."NguoiThueId" IN (SELECT id FROM x_nt) ORDER BY 1;

\echo '=== 2. GIỮ LẠI: người thuê không có hợp đồng, hoặc dính cả CNTEST và chi nhánh khác ==='
SELECT n."NguoiThueId", n."HoVaTen", u."TenDangNhap" AS tai_khoan
FROM nguoi_thue n LEFT JOIN nguoi_dung u USING ("NguoiThueId")
WHERE n."NguoiThueId" NOT IN (SELECT id FROM x_nt)
  AND (n."NguoiThueId" NOT IN (SELECT nt FROM x_lk)
    OR n."NguoiThueId" IN (SELECT nt FROM x_lk WHERE phong IN (SELECT id FROM x_phong)))
ORDER BY 1 LIMIT 100;

\echo '=== 3. GIỮ LẠI: nhân viên từng phân công ở CNTEST (chỉ xóa phân công) ==='
SELECT DISTINCT u."NguoiDungId", u."TenDangNhap" FROM nhan_vien_chi_nhanh v JOIN nguoi_dung u USING ("NguoiDungId")
WHERE v."ChiNhanhId" IN (SELECT id FROM x_cn);

\echo '=== 4. Ảnh trên Cloudinary của dữ liệu bị xóa (chép lại nếu muốn xóa ảnh) ==='
SELECT 'phòng' AS loai, "PublicId" AS anh FROM anh_phong_tro WHERE "PhongTroId" IN (SELECT id FROM x_phong)
UNION ALL SELECT 'đồng hồ', "PublicId" FROM anh_chi_so_dong_ho WHERE "DichVuDienNuocCuaPhongId" IN (SELECT id FROM x_dn)
UNION ALL SELECT 'chuyển khoản', m."PublicId" FROM minh_chung_thanh_toan_hoa_don m JOIN yeu_cau_thanh_toan_hoa_don y USING ("YeuCauThanhToanHoaDonId") WHERE y."HoaDonId" IN (SELECT id FROM x_hoadon)
UNION ALL SELECT 'giữ chỗ', "PublicIdHinhAnh" FROM minh_chung_thanh_toan_giu_cho WHERE "YeuCauThanhToanGiuChoId" IN (SELECT id FROM x_ttgiu)
UNION ALL SELECT 'phiếu chi', "AnhChungTuPublicId" FROM phieu_chi WHERE "ChiNhanhId" IN (SELECT id FROM x_cn) AND "AnhChungTuPublicId" IS NOT NULL
UNION ALL SELECT 'sự cố', "HinhAnhUrl" FROM yeu_cau_su_co WHERE "PhongTroId" IN (SELECT id FROM x_phong) AND "HinhAnhUrl" IS NOT NULL;

\echo '=== 5. Đang xóa (chưa lưu) ==='
-- Giữ chỗ và xem phòng
DELETE FROM ap_dung_tien_giu_cho_vao_tien_coc WHERE "YeuCauGiuChoId" IN (SELECT id FROM x_giu) OR "HopDongId" IN (SELECT id FROM x_hd);
DELETE FROM giao_dich_hoan_tien_giu_cho WHERE "QuyetDinhHoanTienGiuChoId" IN
  (SELECT "QuyetDinhHoanTienGiuChoId" FROM quyet_dinh_hoan_tien_giu_cho WHERE "YeuCauGiuChoId" IN (SELECT id FROM x_giu));
DELETE FROM quyet_dinh_hoan_tien_giu_cho WHERE "YeuCauGiuChoId" IN (SELECT id FROM x_giu);
DELETE FROM giao_dich_giu_cho WHERE "YeuCauThanhToanGiuChoId" IN (SELECT id FROM x_ttgiu);
DELETE FROM minh_chung_thanh_toan_giu_cho WHERE "YeuCauThanhToanGiuChoId" IN (SELECT id FROM x_ttgiu);
DELETE FROM lich_su_trang_thai_yeu_cau_thanh_toan_giu_cho WHERE "YeuCauThanhToanGiuChoId" IN (SELECT id FROM x_ttgiu);
DELETE FROM yeu_cau_thanh_toan_giu_cho WHERE "YeuCauThanhToanGiuChoId" IN (SELECT id FROM x_ttgiu);
DELETE FROM lich_su_trang_thai_yeu_cau_giu_cho WHERE "YeuCauGiuChoId" IN (SELECT id FROM x_giu);
DELETE FROM yeu_cau_giu_cho WHERE "YeuCauGiuChoId" IN (SELECT id FROM x_giu);
DELETE FROM lich_su_trang_thai_yeu_cau_xem_phong WHERE "YeuCauXemPhongId" IN (SELECT id FROM x_xem);
DELETE FROM yeu_cau_xem_phong WHERE "YeuCauXemPhongId" IN (SELECT id FROM x_xem);
DELETE FROM khung_gio_xem_phong WHERE "PhongTroId" IN (SELECT id FROM x_phong);
-- Phiếu chi, hóa đơn (chi tiết, sổ thu, lịch sử, minh chứng xóa theo), điện nước
DELETE FROM phieu_chi WHERE "ChiNhanhId" IN (SELECT id FROM x_cn);
DELETE FROM hoa_don WHERE "HoaDonId" IN (SELECT id FROM x_hoadon);
DELETE FROM anh_chi_so_dong_ho WHERE "DichVuDienNuocCuaPhongId" IN (SELECT id FROM x_dn);
DELETE FROM dich_vu_dien_nuoc_cua_phong WHERE "DichVuDienNuocCuaPhongId" IN (SELECT id FROM x_dn);
-- Hợp đồng (thành viên, điều khoản xóa theo), sự cố, phòng (ảnh, dịch vụ xóa theo)
DELETE FROM hop_dong WHERE "HopDongId" IN (SELECT id FROM x_hd);
DELETE FROM yeu_cau_su_co WHERE "PhongTroId" IN (SELECT id FROM x_phong);
DELETE FROM phong_tro WHERE "PhongTroId" IN (SELECT id FROM x_phong);
-- Người thuê test, tài khoản và thông báo của họ
DELETE FROM thong_bao WHERE "NguoiDungId" IN (SELECT id FROM x_tk);
DELETE FROM nguoi_dung WHERE "NguoiDungId" IN (SELECT id FROM x_tk);
DELETE FROM nguoi_thue WHERE "NguoiThueId" IN (SELECT id FROM x_nt);
-- Chi nhánh
DELETE FROM nhan_vien_chi_nhanh WHERE "ChiNhanhId" IN (SELECT id FROM x_cn);
DELETE FROM dich_vu_chi_nhanh WHERE "ChiNhanhId" IN (SELECT id FROM x_cn);
DELETE FROM chi_nhanh WHERE "ChiNhanhId" IN (SELECT id FROM x_cn);

CREATE TEMP TABLE x_sau ON COMMIT DROP AS SELECT * FROM (VALUES
  ('phòng', (SELECT count(*)::numeric FROM phong_tro)),
  ('hợp đồng', (SELECT count(*) FROM hop_dong)),
  ('thành viên', (SELECT count(*) FROM chi_tiet_thanh_vien_hop_dong)),
  ('hóa đơn', (SELECT count(*) FROM hoa_don)),
  ('tiền hóa đơn', (SELECT coalesce(sum("TongTien"),0) FROM hoa_don)),
  ('tiền đã thu', (SELECT coalesce(sum("SoTienThanhToan"),0) FROM lich_su_thanh_toan)),
  ('điện nước', (SELECT count(*) FROM dich_vu_dien_nuoc_cua_phong)),
  ('đăng ký dịch vụ', (SELECT count(*) FROM dang_ky_dich_vu)),
  ('sự cố', (SELECT count(*) FROM yeu_cau_su_co)),
  ('phiếu chi', (SELECT count(*) FROM phieu_chi)),
  ('giữ chỗ', (SELECT count(*) FROM yeu_cau_giu_cho)),
  ('xem phòng', (SELECT count(*) FROM yeu_cau_xem_phong))
) v(muc, gia_tri);

\echo '=== 6. Dữ liệu các chi nhánh còn lại: trước và sau phải bằng nhau ==='
SELECT muc, t.gia_tri AS truoc, s.gia_tri AS sau FROM x_truoc t JOIN x_sau s USING (muc);
DO $$ BEGIN
  IF EXISTS (SELECT 1 FROM x_truoc t JOIN x_sau s USING (muc) WHERE t.gia_tri <> s.gia_tri) THEN
    RAISE EXCEPTION 'Dữ liệu chi nhánh khác bị thay đổi, dừng lại. Gõ ROLLBACK;';
  END IF;
END $$;
SELECT "ChiNhanhId", "MaChiNhanh", "TenChiNhanh" FROM chi_nhanh ORDER BY 1 LIMIT 20;

\echo ''
\echo '>>> CHƯA LƯU. Đúng hết thì gõ COMMIT;   Có gì sai hoặc không chắc thì gõ ROLLBACK;'
