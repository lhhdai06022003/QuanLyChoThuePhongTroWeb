const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname,
    '../../src/QuanLyChoThuePhongTroWeb.Web/wwwroot/js/dang-ky-dich-vu.js'), 'utf8');

// jQuery tối giản: chỉ một ô tick tùy chọn, đủ để biết màn có tự tick dịch vụ hay không.
function render(isNew, isSelected) {
    let checked = isSelected;
    const checkbox = {
        length: 1,
        first: () => checkbox,
        is: () => checked,
        prop: (_, value) => { checked = value; return checkbox; },
        data: () => 7,
        closest: () => other,
        on: () => checkbox
    };
    const other = { addClass: () => other, show: () => other, each: () => other };
    const container = {
        empty: () => container,
        html: () => container,
        val: () => '01/10/2026',
        find: selector => selector === '.dkdv-optional .dkdv-checkbox' ? checkbox : other
    };
    const context = vm.createContext({
        $: () => container,
        document: { getElementById: () => null },
        escapeHtml: v => String(v ?? ''),
        formatVND: n => String(n)
    });
    vm.runInContext(source, context);
    context.renderDangKyDichVu('x', [{ dichVuChiNhanhId: 7, tenDichVu: 'Giữ xe', donVi: 'tháng', giaDichVu: 1, macDinh: false, isSelected }], isNew);
    return checked;
}

test('hợp đồng mới: chi nhánh chỉ có một dịch vụ tùy chọn thì tick sẵn', () => {
    assert.equal(render(true, false), true);
});

test('mở lại hợp đồng hoặc phòng đang có: không tự tick dịch vụ khách chưa đăng ký', () => {
    assert.equal(render(false, false), false);
});

test('mở lại hợp đồng: dịch vụ đã đăng ký vẫn được tick', () => {
    assert.equal(render(false, true), true);
});

function nap(ngayTrenForm) {
    const context = vm.createContext({
        $: () => ({ val: () => ngayTrenForm }),
        document: { getElementById: () => null }
    });
    vm.runInContext(source, context);
    return context;
}

test('ngày điền sẵn: đăng ký đang có giữ ngày đã lưu, phòng đang ở lấy gợi ý của server', () => {
    const c = nap(undefined);
    assert.equal(c.ngayBatDauDichVu({ ngayBatDau: '2026-11-05T07:00:00', ngayBatDauGoiY: '2026-12-29T10:00:00' }, false), '2026-11-05');
    assert.equal(c.ngayBatDauDichVu({ ngayBatDau: null, ngayBatDauGoiY: '2026-11-01T00:00:00' }, false), '2026-11-01');
});

test('hợp đồng mới: ngày dịch vụ lấy ngày bắt đầu trên form, không lấy của khách trước', () => {
    assert.equal(nap('01/11/2026').ngayBatDauDichVu({ ngayBatDau: '2025-01-01T07:00:00', ngayBatDauGoiY: '2026-12-29T10:00:00' }, true), '2026-11-01');
});

test('nhắc khi dịch vụ tính muộn hơn ngày vào ở, không nhắc khi bằng hoặc sớm hơn', () => {
    const c = nap(undefined);
    assert.equal(c.nhacNgayDichVu('2026-12-29', '2026-11-01'), 'Khách vào ở 01/11/2026, dịch vụ này tính tiền từ 29/12/2026.');
    assert.equal(c.nhacNgayDichVu('2026-11-01', '2026-11-01'), '');
    assert.equal(c.nhacNgayDichVu('2026-12-29', ''), '');
});

test('đổi ngày bắt đầu hợp đồng: ô chưa sửa tay chạy theo, ô đã sửa tay giữ nguyên', () => {
    const o = (giaTri, macDinh) => {
        const ngay = { get 0() { return ngay; }, v: giaTri, md: macDinh,
            val(x) { if (x === undefined) return ngay.v; ngay.v = x; return ngay; },
            attr(_, x) { if (x === undefined) return ngay.md; ngay.md = x; return ngay; } };
        const nhac = { toggleClass: () => nhac, text: () => nhac };
        return { ngay, find: s => s === '[data-date-id]' ? ngay : s === '.dkdv-date-hint' ? nhac : { is: () => true } };
    };
    const items = [o('2026-12-29', '2026-12-29'), o('2026-12-15', '2026-12-29')];
    const context = vm.createContext({
        $: x => typeof x === 'string' ? { find: () => ({ each: f => items.forEach(i => f.call(i)) }) } : x,
        document: { getElementById: () => null },
        window: { TroDatePicker: { setValue: (o, giaTri) => o.val(giaTri) } }
    });
    vm.runInContext(source, context);
    context.doiNgayBatDauDichVu('x', '2026-11-01');
    assert.deepEqual(items.map(i => i.ngay.v), ['2026-11-01', '2026-12-15']);
});
