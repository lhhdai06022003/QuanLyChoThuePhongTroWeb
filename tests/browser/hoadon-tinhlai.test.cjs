const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname,
    '../../src/QuanLyChoThuePhongTroWeb.Web/wwwroot/js/hoadon-tinhlai.js'), 'utf8');
const window = {
    escapeHtml: v => String(v ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;'),
    formatVND: n => n + 'đ'
};
vm.runInContext(source, vm.createContext({ window }));
const T = window.HdTinhLai;

test('tổng cuối trừ đúng các dòng tự thêm bị bỏ', () => {
    const xem = { tongMoi: 1225000, dongTuThem: [{ chiTietHoaDonId: 5, thanhTien: 20000 }, { chiTietHoaDonId: 6, thanhTien: 30000 }] };
    assert.equal(T.tongSauKhiBo(xem, []), 1225000);
    assert.equal(T.tongSauKhiBo(xem, [5]), 1205000);
    assert.equal(T.tongSauKhiBo(xem, [5, 6]), 1175000);
});

test('dòng hệ thống: đánh dấu Mới, Bỏ, và hiện gạch ngang khi không có số', () => {
    assert.match(T.dongHeThong({ tenCu: null, tienCu: null, tenMoi: 'Rác', tienMoi: 20000 }), /Mới.*—.*20000đ/s);
    assert.match(T.dongHeThong({ tenCu: 'Giữ xe', tienCu: 100000, tenMoi: null, tienMoi: null }), /Giữ xe.*Bỏ.*100000đ.*—/s);
    assert.doesNotMatch(T.dongHeThong({ tenCu: 'Rác', tienCu: 1, tenMoi: 'Rác', tienMoi: 1 }), /badge|fw-bold/);
});

test('tên khoản phí được escape', () => {
    assert.doesNotMatch(T.dongTuThem({ chiTietHoaDonId: 1, ten: '<img src=x>', thanhTien: 1, coTheTrung: true }), /<img/);
});

test('tính lại nhiều: chỉ lưu bản có đổi số, bản có dòng trùng phải mở riêng', () => {
    const goc = { tongCu: 100, tongMoi: 100, coThayDoi: false, dongTuThem: [] };
    assert.equal(T.phanLoai({ ...goc, coThayDoi: true, tongMoi: 120 }).luuDuoc, true);
    assert.equal(T.phanLoai(goc).luuDuoc, false);
    const trung = T.phanLoai({ ...goc, coThayDoi: true, dongTuThem: [{ coTheTrung: true }] });
    assert.equal(trung.luuDuoc, false);
    assert.match(trung.ghiChu, /trùng/);
    assert.equal(T.phanLoai({ ...goc, coThayDoi: true, dongTuThem: [{ coTheTrung: false }] }).luuDuoc, true);
});

test('dòng xem trước nhiều hóa đơn: escape tên, chỉ bản lưu được mới có ô tích', () => {
    const ten = 'phòng <b>1</b> (12/2026)';
    const doi = T.dongNhieu({ id: 7, ten, xem: { tongCu: 100, tongMoi: 120, coThayDoi: true, dongTuThem: [] } });
    assert.match(doi, /value="7" checked.*100đ.*120đ/s);
    assert.doesNotMatch(doi, /<b>/);
    const loi = T.dongNhieu({ id: 8, ten, loi: 'Chưa chốt <i>' });
    assert.doesNotMatch(loi, /type="checkbox"|<i>/);
    assert.match(loi, /Chưa chốt/);
});
