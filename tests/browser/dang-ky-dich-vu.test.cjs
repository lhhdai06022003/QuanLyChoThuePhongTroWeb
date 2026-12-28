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
    const other = { addClass: () => other, show: () => other };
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
