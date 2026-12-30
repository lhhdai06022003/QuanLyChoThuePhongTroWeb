const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname,
    '../../src/QuanLyChoThuePhongTroWeb.Web/wwwroot/js/quan-ly-nguoi-thue.js'), 'utf8');

// jQuery tối giản: nhớ giá trị từng ô và các hàm xử lý sự kiện, đủ để bấm nút Sửa rồi đọc form.
function moManHinh(nguoiThue) {
    const values = new Map();
    const handlers = new Map();
    const make = key => new Proxy({}, {
        get(_, name) {
            if (name === 'val') return v => {
                if (v === undefined) return values.get(key) ?? '';
                values.set(key, v);
                return make(key);
            };
            if (name === 'data') return () => 5;
            if (name === 'on') return (evt, sel, fn) => {
                handlers.set(typeof sel === 'function' ? key : sel, fn ?? sel);
                return make(key);
            };
            if (name === 'ready') return fn => { fn(); return make(key); };
            return () => make(key);
        }
    });
    const $ = sel => {
        if (typeof sel === 'function') { sel(); return make('ready'); }
        return make(typeof sel === 'string' ? sel : 'this');
    };
    $.fn = { dataTable: { render: { text: () => null } } };
    $.ajax = opts => opts.success?.(nguoiThue);
    const context = vm.createContext({ $, jQuery: $, console, escapeHtml: String, danhSoDongDataTable() {},
        window: { TroDatePicker: { setValue: (o, giaTri) => values.set('#' + o.id, giaTri) } },
        document: { getElementById: id => ({ id }) } });
    vm.runInContext(source, context);
    return { bam: sel => handlers.get(sel).call({}), giaTri: id => values.get('#' + id) };
}

test('bấm Sửa: đổ đủ thông tin người thuê vào form, gồm quê quán', () => {
    const man = moManHinh({
        hoVaTen: 'Nguyễn Văn A', email: '', soDienThoai: '0901234567', cccd: '079123456789',
        ngaySinh: '1990-03-15T00:00:00',
        noiCapCCCD: 'Cục CSQLHC', queQuan: 'Bến Tre', ghiChu: 'ca đêm'
    });

    man.bam('.btn-edit');

    assert.equal(man.giaTri('QueQuan'), 'Bến Tre');
    assert.equal(man.giaTri('NgaySinh'), '1990-03-15');
    assert.deepEqual(['HoVaTen', 'Email', 'SoDienThoai', 'CCCD', 'NoiCapCCCD', 'GhiChu'].map(man.giaTri),
        ['Nguyễn Văn A', '', '0901234567', '079123456789', 'Cục CSQLHC', 'ca đêm']);
});
