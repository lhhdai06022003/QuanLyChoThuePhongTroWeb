/* Logic thuần cho màn Chỉ số điện nước: không đụng DOM, dùng chung cho bảng, đi ghi số và duyệt ảnh. */
(function (root) {
    'use strict';

    var SO_HOP_LE = /^\d+(\.\d{1,3})?$/;
    var TRANG_THAI_ANH_CHO = { 2: true, 3: true, 4: true };

    function chuoi(val) {
        if (val === null || val === undefined) return '';
        return String(val);
    }

    function docSo(val) {
        var s = chuoi(val).trim();
        if (s === '') return null;
        if (!SO_HOP_LE.test(s)) return NaN;
        return Number(s);
    }

    function soBang(a, b) {
        var na = docSo(a);
        var nb = docSo(b);
        if (na === null && nb === null) return true;
        if (na === null || nb === null) return false;
        if (Number.isNaN(na) || Number.isNaN(nb)) {
            return chuoi(a).trim() === chuoi(b).trim();
        }
        return na === nb;
    }

    function truongDongHo(phong, loai) {
        if (loai === 'dien') {
            return {
                cu: phong.chiSoDienCu,
                moi: phong.chiSoDienMoi,
                coAnhChinhThuc: Boolean(phong.coAnhDienChinhThuc),
                giaTriAnh: phong.giaTriDienXacNhanTuAnh,
                trangThaiAnh: phong.trangThaiAnhDien,
                keyCu: 'dienCu'
            };
        }
        return {
            cu: phong.chiSoNuocCu,
            moi: phong.chiSoNuocMoi,
            coAnhChinhThuc: Boolean(phong.coAnhNuocChinhThuc),
            giaTriAnh: phong.giaTriNuocXacNhanTuAnh,
            trangThaiAnh: phong.trangThaiAnhNuoc,
            keyCu: 'nuocCu'
        };
    }

    function daCoSo(phong, loai) {
        if (phong.isDaChot) return true;
        var f = truongDongHo(phong, loai);
        if (f.coAnhChinhThuc) return true;
        var moi = Number(f.moi) || 0;
        var cu = Number(f.cu) || 0;
        return moi !== 0 && moi !== cu;
    }

    function giaTriMacDinh(phong, loai) {
        if (!daCoSo(phong, loai)) return '';
        var f = truongDongHo(phong, loai);
        if (!phong.isDaChot && f.coAnhChinhThuc && f.giaTriAnh !== null && f.giaTriAnh !== undefined) {
            return String(f.giaTriAnh);
        }
        return chuoi(f.moi);
    }

    function nhapMacDinh(phong) {
        return {
            dien: giaTriMacDinh(phong, 'dien'),
            nuoc: giaTriMacDinh(phong, 'nuoc'),
            batDau: Boolean(phong.laKyBatDau),
            dienCu: chuoi(phong.chiSoDienCu),
            nuocCu: chuoi(phong.chiSoNuocCu)
        };
    }

    function dangBatDau(phong, nhap) {
        return Boolean(phong.coTheBatDauTheoDoi && nhap && nhap.batDau);
    }

    function biKhoa(phong, nhap) {
        return Boolean(phong.isLocked && !(phong.khoaViKyTruoc && nhap && nhap.batDau));
    }

    function ghiDuoc(phong) {
        return Boolean(!phong.isLocked || (phong.khoaViKyTruoc && phong.coTheBatDauTheoDoi));
    }

    function chiSoCu(phong, nhap, loai) {
        var f = truongDongHo(phong, loai);
        if (nhap && nhap.batDau) {
            return docSo(nhap[f.keyCu]);
        }
        return Number(f.cu);
    }

    function kiemSo(phong, nhap, loai) {
        var f = truongDongHo(phong, loai);
        var cu;
        if (nhap && nhap.batDau) {
            cu = docSo(nhap[f.keyCu]);
            if (cu === null || Number.isNaN(cu)) return 'thieu-dau-ky';
        } else {
            cu = Number(f.cu);
        }

        var moi = docSo(nhap ? nhap[loai] : '');
        if (moi === null) return 'trong';
        if (Number.isNaN(moi)) return 'sai';
        if (moi < cu) return 'nho-hon-cu';
        return 'hop-le';
    }

    function daSua(phong, nhap) {
        if (!nhap) return false;
        var macDinh = nhapMacDinh(phong);
        if (!soBang(nhap.dien, macDinh.dien)) return true;
        if (!soBang(nhap.nuoc, macDinh.nuoc)) return true;
        if (phong.coTheBatDauTheoDoi) {
            var bd = Boolean(nhap.batDau);
            if (bd !== macDinh.batDau) return true;
            if (bd) {
                if (!soBang(nhap.dienCu, macDinh.dienCu)) return true;
                if (!soBang(nhap.nuocCu, macDinh.nuocCu)) return true;
            }
        }
        return false;
    }

    function coAnhCho(phong, loai) {
        var f = truongDongHo(phong, loai);
        return !f.coAnhChinhThuc && Boolean(TRANG_THAI_ANH_CHO[f.trangThaiAnh]);
    }

    function trangThai(phong, nhap) {
        if (biKhoa(phong, nhap)) return 'da-khoa';
        if (phong.isDaChot && !daSua(phong, nhap)) return 'da-chot';
        var kd = kiemSo(phong, nhap, 'dien');
        var kn = kiemSo(phong, nhap, 'nuoc');
        if (kd === 'hop-le' && kn === 'hop-le') return 'cho-chot';
        if ((kd !== 'hop-le' && coAnhCho(phong, 'dien')) || (kn !== 'hop-le' && coAnhCho(phong, 'nuoc'))) {
            return 'cho-duyet-anh';
        }
        return 'chua-ghi';
    }

    function nhanThieu(phong, nhap) {
        var dOk = kiemSo(phong, nhap, 'dien') === 'hop-le';
        var nOk = kiemSo(phong, nhap, 'nuoc') === 'hop-le';
        if (dOk && !nOk) return 'Thiếu số nước';
        if (!dOk && nOk) return 'Thiếu số điện';
        return 'Chưa ghi';
    }

    function sapXepPhong(ds) {
        return (ds || []).slice().sort(function (a, b) {
            return chuoi(a.tenPhong).localeCompare(chuoi(b.tenPhong), 'vi', { numeric: true });
        });
    }

    function vetDongHo(phong, loai) {
        var f = truongDongHo(phong, loai);
        var daChot = Boolean(phong.isDaChot);
        var soMoi = '';
        if (daChot) {
            soMoi = chuoi(f.moi);
        } else if (f.coAnhChinhThuc) {
            soMoi = f.giaTriAnh !== null && f.giaTriAnh !== undefined ? String(f.giaTriAnh) : chuoi(f.moi);
        }
        return chuoi(f.cu) + '|' + (daChot ? '1' : '0') + '|' + (f.coAnhChinhThuc ? '1' : '0') + '|' + soMoi;
    }

    function khoiPhuc(phong, luu) {
        var macDinh = nhapMacDinh(phong);
        if (!luu || !luu.nhap || typeof luu.nhap !== 'object') {
            return { nhap: macDinh, boQua: false };
        }

        var raw = luu.nhap;
        var ke = {
            dien: chuoi(raw.dien),
            nuoc: chuoi(raw.nuoc),
            batDau: Boolean(raw.batDau),
            dienCu: chuoi(raw.dienCu),
            nuocCu: chuoi(raw.nuocCu)
        };
        var boQua = false;

        if (!phong.coTheBatDauTheoDoi) {
            if (ke.batDau && (
                (ke.dienCu !== '' && !soBang(ke.dienCu, macDinh.dienCu)) ||
                (ke.nuocCu !== '' && !soBang(ke.nuocCu, macDinh.nuocCu))
            )) {
                boQua = true;
            }
            ke.batDau = false;
            ke.dienCu = macDinh.dienCu;
            ke.nuocCu = macDinh.nuocCu;
        }

        if (biKhoa(phong, ke)) {
            if (ke.dien !== '' && !soBang(ke.dien, macDinh.dien)) boQua = true;
            if (ke.nuoc !== '' && !soBang(ke.nuoc, macDinh.nuoc)) boQua = true;
            if (ke.batDau && (
                (ke.dienCu !== '' && !soBang(ke.dienCu, macDinh.dienCu)) ||
                (ke.nuocCu !== '' && !soBang(ke.nuocCu, macDinh.nuocCu))
            )) {
                boQua = true;
            }
            return { nhap: macDinh, boQua: boQua };
        }

        var dsLoai = ['dien', 'nuoc'];
        for (var i = 0; i < dsLoai.length; i++) {
            var loai = dsLoai[i];
            var f = truongDongHo(phong, loai);
            var vetLuu = loai === 'dien' ? luu.vetDien : luu.vetNuoc;
            var vetHienTai = vetDongHo(phong, loai);

            if (vetLuu !== vetHienTai) {
                if (ke[loai] !== '' && !soBang(ke[loai], macDinh[loai])) {
                    boQua = true;
                }
                ke[loai] = macDinh[loai];

                var cuLuu = chuoi(vetLuu).split('|')[0];
                if (phong.isDaChot || cuLuu !== chuoi(f.cu)) {
                    if (ke.batDau && ke[f.keyCu] !== '' && !soBang(ke[f.keyCu], macDinh[f.keyCu])) {
                        boQua = true;
                    }
                    ke[f.keyCu] = macDinh[f.keyCu];
                    if (phong.isDaChot) {
                        ke.batDau = macDinh.batDau;
                    }
                }
            } else if (ke[loai] === '' && daCoSo(phong, loai)) {
                ke[loai] = macDinh[loai];
            }
        }

        return { nhap: ke, boQua: boQua };
    }

    function kyTruoc(loc) {
        return loc.thang > 1 ? { thang: loc.thang - 1, nam: loc.nam } : { thang: 12, nam: loc.nam - 1 };
    }

    // Tick "bắt đầu theo dõi" trong khi tháng trước phòng đã có hợp đồng mà chưa có số: thường là chọn nhầm kỳ.
    function nghiNhamKy(phong, nhap) {
        return Boolean(phong.khoaViKyTruoc && phong.coTheBatDauTheoDoi && nhap && nhap.batDau);
    }

    function laTuAnhChinhThuc(phong, loai, giaTri) {
        var f = truongDongHo(phong, loai);
        return Boolean(f.coAnhChinhThuc && f.giaTriAnh !== null && f.giaTriAnh !== undefined && giaTri === Number(f.giaTriAnh));
    }

    function taoMucChot(phong, nhap, lyDo) {
        var batDau = dangBatDau(phong, nhap);
        var dienCu = batDau ? docSo(nhap.dienCu) : Number(phong.chiSoDienCu);
        var nuocCu = batDau ? docSo(nhap.nuocCu) : Number(phong.chiSoNuocCu);
        var dienMoi = docSo(nhap.dien);
        var nuocMoi = docSo(nhap.nuoc);
        var anhDien = laTuAnhChinhThuc(phong, 'dien', dienMoi);
        var anhNuoc = laTuAnhChinhThuc(phong, 'nuoc', nuocMoi);
        var lyDoGui = lyDo ? String(lyDo) : null;

        return {
            dichVuDienNuocCuaPhongId: phong.dichVuDienNuocCuaPhongId,
            phongTroId: phong.phongTroId,
            dienMode: anhDien ? 1 : 2,
            nuocMode: anhNuoc ? 1 : 2,
            chiSoDienCu: dienCu,
            chiSoDienMoi: dienMoi,
            chiSoNuocCu: nuocCu,
            chiSoNuocMoi: nuocMoi,
            lyDoNhapThuCongDien: anhDien ? null : lyDoGui,
            lyDoNhapThuCongNuoc: anhNuoc ? null : lyDoGui,
            batDauTheoDoi: batDau,
            chiSoDienDauKy: batDau ? dienCu : null,
            chiSoNuocDauKy: batDau ? nuocCu : null
        };
    }

    function phongKe(ds, layNhap, idHienTai) {
        var list = ds || [];
        var start = 0;
        if (idHienTai !== null && idHienTai !== undefined) {
            var idx = list.findIndex(function (p) { return p.phongTroId === idHienTai; });
            if (idx === -1) return null;
            start = idx + 1;
        }
        for (var i = start; i < list.length; i++) {
            var p = list[i];
            if (!ghiDuoc(p)) continue;
            var nhap = layNhap(p.phongTroId);
            if (trangThai(p, nhap) !== 'da-chot') {
                return p.phongTroId;
            }
        }
        return null;
    }

    // Đồng hồ còn ảnh chờ người xác nhận, theo thứ tự phòng, điện trước nước.
    function hangDoiAnh(ds, layNhap) {
        var hang = [];
        (ds || []).forEach(function (p) {
            if (p.isDaChot || biKhoa(p, layNhap(p.phongTroId))) return;
            ['dien', 'nuoc'].forEach(function (loai) {
                if (coAnhCho(p, loai)) hang.push({ phongTroId: p.phongTroId, loai: loai });
            });
        });
        return hang;
    }

    // Phần sửa nháp để bỏ các số sai hoặc nhỏ hơn số cũ (trả về số của server, chưa có thì trống).
    function boSoSai(phong, nhap) {
        var macDinh = nhapMacDinh(phong);
        var doi = {};
        ['dien', 'nuoc'].forEach(function (loai) {
            var keyCu = loai + 'Cu';
            if (nhap.batDau && Number.isNaN(docSo(nhap[keyCu]))) doi[keyCu] = macDinh[keyCu];
            var kt = kiemSo(phong, nhap, loai);
            if (kt === 'sai' || kt === 'nho-hon-cu' || Number.isNaN(docSo(nhap[loai]))) doi[loai] = macDinh[loai];
        });
        return doi;
    }

    var api = {
        docSo: docSo,
        daCoSo: daCoSo,
        nhapMacDinh: nhapMacDinh,
        biKhoa: biKhoa,
        ghiDuoc: ghiDuoc,
        chiSoCu: chiSoCu,
        kiemSo: kiemSo,
        daSua: daSua,
        coAnhCho: coAnhCho,
        trangThai: trangThai,
        nhanThieu: nhanThieu,
        sapXepPhong: sapXepPhong,
        vetDongHo: vetDongHo,
        khoiPhuc: khoiPhuc,
        kyTruoc: kyTruoc,
        nghiNhamKy: nghiNhamKy,
        taoMucChot: taoMucChot,
        phongKe: phongKe,
        hangDoiAnh: hangDoiAnh,
        boSoSai: boSoSai
    };

    if (typeof module !== 'undefined' && module.exports) {
        module.exports = api;
    }
    if (root) {
        root.DienNuocTrangThai = api;
    }
})(typeof window !== 'undefined' ? window : globalThis);
