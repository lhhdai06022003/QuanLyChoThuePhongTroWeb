const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname,
    '../../src/QuanLyChoThuePhongTroWeb.Web/wwwroot/js/quan-ly-tai-khoan.js'), 'utf8');

// jQuery tối giản: nhớ giá trị, trạng thái khóa của từng ô và các hàm xử lý sự kiện.
function moManHinh(nguoiThue) {
    const values = new Map(), disabled = new Map(), handlers = new Map();
    const make = key => new Proxy({}, {
        get(_, name) {
            if (name === 'val') return v => {
                if (v === undefined) return values.get(key) ?? '';
                values.set(key, v);
                return make(key);
            };
            if (name === 'prop') return (p, v) => { if (p === 'disabled') disabled.set(key, v); return make(key); };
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
        return make(typeof sel === 'string' ? sel : sel.id);
    };
    $.fn = { dataTable: { render: { text: () => null } } };
    $.ajax = opts => { if (opts.url.startsWith('/NguoiThue/GetById/')) opts.success(nguoiThue); };
    const context = vm.createContext({ $, jQuery: $, window: {}, document: {}, console, escapeHtml: String, showWarning() {}, danhSoDongDataTable() {} });
    vm.runInContext(source, context);
    const doi = (id, v) => { values.set(id, v); handlers.get(id).call({ id }); };
    return { doi, giaTri: id => values.get(id), khoa: id => disabled.get(id) };
}

for (const email of ['', 'khach@example.com']) {
    test(`tạo tài khoản khách thuê (email "${email}"): điền sẵn số điện thoại, vẫn sửa được`, () => {
        const man = moManHinh({ email, soDienThoai: '0901234567' });

        man.doi('#Role', '2');
        man.doi('#NguoiThueId', '5');

        assert.equal(man.giaTri('#TenDangNhap'), '0901234567');
        assert.equal(man.khoa('#TenDangNhap'), false);
    });
}
