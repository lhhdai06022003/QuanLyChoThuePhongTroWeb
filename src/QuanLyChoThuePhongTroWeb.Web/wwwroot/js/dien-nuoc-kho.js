/* Kho dữ liệu, nháp localStorage và lời gọi AJAX dùng chung cho màn Chỉ số điện nước. */
(function (window, $) {
    'use strict';

    var T = window.DienNuocTrangThai;
    var TIEN_TO_NHAP = 'dn-nhap:v1:';
    var HAN_NHAP_MS = 60 * 24 * 60 * 60 * 1000;
    var MAX_ANH_BYTES = 5 * 1024 * 1024;
    var DEBOUNCE_BAT_THUONG_MS = 400;

    var nguoiDungId = '';
    var locHienTai = { chiNhanhId: 0, thang: 0, nam: 0 };
    var danhSach = [];
    var nhapMap = Object.create(null);
    var canhBaoMap = Object.create(null);
    var timerBatThuong = Object.create(null);
    var seqBatThuong = Object.create(null);
    var daKiem = Object.create(null); // số đã có kết quả kiểm tra, theo khóa phòng:loại
    var taiSeq = 0;
    var dangChotFlag = false;
    var coTheLuu = true;
    var nghe = {
        'tai': [],
        'phong': [],
        'nhap': [],
        'canh-bao': []
    };

    function layStorage() {
        try {
            return window.localStorage || null;
        } catch (e) {
            coTheLuu = false;
            return null;
        }
    }

    function khoaNhap(loc) {
        var l = loc || locHienTai;
        return TIEN_TO_NHAP + String(nguoiDungId) + ':' + String(l.chiNhanhId) + ':' + String(l.nam) + '-' + String(l.thang);
    }

    function docBangNhap(key) {
        var s = layStorage();
        if (!s) return {};
        try {
            var raw = s.getItem(key);
            if (!raw) return {};
            var obj = JSON.parse(raw);
            return obj && typeof obj === 'object' && !Array.isArray(obj) ? obj : {};
        } catch (e) {
            return {};
        }
    }

    function ghiBangNhap(key, obj) {
        var s = layStorage();
        if (!s) return;
        try {
            var conLai = Object.keys(obj);
            if (conLai.length === 0) {
                s.removeItem(key);
            } else {
                s.setItem(key, JSON.stringify(obj));
            }
        } catch (e) {
            coTheLuu = false;
        }
    }

    function xoaNhapQuaHan() {
        var s = layStorage();
        if (!s) return;
        var bayGio = Date.now();
        var keys = [];
        try {
            for (var i = 0; i < s.length; i++) {
                var k = s.key(i);
                if (k && k.indexOf(TIEN_TO_NHAP) === 0) {
                    keys.push(k);
                }
            }
        } catch (e) {
            coTheLuu = false;
            return;
        }

        keys.forEach(function (k) {
            var raw;
            try {
                raw = s.getItem(k);
            } catch (e) {
                coTheLuu = false;
                return;
            }
            if (!raw) return;
            var obj;
            try {
                obj = JSON.parse(raw);
            } catch (e) {
                try { s.removeItem(k); } catch (err) { coTheLuu = false; }
                return;
            }
            if (!obj || typeof obj !== 'object' || Array.isArray(obj)) {
                try { s.removeItem(k); } catch (err) { coTheLuu = false; }
                return;
            }
            var doi = false;
            Object.keys(obj).forEach(function (id) {
                var muc = obj[id];
                var luc = muc && typeof muc.luc === 'number' ? muc.luc : 0;
                if (!luc || bayGio - luc > HAN_NHAP_MS) {
                    delete obj[id];
                    doi = true;
                }
            });
            if (doi) {
                ghiBangNhap(k, obj);
            }
        });
    }

    function phat(ten, duLieu) {
        var ds = nghe[ten] || [];
        for (var i = 0; i < ds.length; i++) {
            ds[i](duLieu);
        }
    }

    function saoNhap(n) {
        return n ? {
            dien: String(n.dien === null || n.dien === undefined ? '' : n.dien),
            nuoc: String(n.nuoc === null || n.nuoc === undefined ? '' : n.nuoc),
            batDau: Boolean(n.batDau),
            dienCu: String(n.dienCu === null || n.dienCu === undefined ? '' : n.dienCu),
            nuocCu: String(n.nuocCu === null || n.nuocCu === undefined ? '' : n.nuocCu)
        } : null;
    }

    function taoBanLuu(phong, nhap) {
        return {
            nhap: saoNhap(nhap),
            vetDien: T.vetDongHo(phong, 'dien'),
            vetNuoc: T.vetDongHo(phong, 'nuoc'),
            luc: Date.now()
        };
    }

    function xoaCanhBaoPhong(id) {
        ['dien', 'nuoc'].forEach(function (loai) {
            var key = id + ':' + loai;
            if (timerBatThuong[key]) {
                clearTimeout(timerBatThuong[key]);
                delete timerBatThuong[key];
            }
            seqBatThuong[key] = (seqBatThuong[key] || 0) + 1;
            delete canhBaoMap[key];
            delete daKiem[key];
        });
    }

    function xoaTatCaCanhBao() {
        Object.keys(timerBatThuong).forEach(function (key) {
            clearTimeout(timerBatThuong[key]);
        });
        timerBatThuong = Object.create(null);
        Object.keys(seqBatThuong).forEach(function (key) {
            seqBatThuong[key] = (seqBatThuong[key] || 0) + 1;
        });
        canhBaoMap = Object.create(null);
        daKiem = Object.create(null);
    }

    function loiAjax(xhr, macDinh) {
        var matMang = Boolean(xhr && xhr.status === 0);
        var message = (xhr && xhr.responseJSON && xhr.responseJSON.message) || macDinh;
        return { message: message, matMang: matMang };
    }

    function khoiTao(opts) {
        nguoiDungId = opts && opts.nguoiDungId !== undefined && opts.nguoiDungId !== null
            ? String(opts.nguoiDungId)
            : '';
        coTheLuu = true;
        var s = layStorage();
        if (!s) {
            coTheLuu = false;
            return;
        }
        try {
            var probeKey = TIEN_TO_NHAP + '__probe__';
            s.setItem(probeKey, '1');
            s.removeItem(probeKey);
        } catch (e) {
            coTheLuu = false;
        }
        xoaNhapQuaHan();
    }

    function taiDanhSach(chiNhanhId, thang, nam) {
        var seq = ++taiSeq;
        var loc = {
            chiNhanhId: Number(chiNhanhId),
            thang: Number(thang),
            nam: Number(nam)
        };

        return new Promise(function (resolve, reject) {
            $.ajax({
                url: '/DienNuoc/GetDanhSachPhongs',
                type: 'GET',
                data: { chiNhanhId: loc.chiNhanhId, thang: loc.thang, nam: loc.nam },
                success: function (res) {
                    if (seq !== taiSeq) {
                        resolve(null);
                        return;
                    }
                    xoaTatCaCanhBao();
                    locHienTai = loc;
                    danhSach = T.sapXepPhong(Array.isArray(res) ? res : []);
                    nhapMap = Object.create(null);

                    var key = khoaNhap(loc);
                    var bangLuu = docBangNhap(key);
                    var bangMoi = Object.assign({}, bangLuu);
                    var doiLuu = false;
                    var khoiPhucCount = 0;
                    var boQua = [];

                    danhSach.forEach(function (p) {
                        var idKey = String(p.phongTroId);
                        var luu = bangLuu[idKey];
                        if (!luu) {
                            nhapMap[p.phongTroId] = T.nhapMacDinh(p);
                            return;
                        }
                        var kq = T.khoiPhuc(p, luu);
                        nhapMap[p.phongTroId] = kq.nhap;
                        if (kq.boQua) {
                            boQua.push(p.tenPhong);
                        }
                        if (T.daSua(p, kq.nhap)) {
                            khoiPhucCount++;
                            var vetDienMoi = T.vetDongHo(p, 'dien');
                            var vetNuocMoi = T.vetDongHo(p, 'nuoc');
                            if (luu.vetDien !== vetDienMoi || luu.vetNuoc !== vetNuocMoi || kq.boQua) {
                                bangMoi[idKey] = taoBanLuu(p, kq.nhap);
                                doiLuu = true;
                            }
                        } else {
                            delete bangMoi[idKey];
                            doiLuu = true;
                        }
                    });

                    if (doiLuu) {
                        ghiBangNhap(key, bangMoi);
                    }

                    var kqTai = { khoiPhuc: khoiPhucCount, boQua: boQua };
                    phat('tai', kqTai);
                    resolve(kqTai);
                },
                error: function (xhr) {
                    if (seq !== taiSeq) {
                        resolve(null);
                        return;
                    }
                    reject(loiAjax(xhr, 'Có lỗi xảy ra khi tải dữ liệu.'));
                }
            });
        });
    }

    function boLoc() {
        return {
            chiNhanhId: locHienTai.chiNhanhId,
            thang: locHienTai.thang,
            nam: locHienTai.nam
        };
    }

    function dsPhong() {
        return danhSach.slice();
    }

    function layPhong(id) {
        var soId = Number(id);
        for (var i = 0; i < danhSach.length; i++) {
            if (danhSach[i].phongTroId === soId) return danhSach[i];
        }
        return null;
    }

    function layNhap(id) {
        var soId = Number(id);
        if (nhapMap[soId]) return saoNhap(nhapMap[soId]);
        var p = layPhong(soId);
        return p ? T.nhapMacDinh(p) : null;
    }

    function suaNhap(id, thayDoi) {
        var soId = Number(id);
        var p = layPhong(soId);
        if (!p) return;

        var hien = nhapMap[soId] ? saoNhap(nhapMap[soId]) : T.nhapMacDinh(p);
        var ke = saoNhap(Object.assign({}, hien, thayDoi || {}));
        nhapMap[soId] = ke;

        var key = khoaNhap(locHienTai);
        var bang = docBangNhap(key);
        if (T.daSua(p, ke)) {
            bang[String(soId)] = taoBanLuu(p, ke);
        } else {
            delete bang[String(soId)];
        }
        ghiBangNhap(key, bang);

        phat('nhap', soId);
    }

    function boNhap(ids) {
        var key = khoaNhap(locHienTai);
        var mucTieu = [];
        if (ids === null || ids === undefined) {
            danhSach.forEach(function (p) {
                nhapMap[p.phongTroId] = T.nhapMacDinh(p);
                xoaCanhBaoPhong(p.phongTroId);
                mucTieu.push(p.phongTroId);
            });
            ghiBangNhap(key, {});
        } else {
            var bang = docBangNhap(key);
            ids.forEach(function (rawId) {
                var soId = Number(rawId);
                var p = layPhong(soId);
                if (!p) return;
                nhapMap[soId] = T.nhapMacDinh(p);
                xoaCanhBaoPhong(soId);
                delete bang[String(soId)];
                mucTieu.push(soId);
            });
            ghiBangNhap(key, bang);
        }
        if (mucTieu.length > 0) {
            phat('phong', mucTieu);
        }
    }

    // Chuyển số đang gõ của các phòng sang kỳ trước (chọn nhầm kỳ). Chỉ chuyển trên máy này, chưa gửi server; trả về kỳ đích.
    function chuyenNhapVeKyTruoc(ids) {
        var truoc = T.kyTruoc(locHienTai);
        var keyDich = khoaNhap({ chiNhanhId: locHienTai.chiNhanhId, thang: truoc.thang, nam: truoc.nam });
        var bang = docBangNhap(keyDich);
        ids.forEach(function (id) {
            var p = layPhong(id);
            if (!p) return;
            // Ảnh gắn với kỳ đang mở nên không đi theo; dấu vết phải là của phòng chưa có ảnh thì kỳ đích mới nhận số.
            var chuaCoAnh = Object.assign({}, p, { isDaChot: false, coAnhDienChinhThuc: false, coAnhNuocChinhThuc: false });
            bang[String(p.phongTroId)] = taoBanLuu(chuaCoAnh, layNhap(id));
        });
        ghiBangNhap(keyDich, bang);
        boNhap(ids);
        return truoc;
    }

    function lamMoi(ids) {
        var loc = boLoc();
        var seq = taiSeq;
        if (!loc.chiNhanhId || !ids || ids.length === 0) {
            return Promise.resolve([]);
        }
        var dsId = ids.map(Number);

        return new Promise(function (resolve, reject) {
            $.ajax({
                url: '/DienNuoc/GetDanhSachPhongs',
                type: 'GET',
                data: { chiNhanhId: loc.chiNhanhId, thang: loc.thang, nam: loc.nam },
                success: function (res) {
                    if (seq !== taiSeq) {
                        resolve(null);
                        return;
                    }
                    if (!Array.isArray(res)) {
                        resolve([]);
                        return;
                    }

                    var key = khoaNhap(loc);
                    var bang = docBangNhap(key);
                    var doiLuu = false;
                    var daCapNhat = [];

                    dsId.forEach(function (id) {
                        var moi = res.find(function (x) { return x.phongTroId === id; });
                        var idx = danhSach.findIndex(function (x) { return x.phongTroId === id; });
                        if (!moi || idx === -1) return;

                        var cu = danhSach[idx];
                        danhSach[idx] = moi;
                        ['dien', 'nuoc'].forEach(function (loai) {
                            if (T.vetDongHo(cu, loai) !== T.vetDongHo(moi, loai)) {
                                var ck = id + ':' + loai;
                                if (timerBatThuong[ck]) {
                                    clearTimeout(timerBatThuong[ck]);
                                    delete timerBatThuong[ck];
                                }
                                seqBatThuong[ck] = (seqBatThuong[ck] || 0) + 1;
                                delete canhBaoMap[ck];
                                delete daKiem[ck];
                            }
                        });

                        if (nhapMap[id]) {
                            var luuTam = {
                                nhap: saoNhap(nhapMap[id]),
                                vetDien: T.vetDongHo(cu, 'dien'),
                                vetNuoc: T.vetDongHo(cu, 'nuoc'),
                                luc: Date.now()
                            };
                            var kq = T.khoiPhuc(moi, luuTam);
                            nhapMap[id] = kq.nhap;
                            if (T.daSua(moi, kq.nhap)) {
                                bang[String(id)] = taoBanLuu(moi, kq.nhap);
                            } else {
                                delete bang[String(id)];
                            }
                            doiLuu = true;
                        } else {
                            nhapMap[id] = T.nhapMacDinh(moi);
                            if (bang[String(id)]) {
                                delete bang[String(id)];
                                doiLuu = true;
                            }
                        }

                        daCapNhat.push(id);
                    });

                    if (doiLuu) {
                        ghiBangNhap(key, bang);
                    }
                    if (daCapNhat.length > 0) {
                        phat('phong', daCapNhat);
                    }
                    resolve(daCapNhat);
                },
                error: function (xhr) {
                    if (seq !== taiSeq) {
                        resolve(null);
                        return;
                    }
                    reject(loiAjax(xhr, 'Không tải lại được trạng thái phòng.'));
                }
            });
        });
    }

    function chot(ids, lyDo) {
        if (dangChotFlag) {
            return Promise.reject({ dangBan: true });
        }
        var dsId = (ids || []).map(Number);
        var loc = boLoc();
        var seq = taiSeq;
        var danhSachPhong = [];

        for (var i = 0; i < dsId.length; i++) {
            var p = layPhong(dsId[i]);
            if (!p) {
                return Promise.reject({ message: 'Không tìm thấy phòng cần chốt.', matMang: false });
            }
            danhSachPhong.push(T.taoMucChot(p, layNhap(dsId[i]), lyDo));
        }

        dangChotFlag = true;
        return new Promise(function (resolve, reject) {
            $.ajax({
                url: '/DienNuoc/SaveChotDienNuoc',
                type: 'POST',
                contentType: 'application/json',
                data: JSON.stringify({
                    chiNhanhId: loc.chiNhanhId,
                    thang: loc.thang,
                    nam: loc.nam,
                    danhSachPhong: danhSachPhong
                }),
                success: function (res) {
                    var key = khoaNhap(loc);
                    var bang = docBangNhap(key);
                    dsId.forEach(function (id) {
                        delete bang[String(id)];
                    });
                    ghiBangNhap(key, bang);

                    if (seq === taiSeq) {
                        dsId.forEach(function (id) {
                            delete nhapMap[id];
                            xoaCanhBaoPhong(id);
                        });
                        lamMoi(dsId)
                            .catch(function () { return null; })
                            .then(function () {
                                dangChotFlag = false;
                                resolve(res);
                            });
                    } else {
                        dangChotFlag = false;
                        resolve(res);
                    }
                },
                error: function (xhr) {
                    dangChotFlag = false;
                    var macDinh = xhr && xhr.status === 0
                        ? 'Mất kết nối. Số đã giữ trên máy này.'
                        : 'Có lỗi xảy ra khi chốt chỉ số.';
                    reject(loiAjax(xhr, macDinh));
                }
            });
        });
    }

    function dangChot() {
        return dangChotFlag;
    }

    function goiKiemTraBatThuong(id, loai, giaTri) {
        var loc = boLoc();
        var query = { phongTroId: Number(id), thang: loc.thang, nam: loc.nam };
        query[loai === 'dien' ? 'chiSoDienMoi' : 'chiSoNuocMoi'] = giaTri;
        return new Promise(function (resolve, reject) {
            $.ajax({
                url: '/DienNuoc/KiemTraBatThuong',
                type: 'GET',
                data: query,
                success: function (res) {
                    resolve(res ? (res[loai] || null) : null);
                },
                error: function (xhr) {
                    reject(loiAjax(xhr, 'Không kiểm tra được chỉ số bất thường.'));
                }
            });
        });
    }

    function kiemBatThuong(id, loai) {
        var soId = Number(id);
        var key = soId + ':' + loai;
        if (timerBatThuong[key]) {
            clearTimeout(timerBatThuong[key]);
            delete timerBatThuong[key];
        }
        var p = layPhong(soId);
        var nhap = layNhap(soId);
        if (!p || !nhap || T.biKhoa(p, nhap) || nhap.batDau) {
            seqBatThuong[key] = (seqBatThuong[key] || 0) + 1;
            delete canhBaoMap[key];
            delete daKiem[key];
            phat('canh-bao', soId);
            return;
        }
        var trangThaiSo = T.kiemSo(p, nhap, loai);
        if (trangThaiSo === 'trong' || trangThaiSo === 'sai') {
            seqBatThuong[key] = (seqBatThuong[key] || 0) + 1;
            delete canhBaoMap[key];
            delete daKiem[key];
            phat('canh-bao', soId);
            return;
        }

        var raw = nhap[loai];
        var val = T.docSo(raw);
        var callSeq = taiSeq;
        var checkSeq = (seqBatThuong[key] || 0) + 1;
        seqBatThuong[key] = checkSeq;

        timerBatThuong[key] = setTimeout(function () {
            delete timerBatThuong[key];
            goiKiemTraBatThuong(soId, loai, val).then(function (w) {
                var hien = layNhap(soId);
                if (callSeq !== taiSeq || checkSeq !== seqBatThuong[key] || !hien || hien[loai] !== raw) return;
                canhBaoMap[key] = w || null;
                daKiem[key] = val;
                phat('canh-bao', soId);
            }).catch(function () {
                var hien = layNhap(soId);
                if (callSeq !== taiSeq || checkSeq !== seqBatThuong[key] || !hien || hien[loai] !== raw) return;
                canhBaoMap[key] = { loiKiem: true };
                phat('canh-bao', soId);
            });
        }, DEBOUNCE_BAT_THUONG_MS);
    }

    // Kiểm ngay các số người dùng vừa gõ, không chờ hẹn giờ; dùng trước khi chốt ở chế độ đi ghi số.
    // Trả về các cảnh báo có mô tả. Không kiểm được thì không chặn: server vẫn kiểm lại khi lưu.
    function kiemNgay(id) {
        var soId = Number(id);
        var p = layPhong(soId);
        var nhap = layNhap(soId);
        if (!p || !nhap || nhap.batDau || T.biKhoa(p, nhap)) return Promise.resolve([]);
        var macDinh = T.nhapMacDinh(p);

        var viec = ['dien', 'nuoc'].map(function (loai) {
            var key = soId + ':' + loai;
            var val = T.docSo(nhap[loai]);
            if (T.kiemSo(p, nhap, loai) !== 'hop-le' || val === T.docSo(macDinh[loai])) return null;
            if (daKiem[key] === val) return canhBaoMap[key] || null;

            clearTimeout(timerBatThuong[key]);
            delete timerBatThuong[key];
            var checkSeq = (seqBatThuong[key] || 0) + 1;
            seqBatThuong[key] = checkSeq;
            return goiKiemTraBatThuong(soId, loai, val).then(function (w) {
                if (checkSeq === seqBatThuong[key]) {
                    canhBaoMap[key] = w || null;
                    daKiem[key] = val;
                    phat('canh-bao', soId);
                }
                return w;
            }, function () {
                if (checkSeq === seqBatThuong[key]) {
                    canhBaoMap[key] = { loiKiem: true };
                    phat('canh-bao', soId);
                }
                return null;
            });
        });

        return Promise.all(viec).then(function (ds) {
            return ds.filter(function (w) { return w && w.moTa; });
        });
    }

    function kiemSoAnh(id, loai, giaTri) {
        return goiKiemTraBatThuong(id, loai, giaTri);
    }

    function canhBao(id, loai) {
        return canhBaoMap[Number(id) + ':' + loai] || null;
    }

    function layAnh(id) {
        var loc = boLoc();
        return new Promise(function (resolve, reject) {
            $.ajax({
                url: '/DienNuoc/AnhChiSo',
                type: 'GET',
                data: { phongTroId: Number(id), thang: loc.thang, nam: loc.nam },
                success: function (res) {
                    if (res && res.success && res.data) {
                        resolve(res.data);
                    } else {
                        reject({ message: (res && res.message) || 'Không thể tải dữ liệu ảnh chỉ số.', matMang: false });
                    }
                },
                error: function (xhr) {
                    reject(loiAjax(xhr, 'Lỗi kết nối khi tải ảnh chỉ số.'));
                }
            });
        });
    }

    function taiLenAnh(id, loai, file) {
        var soId = Number(id);
        var loc = boLoc();
        var loaiSo = (loai === 'nuoc' || loai === 1 || loai === '1') ? 1 : 0;
        var ready = window.MeterImageCompress ? window.MeterImageCompress.compress(file) : Promise.resolve(file);

        return ready.then(function (f) {
            if (!f || f.size > MAX_ANH_BYTES) {
                return Promise.reject({
                    message: 'Ảnh vượt quá dung lượng cho phép (5 MB). Vui lòng chọn ảnh nhỏ hơn hoặc giảm chất lượng ảnh.',
                    matMang: false
                });
            }
            var formData = new FormData();
            formData.append('phongTroId', soId);
            formData.append('thang', loc.thang);
            formData.append('nam', loc.nam);
            formData.append('loaiDongHo', String(loaiSo));
            formData.append('file', f, f.name);

            return new Promise(function (resolve, reject) {
                $.ajax({
                    url: '/DienNuoc/AnhChiSo/TaiLen',
                    type: 'POST',
                    data: formData,
                    processData: false,
                    contentType: false,
                    success: function (res) {
                        if (res && res.success && res.data) {
                            lamMoi([soId])
                                .catch(function () { return null; })
                                .then(function () { resolve(res.data); });
                        } else {
                            reject({ message: (res && res.message) || 'Có lỗi xảy ra khi tải ảnh lên.', matMang: false });
                        }
                    },
                    error: function (xhr) {
                        var macDinh = xhr && xhr.status === 0
                            ? 'Mất kết nối với máy chủ khi tải ảnh. Hãy kiểm tra dung lượng ảnh (tối đa 5 MB) rồi thử lại.'
                            : 'Có lỗi xảy ra khi tải ảnh lên.';
                        reject(loiAjax(xhr, macDinh));
                    }
                });
            });
        });
    }

    // Server trả về đúng ảnh vừa xác nhận: loai 0 là điện, 1 là nước.
    function timLoaiAnh(anh) {
        if (!anh) return null;
        return Number(anh.loai) === 0 ? 'dien' : Number(anh.loai) === 1 ? 'nuoc' : null;
    }

    function xacNhanAnh(id, anhId, giaTri, ghiChu) {
        var soId = Number(id);
        var seq = taiSeq;
        var loc = boLoc();
        return new Promise(function (resolve, reject) {
            $.ajax({
                url: '/DienNuoc/AnhChiSo/' + encodeURIComponent(String(anhId)) + '/XacNhan',
                type: 'POST',
                contentType: 'application/json',
                data: JSON.stringify({ giaTriXacNhan: giaTri, ghiChu: ghiChu || null }),
                success: function (res) {
                    if (!(res && res.success)) {
                        reject({ message: (res && res.message) || 'Có lỗi xảy ra khi xác nhận chỉ số.', matMang: false });
                        return;
                    }
                    var loai = timLoaiAnh(res.data);
                    if (seq === taiSeq && loai && nhapMap[soId]) {
                        nhapMap[soId][loai] = '';
                        var p = layPhong(soId);
                        if (p) {
                            var key = khoaNhap(loc);
                            var bang = docBangNhap(key);
                            if (T.daSua(p, nhapMap[soId])) {
                                bang[String(soId)] = taoBanLuu(p, nhapMap[soId]);
                            } else {
                                delete bang[String(soId)];
                            }
                            ghiBangNhap(key, bang);
                        }
                    }
                    lamMoi([soId])
                        .catch(function () { return null; })
                        .then(function () { resolve(res.data); });
                },
                error: function (xhr) {
                    reject(loiAjax(xhr, xhr && xhr.status === 0
                        ? 'Mất kết nối, chưa xác nhận được ảnh. Hãy thử lại.'
                        : 'Có lỗi xảy ra khi xác nhận chỉ số.'));
                }
            });
        });
    }

    function khi(ten, ham) {
        if (!nghe[ten] || typeof ham !== 'function') return;
        nghe[ten].push(ham);
    }

    function luuDuoc() {
        return coTheLuu;
    }

    var api = {
        khoiTao: khoiTao,
        taiDanhSach: taiDanhSach,
        boLoc: boLoc,
        dsPhong: dsPhong,
        layPhong: layPhong,
        layNhap: layNhap,
        suaNhap: suaNhap,
        boNhap: boNhap,
        chuyenNhapVeKyTruoc: chuyenNhapVeKyTruoc,
        lamMoi: lamMoi,
        chot: chot,
        dangChot: dangChot,
        kiemBatThuong: kiemBatThuong,
        kiemNgay: kiemNgay,
        kiemSoAnh: kiemSoAnh,
        canhBao: canhBao,
        layAnh: layAnh,
        taiLenAnh: taiLenAnh,
        xacNhanAnh: xacNhanAnh,
        khi: khi,
        luuDuoc: luuDuoc
    };

    window.DienNuocKho = api;
    window.refreshDienNuocRow = function (id) {
        return api.lamMoi([Number(id)]);
    };
})(window, window.jQuery);
