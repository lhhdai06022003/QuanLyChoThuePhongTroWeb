/* Duyệt ảnh đồng hồ lần lượt theo phòng, điện trước nước. Chỉ xác nhận ảnh, không chốt kỳ. */
(function (window, $) {
    'use strict';

    var T = window.DienNuocTrangThai;
    var Kho = window.DienNuocKho;
    var Bang = window.DienNuocBang;

    var hang = [];                        // hàng đợi giữ cố định từ lúc mở
    var viTri = 0;
    var daDuyet = 0;
    var boQua = 0;
    var tuBo = 0;                         // mục không còn ảnh nào xác nhận được
    var dsAnh = [];                       // ảnh chờ của mục hiện tại, mới nhất trước
    var anhThu = 0;
    var duLieu = null;
    var luot = 0;
    var boNho = Object.create(null);      // phongTroId → Promise dữ liệu ảnh
    var trinhXem = null;
    var phien = 0;

    var cheDo = window.DienNuocDungChung.taoCheDo($('#modalDuyetAnh')[0], 'duyet-anh', function () {
        phien++;
        luot++;
        khung.dong();
        var $ve = $('#btnDuyetAnh').hasClass('d-none') ? $('#btnDiGhi') : $('#btnDuyetAnh');
        $ve[0].focus({ preventScroll: true });
    });

    var khung = window.DienNuocDungChung.taoKhungAnh($('#duyetAnhKhung'), {
        id: 'duyetAnh',
        $nut: $('#btnDuyetAnhDung'),
        cheDoAnh: true,
        khiXong: function (muc) {
            if (muc.phien !== phien || !cheDo.dangMo()) return;
            daDuyet++;
            if (muc.phongTroId === hang[viTri].phongTroId && muc.loai === hang[viTri].loai) sangMuc(viTri + 1);
        }
    });

    function taiAnh(phongTroId) {
        if (!boNho[phongTroId]) {
            var viec = Kho.layAnh(phongTroId);
            boNho[phongTroId] = viec;
            viec.catch(function () { delete boNho[phongTroId]; });
        }
        return boNho[phongTroId];
    }

    function anhCuaMuc(data, loai) {
        return (loai === 'dien' ? data.anhDien : data.anhNuoc) || [];
    }

    function anhChoXacNhan(data, loai) {
        var ds = anhCuaMuc(data, loai);
        if (ds.some(function (a) { return a.laChinhThuc; })) return [];
        return ds.filter(function (a) { return a.coTheXacNhan; }).sort(function (a, b) { return b.id - a.id; });
    }

    // Tải trước phòng kế để bấm "Đúng" là thấy ảnh ngay.
    function taiTruoc() {
        var ke = hang[viTri + 1];
        if (!ke) return;
        taiAnh(ke.phongTroId).then(function (data) {
            var ds = anhChoXacNhan(data, ke.loai);
            if (ds.length) new Image().src = ds[0].url;
        }, function () { /* tới lượt sẽ tải lại và báo lỗi */ });
    }

    function hien(phan) {
        $('#duyetAnhDangTai').toggleClass('d-none', phan !== 'dang-tai');
        $('#duyetAnhLoiTai').toggleClass('d-none', phan !== 'loi');
        $('#duyetAnhNoiDung').toggleClass('d-none', phan !== 'anh');
        $('#duyetAnhTongKet').toggleClass('d-none', phan !== 'tong-ket');
        $('#btnDuyetAnhBoQua, #btnDuyetAnhDung').toggleClass('d-none', phan === 'tong-ket');
        $('#btnDuyetAnhVeBang').toggleClass('d-none', phan !== 'tong-ket');
        if (phan !== 'anh') {
            khung.dong();
            $('#btnDuyetAnhDung').prop('disabled', true).removeClass('btn-loading');
        }
    }

    function veAnh() {
        var muc = hang[viTri];
        var anh = dsAnh[anhThu];
        var soCu = muc.loai === 'dien' ? duLieu.chiSoDienCu : duLieu.chiSoNuocCu;

        if (!trinhXem) {
            trinhXem = new window.MeterImageViewer({
                containerId: 'duyetAnhStage',
                imageId: 'duyetAnhImg',
                zoomInBtnId: 'duyetAnhPhongTo',
                zoomOutBtnId: 'duyetAnhThuNho',
                rotateBtnId: 'duyetAnhXoay',
                resetBtnId: 'duyetAnhDatLai'
            });
        }
        trinhXem.loadImage(anh.url);
        $('#duyetAnhNguon').text((anh.nguonGui === 'Khách thuê' ? 'Khách thuê gửi' : 'Nhân viên gửi') + ' lúc ' + anh.ngayGui +
            (anh.canLyDo ? ' · máy không đọc được số' : anh.doTinCay ? ' · độ tin cậy ' + anh.doTinCay : ''));
        $('#duyetAnhSoCu').text(Bang.dinhDangSo(soCu) + (muc.loai === 'dien' ? ' kWh' : ' m³'));
        $('#btnDuyetAnhKhac').toggleClass('d-none', dsAnh.length < 2).text('Ảnh khác (' + (dsAnh.length - 1) + ')');
        hien('anh');
        khung.mo({ phongTroId: muc.phongTroId, loai: muc.loai, anh: anh, soCu: soCu, phien: phien });
        $('#duyetAnhThan').scrollTop(0);
        khung.tapTrung();
    }

    function veTongKet() {
        $('#duyetAnhViTri').text('Duyệt ảnh');
        $('#duyetAnhTieuDe').text('');
        $('#duyetAnhTongKetChu').text('Đã duyệt ' + daDuyet + ' ảnh, bỏ qua ' + boQua);
        $('#duyetAnhTongKetPhu').toggleClass('d-none', tuBo === 0)
            .text(tuBo + ' đồng hồ không còn ảnh chờ, hoặc tài khoản này không có quyền duyệt.');
        hien('tong-ket');
        $('#duyetAnhTongKetChu')[0].focus({ preventScroll: true });
    }

    function sangMuc(i) {
        viTri = i;
        if (viTri >= hang.length) {
            luot++;
            veTongKet();
            return;
        }
        var muc = hang[viTri];
        var l = ++luot;
        var phong = Kho.layPhong(muc.phongTroId);
        $('#duyetAnhViTri').text('Ảnh ' + (viTri + 1) + '/' + hang.length);
        $('#duyetAnhTieuDe').text((phong ? phong.tenPhong : '') + ' · ' + (muc.loai === 'dien' ? 'Điện' : 'Nước'));
        hien('dang-tai');
        taiAnh(muc.phongTroId).then(function (data) {
            if (l !== luot) return;
            duLieu = data;
            dsAnh = anhChoXacNhan(data, muc.loai);
            anhThu = 0;
            if (dsAnh.length === 0) {
                tuBo++;
                sangMuc(viTri + 1);
                return;
            }
            veAnh();
            taiTruoc();
        }, function (err) {
            if (l !== luot) return;
            $('#duyetAnhLoiTaiChu').text((err && err.message) || 'Không thể tải dữ liệu ảnh chỉ số.');
            hien('loi');
        });
    }

    // Việc ít gặp (đổi đồng hồ, quay vòng, đọc lại ảnh) làm ở modal ảnh sẵn có rồi quay lại đúng mục.
    function moChiTiet() {
        var muc = hang[viTri];
        var anh = dsAnh[anhThu];
        var phong = Kho.layPhong(muc.phongTroId);
        var loc = Kho.boLoc();
        if (khung.dangGui()) return;
        var phienMo = phien;
        cheDo.nhuong($('#modalAnhChiSo')[0], function () {
            window.openAnhChiSoModal(muc.phongTroId, loc.thang, loc.nam, phong ? phong.tenPhong : '', anh.id);
        }, function () {
            if (phienMo !== phien || !cheDo.dangMo()) return;
            delete boNho[muc.phongTroId];
            var l = ++luot;
            hien('dang-tai');
            taiAnh(muc.phongTroId).then(function (data) {
                if (phienMo !== phien || l !== luot) return;
                // Đã xác nhận ngay trong modal chi tiết thì tính là đã duyệt.
                if (anhCuaMuc(data, muc.loai).some(function (a) { return a.laChinhThuc; })) {
                    daDuyet++;
                    sangMuc(viTri + 1);
                } else {
                    sangMuc(viTri);
                }
            }, function () {
                if (phienMo === phien && l === luot) sangMuc(viTri);
            });
        });
    }

    function mo(phongTroId) {
        if (cheDo.dangMo()) return;
        var ds = T.hangDoiAnh(Kho.dsPhong(), Kho.layNhap);
        if (ds.length === 0) return;
        // Mở từ một phòng: bắt đầu ở phòng đó, các phòng đứng trước xếp xuống cuối.
        var dau = ds.findIndex(function (m) { return m.phongTroId === Number(phongTroId); });
        hang = dau > 0 ? ds.slice(dau).concat(ds.slice(0, dau)) : ds;
        phien++;
        daDuyet = 0;
        boQua = 0;
        tuBo = 0;
        boNho = Object.create(null);
        cheDo.mo();
        sangMuc(0);
    }

    $('#btnDuyetAnh').on('click', function () { mo(); });
    $('#btnDuyetAnhDong, #btnDuyetAnhVeBang').on('click', cheDo.dong);
    $('#btnDuyetAnhThuLai').on('click', function () { sangMuc(viTri); });
    $('#btnDuyetAnhBoQua').on('click', function () {
        if (khung.dangGui()) return;
        boQua++;
        sangMuc(viTri + 1);
    });
    $('#btnDuyetAnhKhac').on('click', function () {
        if (khung.dangGui()) return;
        anhThu = (anhThu + 1) % dsAnh.length;
        veAnh();
    });
    $('#btnDuyetAnhChiTiet').on('click', moChiTiet);

    window.DienNuocDuyetAnh = { mo: mo };
})(window, window.jQuery);
