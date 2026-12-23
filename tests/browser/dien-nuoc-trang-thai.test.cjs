const test = require('node:test');
const assert = require('node:assert/strict');
const T = require('../../src/QuanLyChoThuePhongTroWeb.Web/wwwroot/js/dien-nuoc-trang-thai.js');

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

const go = (p, o) => ({ ...T.nhapMacDinh(p), ...o });

test('docSo phan tich dung chuoi rong, hop le, am, chu va qua 3 so thap phan', () => {
    assert.equal(T.docSo(''), null);
    assert.equal(T.docSo('   '), null);
    assert.equal(T.docSo(null), null);
    assert.equal(T.docSo(undefined), null);
    assert.equal(T.docSo('412.5'), 412.5);
    assert.equal(T.docSo('0412'), 412);
    assert.equal(T.docSo('0'), 0);
    assert.equal(T.docSo('12.345'), 12.345);
    assert.ok(Number.isNaN(T.docSo('-1')));
    assert.ok(Number.isNaN(T.docSo('abc')));
    assert.ok(Number.isNaN(T.docSo('1.2345')));
});

test('ky nhap do khach gui anh de trong ca hai o va o trang thai chua-ghi', () => {
    const p = phong({ chiSoDienMoi: 100, chiSoNuocMoi: 10 });
    const n = T.nhapMacDinh(p);
    assert.equal(n.dien, '');
    assert.equal(n.nuoc, '');
    assert.equal(T.daCoSo(p, 'dien'), false);
    assert.equal(T.daCoSo(p, 'nuoc'), false);
    assert.equal(T.trangThai(p, n), 'chua-ghi');
    assert.equal(T.nhanThieu(p, n), 'Chưa ghi');
});

test('khong dung dien nuoc nhung go lai so cu thi cho-chot', () => {
    const p = phong();
    const n = go(p, { dien: '100', nuoc: '10' });
    assert.equal(T.trangThai(p, n), 'cho-chot');
});

test('chi co anh dien da xac nhan thi chua-ghi va nhan Thieu so nuoc', () => {
    const p = phong({
        chiSoDienMoi: 150,
        coAnhDienChinhThuc: true,
        giaTriDienXacNhanTuAnh: 150,
        chiSoNuocMoi: 10
    });
    const n = T.nhapMacDinh(p);
    assert.equal(n.dien, '150');
    assert.equal(n.nuoc, '');
    assert.equal(T.trangThai(p, n), 'chua-ghi');
    assert.equal(T.nhanThieu(p, n), 'Thiếu số nước');
});

test('chi co so nuoc hop le thi nhan Thieu so dien', () => {
    const p = phong();
    const n = go(p, { nuoc: '15' });
    assert.equal(T.nhanThieu(p, n), 'Thiếu số điện');
});

test('anh cho duyet theo trang thai 2, 3, 4 va khong tinh khi da go du hai so hoac trang thai 0, 1, 5', () => {
    for (const tt of [2, 3, 4]) {
        const p = phong({ trangThaiAnhDien: tt });
        assert.equal(T.coAnhCho(p, 'dien'), true);
        assert.equal(T.trangThai(p, T.nhapMacDinh(p)), 'cho-duyet-anh');
        assert.equal(T.trangThai(p, go(p, { dien: '120', nuoc: '12' })), 'cho-chot');
    }
    for (const tt of [0, 1, 5, 6, 7, null]) {
        const p = phong({ trangThaiAnhDien: tt });
        assert.equal(T.coAnhCho(p, 'dien'), false);
        assert.equal(T.trangThai(p, T.nhapMacDinh(p)), 'chua-ghi');
    }
    const daChinhThuc = phong({ trangThaiAnhDien: 2, coAnhDienChinhThuc: true, giaTriDienXacNhanTuAnh: 120 });
    assert.equal(T.coAnhCho(daChinhThuc, 'dien'), false);
    // Nuoc con thieu khong co anh cho, dien da du -> chua-ghi
    const thieuNuocKhongAnh = phong({ trangThaiAnhDien: 2 });
    assert.equal(T.trangThai(thieuNuocKhongAnh, go(thieuNuocKhongAnh, { dien: '120' })), 'chua-ghi');
});

test('so nho hon so cu thi kiemSo tra nho-hon-cu va khong phai cho-chot', () => {
    const p = phong();
    const n = go(p, { dien: '99', nuoc: '15' });
    assert.equal(T.kiemSo(p, n, 'dien'), 'nho-hon-cu');
    assert.equal(T.trangThai(p, n), 'chua-ghi');
});

test('phong da chot chi thanh cho-chot khi sua sang gia tri so khac', () => {
    const p = phong({ isDaChot: true, chiSoDienMoi: 150, chiSoNuocMoi: 15 });
    const n = T.nhapMacDinh(p);
    assert.equal(T.trangThai(p, n), 'da-chot');
    assert.equal(T.daSua(p, go(p, { dien: '0150' })), false);
    assert.equal(T.trangThai(p, go(p, { dien: '0150' })), 'da-chot');
    assert.equal(T.daSua(p, go(p, { dien: '155' })), true);
    assert.equal(T.trangThai(p, go(p, { dien: '155' })), 'cho-chot');
});

test('bat dau theo doi tu ky nay mo khoa va bat buoc chi so dau ky', () => {
    const p = phong({
        isLocked: true,
        khoaViKyTruoc: true,
        coTheBatDauTheoDoi: true,
        chiSoDienCu: 0,
        chiSoNuocCu: 0
    });
    assert.equal(T.ghiDuoc(p), true);
    assert.equal(T.trangThai(p, T.nhapMacDinh(p)), 'da-khoa');

    const du = go(p, { batDau: true, dienCu: '2316', nuocCu: '412', dien: '2401', nuoc: '418' });
    assert.equal(T.biKhoa(p, du), false);
    assert.equal(T.chiSoCu(p, du, 'dien'), 2316);
    assert.equal(T.chiSoCu(p, du, 'nuoc'), 412);
    assert.equal(T.trangThai(p, du), 'cho-chot');

    const thieu = { ...du, nuocCu: '' };
    assert.equal(T.kiemSo(p, thieu, 'nuoc'), 'thieu-dau-ky');
    assert.equal(T.trangThai(p, thieu), 'chua-ghi');
});

test('taoMucChot go tay va tu anh dung ten truong va che do', () => {
    const pTay = phong({ phongTroId: 5, dichVuDienNuocCuaPhongId: 9, chiSoDienCu: 100, chiSoNuocCu: 10 });
    const mucTay = T.taoMucChot(pTay, go(pTay, { dien: '150', nuoc: '15' }), 'Ghi trực tiếp');
    assert.deepEqual(mucTay, {
        dichVuDienNuocCuaPhongId: 9,
        phongTroId: 5,
        dienMode: 2,
        nuocMode: 2,
        chiSoDienCu: 100,
        chiSoDienMoi: 150,
        chiSoNuocCu: 10,
        chiSoNuocMoi: 15,
        lyDoNhapThuCongDien: 'Ghi trực tiếp',
        lyDoNhapThuCongNuoc: 'Ghi trực tiếp',
        batDauTheoDoi: false,
        chiSoDienDauKy: null,
        chiSoNuocDauKy: null
    });

    const pAnh = phong({
        coAnhDienChinhThuc: true,
        giaTriDienXacNhanTuAnh: 150,
        chiSoDienMoi: 150,
        coAnhNuocChinhThuc: true,
        giaTriNuocXacNhanTuAnh: 15,
        chiSoNuocMoi: 15
    });
    const mucAnh = T.taoMucChot(pAnh, T.nhapMacDinh(pAnh), 'Ghi trực tiếp');
    assert.equal(mucAnh.dienMode, 1);
    assert.equal(mucAnh.lyDoNhapThuCongDien, null);
    assert.equal(mucAnh.nuocMode, 1);
    assert.equal(mucAnh.lyDoNhapThuCongNuoc, null);

    const mucSua = T.taoMucChot(pAnh, go(pAnh, { dien: '151' }), 'Chỉnh lại');
    assert.equal(mucSua.dienMode, 2);
    assert.equal(mucSua.lyDoNhapThuCongDien, 'Chỉnh lại');
    assert.equal(mucSua.nuocMode, 1);
    assert.equal(mucSua.lyDoNhapThuCongNuoc, null);

    const pBd = phong({ isLocked: true, khoaViKyTruoc: true, coTheBatDauTheoDoi: true, chiSoDienCu: 0, chiSoNuocCu: 0 });
    const mucBd = T.taoMucChot(pBd, go(pBd, { batDau: true, dienCu: '2316', nuocCu: '412', dien: '2401', nuoc: '418' }), 'Ghi trực tiếp');
    assert.equal(mucBd.batDauTheoDoi, true);
    assert.equal(mucBd.chiSoDienCu, 2316);
    assert.equal(mucBd.chiSoNuocCu, 412);
    assert.equal(mucBd.chiSoDienDauKy, 2316);
    assert.equal(mucBd.chiSoNuocDauKy, 412);
});

test('khoiPhuc giu nhap khi vet khop, bo khi khac so server va khong bao khi trung so', () => {
    const pTruoc = phong();
    const luu = {
        nhap: go(pTruoc, { dien: '150', nuoc: '20' }),
        vetDien: T.vetDongHo(pTruoc, 'dien'),
        vetNuoc: T.vetDongHo(pTruoc, 'nuoc'),
        luc: 1000
    };

    const kp1 = T.khoiPhuc(pTruoc, luu);
    assert.equal(kp1.boQua, false);
    assert.equal(kp1.nhap.dien, '150');
    assert.equal(kp1.nhap.nuoc, '20');

    // May khac chot so khac -> lay so server, boQua true
    const pKhac = phong({ isDaChot: true, chiSoDienMoi: 180, chiSoNuocMoi: 25 });
    const kp2 = T.khoiPhuc(pKhac, luu);
    assert.equal(kp2.boQua, true);
    assert.equal(kp2.nhap.dien, '180');
    assert.equal(kp2.nhap.nuoc, '25');

    // May khac (hoac chinh may nay mat mang sau khi luu) chot cung so -> boQua false
    const pCung = phong({ isDaChot: true, chiSoDienMoi: 150, chiSoNuocMoi: 20 });
    const kp3 = T.khoiPhuc(pCung, luu);
    assert.equal(kp3.boQua, false);
    assert.equal(kp3.nhap.dien, '150');
    assert.equal(kp3.nhap.nuoc, '20');

    // May khac xac nhan anh dien -> dien lay so server, nuoc van giu nhap
    const pAnhDien = phong({
        coAnhDienChinhThuc: true,
        giaTriDienXacNhanTuAnh: 160,
        chiSoDienMoi: 160
    });
    const kp4 = T.khoiPhuc(pAnhDien, luu);
    assert.equal(kp4.boQua, true);
    assert.equal(kp4.nhap.dien, '160');
    assert.equal(kp4.nhap.nuoc, '20');

    // Phong bi khoa -> bo ca nhap
    const pKhoa = phong({ isLocked: true });
    const kp5 = T.khoiPhuc(pKhoa, luu);
    assert.equal(kp5.boQua, true);
    assert.equal(kp5.nhap.dien, '');
    assert.equal(kp5.nhap.nuoc, '');
});

test('sapXepPhong sap xep tu nhien theo tieng Viet va khong doi mang goc', () => {
    const goc = [phong({ tenPhong: 'A10' }), phong({ tenPhong: 'A2' }), phong({ tenPhong: 'A1' })];
    const kq = T.sapXepPhong(goc);
    assert.deepEqual(kq.map(x => x.tenPhong), ['A1', 'A2', 'A10']);
    assert.deepEqual(goc.map(x => x.tenPhong), ['A10', 'A2', 'A1']);
});

test('phongKe bo qua phong da chot va khoa han, dung o phong bat dau theo doi, khong quay vong', () => {
    const ds = [
        phong({ phongTroId: 1, tenPhong: 'A1', isDaChot: true, chiSoDienMoi: 120, chiSoNuocMoi: 12 }),
        phong({ phongTroId: 2, tenPhong: 'A2', isLocked: true }),
        phong({ phongTroId: 3, tenPhong: 'A3', isLocked: true, khoaViKyTruoc: true, coTheBatDauTheoDoi: true }),
        phong({ phongTroId: 4, tenPhong: 'A4' })
    ];
    const layNhap = id => T.nhapMacDinh(ds.find(x => x.phongTroId === id));
    assert.equal(T.phongKe(ds, layNhap, null), 3);
    assert.equal(T.phongKe(ds, layNhap, 3), 4);
    assert.equal(T.phongKe(ds, layNhap, 4), null);
});

test('hangDoiAnh xep theo phong, dien truoc nuoc, chi gom dong ho con anh cho cua phong ghi duoc', () => {
    const ds = [
        phong({ phongTroId: 1, tenPhong: 'A1', trangThaiAnhDien: 2, trangThaiAnhNuoc: 4 }),
        phong({ phongTroId: 2, tenPhong: 'A2', isDaChot: true, chiSoDienMoi: 120, chiSoNuocMoi: 12, trangThaiAnhDien: 2 }),
        phong({ phongTroId: 3, tenPhong: 'A3', isLocked: true, trangThaiAnhDien: 2 }),
        phong({ phongTroId: 4, tenPhong: 'A4', coAnhDienChinhThuc: true, giaTriDienXacNhanTuAnh: 150, trangThaiAnhDien: 6, trangThaiAnhNuoc: 3 }),
        phong({ phongTroId: 5, tenPhong: 'A5', trangThaiAnhDien: 5, trangThaiAnhNuoc: 1 })
    ];
    const layNhap = id => {
        const n = T.nhapMacDinh(ds.find(x => x.phongTroId === id));
        // Đang gõ dở số vẫn phải có trong hàng đợi.
        return id === 1 ? { ...n, dien: '130', nuoc: '15' } : n;
    };
    assert.deepEqual(T.hangDoiAnh(ds, layNhap), [
        { phongTroId: 1, loai: 'dien' },
        { phongTroId: 1, loai: 'nuoc' },
        { phongTroId: 4, loai: 'nuoc' }
    ]);
    assert.deepEqual(T.hangDoiAnh([], layNhap), []);
});

test('hangDoiAnh khong lay phong da chot dang sua so do', () => {
    const p = phong({ isDaChot: true, chiSoDienMoi: 120, chiSoNuocMoi: 12, trangThaiAnhDien: 2 });
    assert.deepEqual(T.hangDoiAnh([p], () => go(p, { dien: '130' })), []);
});

test('boSoSai chi xoa so sai hoac nho hon cu, giu so hop le va so dau ky dung', () => {
    const p = phong();
    assert.deepEqual(T.boSoSai(p, go(p, { dien: '99', nuoc: '15' })), { dien: '' });
    assert.deepEqual(T.boSoSai(p, go(p, { dien: 'x', nuoc: '' })), { dien: '' });
    assert.deepEqual(T.boSoSai(p, go(p, { dien: '120', nuoc: '12' })), {});

    // Phòng đã chốt đang sửa: trả về số đã chốt, không để trống.
    const chot = phong({ isDaChot: true, chiSoDienMoi: 150, chiSoNuocMoi: 20 });
    assert.deepEqual(T.boSoSai(chot, go(chot, { dien: '90' })), { dien: '150' });

    const bd = phong({ isLocked: true, khoaViKyTruoc: true, coTheBatDauTheoDoi: true });
    assert.deepEqual(T.boSoSai(bd, go(bd, { batDau: true, dienCu: 'x', nuocCu: '412', nuoc: '400' })), { dienCu: '100', nuoc: '' });
});
