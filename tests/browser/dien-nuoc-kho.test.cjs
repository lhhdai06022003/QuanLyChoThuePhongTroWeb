const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const trangThaiSource = fs.readFileSync(path.join(__dirname,
    '../../src/QuanLyChoThuePhongTroWeb.Web/wwwroot/js/dien-nuoc-trang-thai.js'), 'utf8');
const khoSource = fs.readFileSync(path.join(__dirname,
    '../../src/QuanLyChoThuePhongTroWeb.Web/wwwroot/js/dien-nuoc-kho.js'), 'utf8');

const phong = (o = {}) => ({
    phongTroId: 1,
    dichVuDienNuocCuaPhongId: 0,
    tenPhong: 'A101',
    chiSoDienCu: 100,
    chiSoDienMoi: 0,
    chiSoNuocCu: 10,
    chiSoNuocMoi: 0,
    isDaChot: false,
    isLocked: false,
    khoaViKyTruoc: false,
    coTheBatDauTheoDoi: false,
    laKyBatDau: false,
    coAnhDienChinhThuc: false,
    coAnhNuocChinhThuc: false,
    giaTriDienXacNhanTuAnh: null,
    giaTriNuocXacNhanTuAnh: null,
    trangThaiAnhDien: null,
    trangThaiAnhNuoc: null,
    ...o
});

function taoLocalStorage(initial = {}, opts = {}) {
    const data = new Map(Object.entries(initial));
    return {
        get length() { return data.size; },
        key(i) { return Array.from(data.keys())[i] ?? null; },
        getItem(k) {
            if (opts.throwOnGet) throw new Error('blocked');
            return data.has(k) ? data.get(k) : null;
        },
        setItem(k, v) {
            if (opts.throwOnSet) throw new Error('quota');
            data.set(k, String(v));
        },
        removeItem(k) {
            if (opts.throwOnRemove) throw new Error('blocked');
            data.delete(k);
        },
        _dump() { return Object.fromEntries(data.entries()); }
    };
}

function taoKho(localStorage, ajaxHandler) {
    const calls = [];
    const window = {};
    const $ = {
        ajax(opts) {
            calls.push(opts);
            return ajaxHandler(opts, calls);
        }
    };
    window.localStorage = localStorage;
    window.jQuery = $;
    vm.runInNewContext(trangThaiSource, { window, console, setTimeout, clearTimeout, Date });
    vm.runInNewContext(khoSource, { window, localStorage, $, console, setTimeout, clearTimeout, Date, FormData: class {} });
    return { kho: window.DienNuocKho, T: window.DienNuocTrangThai, calls, window };
}

test('goi ky 10 roi ky 11, ky 11 ve truoc ky 10 ve sau thi giu ky 11 va lan dau tra null', async () => {
    const storage = taoLocalStorage();
    const pending = [];
    const { kho } = taoKho(storage, opts => {
        pending.push(opts);
    });
    kho.khoiTao({ nguoiDungId: 7 });

    const p10 = kho.taiDanhSach(1, 10, 2026);
    const p11 = kho.taiDanhSach(1, 11, 2026);

    pending[1].success([phong({ phongTroId: 11, tenPhong: 'B11' })]);
    const r11 = await p11;
    pending[0].success([phong({ phongTroId: 10, tenPhong: 'A10' })]);
    const r10 = await p10;

    assert.equal(r10, null);
    assert.equal(r11.khoiPhuc, 0);
    assert.deepEqual(Array.from(r11.boQua), []);
    assert.deepEqual(Array.from(kho.dsPhong().map(x => x.phongTroId)), [11]);
    assert.deepEqual({ ...kho.boLoc() }, { chiNhanhId: 1, thang: 11, nam: 2026 });
});

test('suaNhap luu nhap theo nguoi dung va kho moi khoi phuc dung so', async () => {
    const storage = taoLocalStorage();
    const ajax = opts => opts.success([phong({ phongTroId: 1, tenPhong: 'A101' })]);

    const a = taoKho(storage, ajax);
    a.kho.khoiTao({ nguoiDungId: 1 });
    await a.kho.taiDanhSach(2, 11, 2026);
    a.kho.suaNhap(1, { dien: '150', nuoc: '18' });

    const b = taoKho(storage, ajax);
    b.kho.khoiTao({ nguoiDungId: 1 });
    const kq = await b.kho.taiDanhSach(2, 11, 2026);
    assert.equal(kq.khoiPhuc, 1);
    assert.equal(b.kho.layNhap(1).dien, '150');
    assert.equal(b.kho.layNhap(1).nuoc, '18');

    const c = taoKho(storage, ajax);
    c.kho.khoiTao({ nguoiDungId: 99 });
    const kqKhac = await c.kho.taiDanhSach(2, 11, 2026);
    assert.equal(kqKhac.khoiPhuc, 0);
    assert.equal(c.kho.layNhap(1).dien, '');
});

test('hai kho chung localStorage sua hai phong khac nhau van giu du ca hai nhap', async () => {
    const storage = taoLocalStorage();
    const ds = [phong({ phongTroId: 1, tenPhong: 'A101' }), phong({ phongTroId: 2, tenPhong: 'A102' })];
    const ajax = opts => opts.success(ds);

    const a = taoKho(storage, ajax);
    const b = taoKho(storage, ajax);
    a.kho.khoiTao({ nguoiDungId: 1 });
    b.kho.khoiTao({ nguoiDungId: 1 });
    await a.kho.taiDanhSach(1, 11, 2026);
    await b.kho.taiDanhSach(1, 11, 2026);

    a.kho.suaNhap(1, { dien: '140' });
    b.kho.suaNhap(2, { nuoc: '22' });

    const c = taoKho(storage, ajax);
    c.kho.khoiTao({ nguoiDungId: 1 });
    const kq = await c.kho.taiDanhSach(1, 11, 2026);
    assert.equal(kq.khoiPhuc, 2);
    assert.equal(c.kho.layNhap(1).dien, '140');
    assert.equal(c.kho.layNhap(2).nuoc, '22');
});

test('localStorage hong JSON hoac nem loi van chay va bao luuDuoc false', async () => {
    const key = 'dn-nhap:v1:1:1:2026-11';
    const hong = taoLocalStorage({ [key]: '{hỏng' });
    const ajax = opts => opts.success([phong({ phongTroId: 1 })]);
    const a = taoKho(hong, ajax);
    a.kho.khoiTao({ nguoiDungId: 1 });
    const kq = await a.kho.taiDanhSach(1, 11, 2026);
    assert.equal(kq.khoiPhuc, 0);
    assert.deepEqual(Array.from(kq.boQua), []);

    const chan = taoLocalStorage({}, { throwOnSet: true });
    const b = taoKho(chan, ajax);
    b.kho.khoiTao({ nguoiDungId: 1 });
    await b.kho.taiDanhSach(1, 11, 2026);
    b.kho.suaNhap(1, { dien: '125' });
    assert.equal(b.kho.layNhap(1).dien, '125');
    assert.equal(b.kho.luuDuoc(), false);
});

test('goi chot hai lan lien chi gui 1 POST va lan hai reject dangBan', async () => {
    const storage = taoLocalStorage();
    let postOpts = null;
    const { kho, calls } = taoKho(storage, opts => {
        if (opts.type === 'GET') opts.success([phong({ phongTroId: 1 })]);
        if (opts.type === 'POST') postOpts = opts;
    });
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 11, 2026);
    kho.suaNhap(1, { dien: '150', nuoc: '20' });

    const p1 = kho.chot([1], 'Ghi trực tiếp');
    assert.equal(kho.dangChot(), true);
    await assert.rejects(() => kho.chot([1], 'Ghi trực tiếp'), err => err && err.dangBan === true);

    assert.equal(calls.filter(c => c.type === 'POST').length, 1);
    postOpts.success({ message: 'OK' });
    await p1;
    assert.equal(kho.dangChot(), false);
});

test('chot loi mang tra matMang true va giu nhap; chot thanh cong xoa nhap', async () => {
    const storage = taoLocalStorage();
    let mode = 'offline';
    const key = 'dn-nhap:v1:1:1:2026-11';
    const { kho } = taoKho(storage, opts => {
        if (opts.type === 'GET') {
            opts.success([phong({
                phongTroId: 1,
                isDaChot: mode === 'ok',
                chiSoDienMoi: mode === 'ok' ? 150 : 0,
                chiSoNuocMoi: mode === 'ok' ? 20 : 0
            })]);
        } else if (mode === 'offline') {
            opts.error({ status: 0 });
        } else {
            opts.success({ message: 'Lưu chỉ số điện nước thành công!' });
        }
    });
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 11, 2026);
    kho.suaNhap(1, { dien: '150', nuoc: '20' });

    await assert.rejects(() => kho.chot([1], 'Ghi trực tiếp'), err => err && err.matMang === true);
    assert.equal(kho.layNhap(1).dien, '150');
    assert.ok(storage.getItem(key));

    mode = 'ok';
    await kho.chot([1], 'Ghi trực tiếp');
    const saved = storage.getItem(key);
    assert.ok(!saved || !JSON.parse(saved)['1']);
});

test('xacNhanAnh dien khi dang go do nuoc giu nguyen so nuoc sau lamMoi', async () => {
    const storage = taoLocalStorage();
    let daXacNhan = false;
    const { kho } = taoKho(storage, opts => {
        if (opts.url === '/DienNuoc/GetDanhSachPhongs') {
            opts.success([phong({
                phongTroId: 1,
                chiSoDienMoi: daXacNhan ? 150 : 0,
                coAnhDienChinhThuc: daXacNhan,
                giaTriDienXacNhanTuAnh: daXacNhan ? 150 : null
            })]);
        } else if (opts.url === '/DienNuoc/AnhChiSo/55/XacNhan') {
            daXacNhan = true;
            opts.success({
                success: true,
                data: { id: 55, loai: 0, laChinhThuc: true }
            });
        }
    });
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 11, 2026);
    kho.suaNhap(1, { dien: '140', nuoc: '20' });

    await kho.xacNhanAnh(1, 55, 150, null);
    assert.equal(kho.layNhap(1).dien, '150');
    assert.equal(kho.layNhap(1).nuoc, '20');
});

test('nhap co luc cach day 61 ngay bi xoa khi khoiTao', () => {
    const cu = Date.now() - 61 * 24 * 60 * 60 * 1000;
    const moi = Date.now() - 1 * 24 * 60 * 60 * 1000;
    const key = 'dn-nhap:v1:1:1:2026-09';
    const storage = taoLocalStorage({
        [key]: JSON.stringify({
            '1': { nhap: { dien: '120', nuoc: '12', batDau: false, dienCu: '100', nuocCu: '10' }, vetDien: '100|0|0|', vetNuoc: '10|0|0|', luc: cu },
            '2': { nhap: { dien: '220', nuoc: '22', batDau: false, dienCu: '200', nuocCu: '20' }, vetDien: '200|0|0|', vetNuoc: '20|0|0|', luc: moi }
        })
    });
    const { kho } = taoKho(storage, () => {});
    kho.khoiTao({ nguoiDungId: 1 });
    const con = JSON.parse(storage.getItem(key));
    assert.equal(con['1'], undefined);
    assert.ok(con['2']);
});

test('xacNhanAnh xoa so dang go cua dung dong ho do ngay ca khi tai lai danh sach loi', async () => {
    const storage = taoLocalStorage();
    let hong = false;
    const { kho } = taoKho(storage, opts => {
        if (opts.url === '/DienNuoc/GetDanhSachPhongs') {
            if (hong) opts.error({ status: 0 });
            else opts.success([phong({ phongTroId: 1 })]);
        } else {
            hong = true;
            opts.success({ success: true, data: { id: 56, loai: 1, laChinhThuc: true } });
        }
    });
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 11, 2026);
    kho.suaNhap(1, { dien: '140', nuoc: '20' });

    await kho.xacNhanAnh(1, 56, 22, null);
    assert.equal(kho.layNhap(1).dien, '140');
    assert.equal(kho.layNhap(1).nuoc, '');
});

test('kiemNgay kiem ngay so dang go, dung lai ket qua cu va bo qua so khong sua', async () => {
    const storage = taoLocalStorage();
    const hoi = [];
    const { kho } = taoKho(storage, opts => {
        if (opts.url === '/DienNuoc/GetDanhSachPhongs') {
            opts.success([phong({ phongTroId: 1, coAnhNuocChinhThuc: true, giaTriNuocXacNhanTuAnh: 12, chiSoNuocMoi: 12 })]);
        } else {
            hoi.push(opts.data);
            opts.success({ dien: { moTa: 'Điện: cao bất thường', mucDo: 'Do' }, nuoc: null });
        }
    });
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 11, 2026);
    kho.suaNhap(1, { dien: '900' });
    kho.kiemBatThuong(1, 'dien');

    const w = await kho.kiemNgay(1);
    assert.deepEqual(Array.from(w, x => x.moTa), ['Điện: cao bất thường']);
    assert.equal(hoi.length, 1);
    assert.equal(hoi[0].chiSoDienMoi, 900);

    // Đã có kết quả cho đúng số này: không hỏi lại; hẹn giờ cũ cũng đã bị hủy.
    await kho.kiemNgay(1);
    await new Promise(r => setTimeout(r, 450));
    assert.equal(hoi.length, 1);

    // Sửa số khác thì hỏi lại.
    kho.suaNhap(1, { dien: '901' });
    await kho.kiemNgay(1);
    assert.equal(hoi.length, 2);
});

test('kiemNgay mat mang thi khong chan chot', async () => {
    const { kho } = taoKho(taoLocalStorage(), opts => {
        if (opts.url === '/DienNuoc/GetDanhSachPhongs') opts.success([phong({ phongTroId: 1 })]);
        else opts.error({ status: 0 });
    });
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 11, 2026);
    kho.suaNhap(1, { dien: '150', nuoc: '20' });
    assert.deepEqual(Array.from(await kho.kiemNgay(1)), []);
    assert.equal(kho.canhBao(1, 'dien').loiKiem, true);
});

test('kiemBatThuong xoa o hoac doi so cu qua lamMoi thi xoa cache daKiem de kiemNgay hoi lai', async () => {
    let chiSoCu = 100;
    let hoi = 0;
    const { kho } = taoKho(taoLocalStorage(), opts => {
        if (opts.url === '/DienNuoc/GetDanhSachPhongs') {
            opts.success([phong({ phongTroId: 1, chiSoDienCu: chiSoCu })]);
        } else {
            hoi++;
            opts.success({ dien: { moTa: 'Điện: cao bất thường', mucDo: 'Vang' }, nuoc: null });
        }
    });
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 11, 2026);
    kho.suaNhap(1, { dien: '700' });
    assert.equal((await kho.kiemNgay(1)).length, 1);
    assert.equal(hoi, 1);

    // Xóa ô rồi gõ lại đúng số cũ: phải hỏi lại, không trả null từ cache cũ.
    kho.suaNhap(1, { dien: '' });
    kho.kiemBatThuong(1, 'dien');
    kho.suaNhap(1, { dien: '700' });
    assert.equal((await kho.kiemNgay(1)).length, 1);
    assert.equal(hoi, 2);

    // Server đổi số cũ qua lamMoi: xóa cache của đồng hồ đổi.
    chiSoCu = 200;
    await kho.lamMoi([1]);
    kho.suaNhap(1, { dien: '700' });
    assert.equal((await kho.kiemNgay(1)).length, 1);
    assert.equal(hoi, 3);
});

test('chuyen so dang go ve ky truoc: ky truoc nhan du so, ky dang mo het nhap', async () => {
    const storage = taoLocalStorage();
    const batDau = { chiSoDienCu: 0, chiSoNuocCu: 0, coTheBatDauTheoDoi: true };
    const { kho } = taoKho(storage, opts => opts.success([
        phong({ ...batDau, isLocked: opts.data.thang === 1, khoaViKyTruoc: opts.data.thang === 1 }),
        phong({ ...batDau, phongTroId: 2, tenPhong: 'A102' })
    ]));
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 1, 2027);
    kho.suaNhap(1, { batDau: true, dienCu: '5216', dien: '5254', nuocCu: '897', nuoc: '906' });
    kho.suaNhap(2, { dien: '50' });

    assert.deepEqual({ ...kho.chuyenNhapVeKyTruoc([1]) }, { thang: 12, nam: 2026 });
    assert.equal(kho.layNhap(1).dien, '');
    assert.equal(kho.layNhap(2).dien, '50');

    const kq = await kho.taiDanhSach(1, 12, 2026);
    assert.equal(kq.khoiPhuc, 1);
    assert.deepEqual({ ...kho.layNhap(1) }, { dien: '5254', nuoc: '906', batDau: true, dienCu: '5216', nuocCu: '897' });
});

test('chuyen ve ky truoc: phong co anh chinh thuc van mang duoc so da go', async () => {
    const storage = taoLocalStorage();
    const { kho } = taoKho(storage, opts => opts.success([phong({
        chiSoDienCu: 0, chiSoNuocCu: 0, coTheBatDauTheoDoi: true,
        coAnhDienChinhThuc: opts.data.thang === 12, giaTriDienXacNhanTuAnh: opts.data.thang === 12 ? 120 : null
    })]));
    kho.khoiTao({ nguoiDungId: 1 });
    await kho.taiDanhSach(1, 12, 2026);
    kho.suaNhap(1, { batDau: true, dienCu: '100', dien: '120', nuocCu: '10', nuoc: '18' });
    kho.chuyenNhapVeKyTruoc([1]);
    await kho.taiDanhSach(1, 11, 2026);
    assert.equal(kho.layNhap(1).dien, '120');
    assert.equal(kho.layNhap(1).nuoc, '18');
});

test('nghi nham ky chi khi tick bat dau theo doi ma thang truoc con thieu', () => {
    const { T } = taoKho(taoLocalStorage(), () => {});
    const p = phong({ khoaViKyTruoc: true, coTheBatDauTheoDoi: true });
    assert.equal(T.nghiNhamKy(p, { batDau: true }), true);
    assert.equal(T.nghiNhamKy(p, { batDau: false }), false);
    assert.equal(T.nghiNhamKy(phong({ coTheBatDauTheoDoi: true }), { batDau: true }), false);
    assert.deepEqual({ ...T.kyTruoc({ thang: 12, nam: 2026 }) }, { thang: 11, nam: 2026 });
});
