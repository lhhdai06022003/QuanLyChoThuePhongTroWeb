/* Đi ghi số: mỗi lần một phòng, đủ hai số thì chốt luôn rồi sang phòng kế. Dữ liệu và nháp dùng chung DienNuocKho. */
(function (window, $) {
    'use strict';

    var T = window.DienNuocTrangThai;
    var Kho = window.DienNuocKho;
    var Bang = window.DienNuocBang;
    var LOAI = ['dien', 'nuoc'];
    var LY_DO = 'Nhân viên ghi số trực tiếp tại phòng';

    var dsId = [];                        // phòng ghi được lúc mở; giữ cố định để "Phòng i/n" không nhảy
    var idHienTai = null;                 // null là màn tổng kết
    var dangSua = Object.create(null);
    var dangXuLy = false;
    var loiChot = '';
    var luotMo = 0;

    // Ảnh: khóa "phòng:loại". Đổi kỳ thì bỏ hết.
    var luotKy = 0;
    var luotAnh = 0;
    var anhPhong = null;                  // { data } hoặc { loi } của phòng đang đứng
    var anhVua = Object.create(null);
    var dangTai = Object.create(null);
    var loiAnh = Object.create(null);

    var $modal = $('#modalDiGhi');
    var khung = Object.create(null);

    var cheDo = window.DienNuocDungChung.taoCheDo($modal[0], 'di-ghi', function () {
        luotMo++;
        roiPhong();
        idHienTai = null;
        $('#btnDiGhi')[0].focus({ preventScroll: true });
    });

    function oDongHo(loai) {
        return $modal.find('.dg-dong-ho[data-loai="' + loai + '"]');
    }

    function khoaAnh(id, loai) {
        return id + ':' + loai;
    }

    function phongKe(id) {
        return T.phongKe(Kho.dsPhong(), Kho.layNhap, id);
    }

    function tenPhong(id) {
        var p = Kho.layPhong(id);
        return p ? p.tenPhong : '';
    }

    function moNhap(p, nhap) {
        if (T.biKhoa(p, nhap)) return false;
        return !p.isDaChot || T.daSua(p, nhap) || Boolean(dangSua[p.phongTroId]);
    }

    function nhanTrangThai(p, nhap) {
        var tt = T.trangThai(p, nhap);
        return tt === 'chua-ghi' ? T.nhanThieu(p, nhap) : Bang.trangThaiMeta[tt].ten;
    }

    function nhanNganChonPhong(p, nhap) {
        var tt = T.trangThai(p, nhap);
        if (tt === 'da-khoa') return p.coTheBatDauTheoDoi ? 'Đầu kỳ' : 'Đã khóa';
        if (tt === 'cho-duyet-anh') return 'Duyệt ảnh';
        if (tt === 'chua-ghi') {
            var n = T.nhanThieu(p, nhap);
            return n === 'Thiếu số nước' ? 'Thiếu nước' : n === 'Thiếu số điện' ? 'Thiếu điện' : 'Chưa ghi';
        }
        return Bang.trangThaiMeta[tt].ten;
    }

    // Nút chính theo tình trạng của phòng đang đứng.
    function nutChinh(p, nhap) {
        var ke = phongKe(p.phongTroId);
        var tt = T.trangThai(p, nhap);
        if (loiChot) return { chu: 'Thử lại', viec: 'chot' };
        if (tt === 'cho-chot') {
            return {
                chu: (p.isDaChot ? 'Chốt lại' : 'Chốt') + (ke ? ', sang ' + tenPhong(ke) : ' và xem tổng kết'),
                viec: 'chot'
            };
        }
        if (p.isDaChot && (tt === 'da-chot' || tt === 'da-khoa')) {
            return { chu: ke ? 'Sang ' + tenPhong(ke) : 'Xem tổng kết', viec: 'sang' };
        }
        return { chu: 'Để sau, ' + (ke ? 'sang ' + tenPhong(ke) : 'xem tổng kết'), viec: 'de-sau' };
    }

    function nutPhu(p, mo, khoa) {
        if (loiChot) return { chu: 'Để sau', viec: 'de-sau' };
        if (p.isDaChot && mo) return { chu: 'Hủy sửa', viec: 'huy-sua' };
        if (p.isDaChot && !khoa) return { chu: 'Sửa số', viec: 'sua' };
        return null;
    }

    function veNut(chinh, phu) {
        $('#btnDgChinh').text(chinh.chu).data('viec', chinh.viec)
            .prop('disabled', dangXuLy).toggleClass('btn-loading', dangXuLy)
            .toggleClass('btn-primary', chinh.viec !== 'sang' && chinh.viec !== 'de-sau')
            .toggleClass('btn-outline-primary', chinh.viec === 'sang' || chinh.viec === 'de-sau');
        $('#btnDgPhu').toggleClass('d-none', !phu).prop('disabled', dangXuLy)
            .text(phu ? phu.chu : '').data('viec', phu ? phu.viec : '');
    }

    function veDau() {
        var tongKet = idHienTai === null;
        var viTri = dsId.indexOf(idHienTai);
        $('#dgViTri').text(tongKet ? 'Tổng kết' : 'Phòng ' + (viTri + 1) + '/' + dsId.length);

        var html = (tongKet ? '<option value="">Chọn phòng</option>' : '') + dsId.map(function (id) {
            var p = Kho.layPhong(id);
            if (!p) return '';
            return '<option value="' + id + '">' + escapeHtml(p.tenPhong + ' · ' + nhanNganChonPhong(p, Kho.layNhap(id))) + '</option>';
        }).join('');
        var $chon = $('#dgChonPhong');
        if ($chon.data('html') !== html) $chon.html(html).data('html', html);
        $chon.val(tongKet ? '' : String(idHienTai)).prop('disabled', dangXuLy);

        $('#btnDgLui').prop('disabled', dangXuLy || (!tongKet && viTri <= 0));
        $('#btnDgTien').prop('disabled', dangXuLy || tongKet);
    }

    function datGiaTri($o, giaTri, ep) {
        // Không ghi đè ô đang gõ, trừ khi vừa sang phòng khác.
        if (!ep && $o[0] === document.activeElement) return;
        if ($o.val() !== giaTri) $o.val(giaTri);
    }

    function quyenChup(p) {
        if (!anhPhong) return { tat: true, chu: '' };
        if (anhPhong.loi) return { tat: false, chu: '' };
        var d = anhPhong.data;
        if (p && p.khoaViKyTruoc && p.coTheBatDauTheoDoi && !d.coTheTaiAnh) {
            return { tat: true, chu: 'Chụp ảnh sẽ dùng được sau khi chốt kỳ đầu tiên này.' };
        }
        if (d.kyBiKhoa) return { tat: true, chu: d.lyDoKhoa || 'Kỳ đã khóa.' };
        if (!d.coTheTaiAnh) return { tat: true, chu: d.lyDoKhongTheTai || 'Không thể tải ảnh cho kỳ này.' };
        return { tat: false, chu: '' };
    }

    function veAnh(p, nhap, loai, mo, chup) {
        var $o = oDongHo(loai);
        var key = khoaAnh(p.phongTroId, loai);
        var anh = mo ? anhVua[key] : null;
        var loi = dangTai[key] ? null : loiAnh[key];
        var canXacNhan = Boolean(anh && anh.coTheXacNhan);
        var chu = '';

        if (dangTai[key]) chu = 'Đang tải ảnh và đọc số…';
        else if (loi) chu = loi.message;
        else if (canXacNhan && anh.giaTriAISo !== null && anh.giaTriAISo !== undefined) chu = 'Máy đọc được ' + Bang.dinhDangSo(anh.giaTriAISo);
        else if (canXacNhan) chu = 'Máy không đọc được số, hãy nhập số bên dưới.';
        else if (anh && anh.trangThai === 5) chu = 'Ảnh chưa dùng được, hãy chụp lại.';
        else if (anh) chu = 'Đã gửi ảnh, chờ người có quyền duyệt.';

        $o.find('.dg-anh').toggleClass('d-none', !chu).toggleClass('mt-0 border-top-0 pt-0', canXacNhan);
        $o.find('.dg-anh-chu').toggleClass('text-danger', Boolean(loi)).text(chu);
        $o.find('.dg-chup-lai').toggleClass('d-none', !canXacNhan || Boolean(chup && chup.tat)).prop('disabled', dangXuLy || Boolean(dangTai[key]));
        $o.find('.dg-tai-lai').toggleClass('d-none', !loi);

        if (!canXacNhan) {
            khung[loai].dong();
        } else if (khung[loai].anhId() !== anh.id) {
            khung[loai].mo({
                phongTroId: p.phongTroId,
                loai: loai,
                anh: anh,
                soCu: T.chiSoCu(p, null, loai)
            }, nhap[loai]);
        }
        return canXacNhan;
    }

    function veDongHo(p, nhap, loai, tt, ep) {
        var $o = oDongHo(loai);
        var $moi = $o.find('.dg-in-moi');
        var $cu = $o.find('.dg-in-cu');
        var dangTaiAnh = Boolean(dangTai[khoaAnh(p.phongTroId, loai)]);
        var batDau = Boolean(tt.mo && p.coTheBatDauTheoDoi && nhap.batDau);
        var kt = T.kiemSo(p, nhap, loai);
        var md = Bang.chuMucDung(p, nhap, loai);
        var cb = Bang.tinhCanhBao(p, nhap, loai);
        // Đang hiện khung xác nhận số từ ảnh thì ẩn ô nhập trùng phía trên để chỉ còn 1 ô rõ ràng.
        var dangXacNhanAnh = veAnh(p, nhap, loai, tt.mo, tt.chup);
        // Cảnh báo đỏ đã nói rõ lỗi giảm số thì không lặp lại dòng "Mới phải ≥ cũ".
        var anMucDung = kt === 'trong' || (tt.khoa && nhap[loai] === '') || (kt === 'nho-hon-cu' && cb.show);

        $o.find('.dg-o-cu').toggleClass('d-none', batDau);
        $o.find('.dg-so-cu').text(Bang.dinhDangSo(T.chiSoCu(p, nhap, loai)));
        $o.find('.dg-dau-ky').toggleClass('d-none', !batDau);
        datGiaTri($cu, nhap[loai + 'Cu'], ep);
        $cu.prop('disabled', dangXuLy).toggleClass('is-invalid', batDau && kt === 'thieu-dau-ky');

        $o.find('.dg-nhan-moi').toggleClass('d-none', !tt.mo || dangXacNhanAnh);
        $o.find('.dg-nhap').toggleClass('d-none', dangXacNhanAnh);
        datGiaTri($moi, nhap[loai], ep);
        $moi.toggleClass('d-none', !tt.mo).prop('disabled', dangXuLy)
            .toggleClass('is-invalid', kt === 'sai' || kt === 'nho-hon-cu');
        $o.find('.dg-so-chu').toggleClass('d-none', tt.mo).text(Bang.dinhDangSo(T.docSo(nhap[loai])));

        $o.find('.dg-muc-dung').toggleClass('d-none', dangXacNhanAnh).attr('class', 'dg-muc-dung ' + md.lop + (dangXacNhanAnh ? ' d-none' : ''))
            .text(anMucDung ? '' : md.text + (Bang.laTuAnhDaXacNhan(p, nhap, loai) ? ' · từ ảnh đã xác nhận' : ''));

        var cuVal = T.chiSoCu(p, nhap, loai);
        var hienDungSoCu = tt.mo && !dangXacNhanAnh && kt === 'trong' && !batDau && cuVal !== null && !Number.isNaN(cuVal);
        $o.find('.dg-dung-so-cu').toggleClass('d-none', !hienDungSoCu)
            .text(hienDungSoCu ? ('Không dùng (= ' + Bang.dinhDangSo(cuVal) + ')') : '');

        $o.find('.dg-canh-bao').attr('class', 'dg-canh-bao ' + cb.lop + (cb.show && !dangXacNhanAnh ? '' : ' d-none')).text(cb.text);
        var hienGoiY = !dangXacNhanAnh && cb.goiY !== null && cb.goiY !== undefined;
        $o.find('.dg-goi-y').toggleClass('d-none', !hienGoiY)
            .html(hienGoiY ? '<button type="button" class="btn btn-sm btn-outline-primary dg-ap-dung-goi-y" data-val="' +
                escapeHtml(String(cb.goiY)) + '">Dùng ' + escapeHtml(Bang.dinhDangSo(cb.goiY)) + '</button>' : '');

        $o.find('.dg-chup').toggleClass('d-none', !tt.mo)
            .prop('disabled', tt.chup.tat || dangXuLy || dangTaiAnh).toggleClass('btn-loading', dangTaiAnh);
    }

    function vePhong(ep) {
        var p = Kho.layPhong(idHienTai);
        if (!p) return;
        var nhap = Kho.layNhap(idHienTai);
        var khoa = T.biKhoa(p, nhap);
        var tt = { khoa: khoa, mo: moNhap(p, nhap), chup: quyenChup(p) };

        $('#dgTenPhong').text(p.tenPhong);
        $('#dgNguoiThue').text(p.tenNguoiDaiDien || '');
        $('#dgTrangThai').attr('class', 'badge ' + Bang.trangThaiMeta[T.trangThai(p, nhap)].lop).text(nhanTrangThai(p, nhap));
        var lyDoKhoaChu = p.coTheBatDauTheoDoi ? 'Chưa có lịch sử. Nhập số đầu kỳ để bắt đầu ghi.' : (p.lyDoKhoa || '');
        $('#dgLyDoKhoa').toggleClass('d-none', !(khoa && lyDoKhoaChu)).text(lyDoKhoaChu);
        $('#dgOBatDau').toggleClass('d-none', !(p.coTheBatDauTheoDoi && (tt.mo || khoa)))
            .toggleClass('is-active', Boolean(nhap.batDau));
        $('#dgBatDau').prop('checked', Boolean(nhap.batDau)).prop('disabled', dangXuLy);
        $('#dgBatDauChu').text(nhap.batDau ? 'Đang nhập số đầu kỳ' : 'Nhập số đầu kỳ để bắt đầu');
        LOAI.forEach(function (loai) { veDongHo(p, nhap, loai, tt, ep); });
        $('#dgLyDoAnh').toggleClass('d-none', !(tt.mo && tt.chup.chu)).text(tt.chup.chu);
        $('#dgLoi').toggleClass('d-none', !loiChot).text(loiChot);
        veNut(nutChinh(p, nhap), nutPhu(p, tt.mo, khoa));
    }

    function veTongKet() {
        var daChot = 0;
        var con = 0;
        var khoa = 0;
        Kho.dsPhong().forEach(function (p) {
            if (p.isDaChot) daChot++;
            if (!T.ghiDuoc(p)) {
                if (!p.isDaChot) khoa++;
            } else if (T.trangThai(p, Kho.layNhap(p.phongTroId)) !== 'da-chot') {
                con++;
            }
        });
        $('#dgTongKet .dn-cd-tong-ket-icon').toggleClass('d-none', con > 0);
        $('#dgTongKetChu').text('Đã chốt ' + daChot + ' phòng, còn ' + con + ' phòng');
        $('#dgTongKetKhoa').toggleClass('d-none', khoa === 0).text(khoa + ' phòng đang khóa, xem lý do ở bảng.');
        veNut({ chu: 'Về bảng', viec: 've-bang' }, con ? { chu: 'Xem phòng còn lại', viec: 'con-lai' } : null);
    }

    function ve(ep) {
        if (!cheDo.dangMo()) return;
        var tongKet = idHienTai === null;
        $('#dgPhong').toggleClass('d-none', tongKet);
        $('#dgTongKet').toggleClass('d-none', !tongKet);
        veDau();
        if (tongKet) veTongKet();
        else vePhong(ep);
    }

    function tapTrung($o) {
        $o[0].focus({ preventScroll: true });
        if ($o.is('input')) $o[0].select();
        $o[0].scrollIntoView({ block: 'nearest', behavior: 'instant' });
    }

    // Con trỏ tới ô đầu tiên còn phải nhập; phòng đã xong hoặc đang khóa thì tới nút chính.
    function tapTrungOThieu() {
        if (idHienTai === null) {
            tapTrung($('#dgTongKetChu'));
            return;
        }
        var p = Kho.layPhong(idHienTai);
        var nhap = Kho.layNhap(idHienTai);
        if (moNhap(p, nhap)) {
            for (var i = 0; i < LOAI.length; i++) {
                var kt = T.kiemSo(p, nhap, LOAI[i]);
                if (kt !== 'hop-le') {
                    tapTrung(oDongHo(LOAI[i]).find(kt === 'thieu-dau-ky' ? '.dg-in-cu' : '.dg-in-moi'));
                    return;
                }
            }
        }
        tapTrung($('#btnDgChinh'));
    }

    // Rời phòng đang đứng: bỏ chữ gõ hỏng (ô số không hiện lại được) và vẽ lại dòng của bảng phía sau.
    function roiPhong() {
        var id = idHienTai;
        var p = id === null ? null : Kho.layPhong(id);
        if (!p) return;
        var nhap = Kho.layNhap(id);
        var macDinh = T.nhapMacDinh(p);
        var doi = {};
        ['dien', 'nuoc', 'dienCu', 'nuocCu'].forEach(function (k) {
            if (Number.isNaN(T.docSo(nhap[k]))) doi[k] = macDinh[k];
        });
        if (Object.keys(doi).length) Kho.suaNhap(id, doi);
        delete dangSua[id];
        Bang.veDong(id);
    }

    function sang(id) {
        roiPhong();
        idHienTai = id;
        loiChot = '';
        anhPhong = null;
        LOAI.forEach(function (loai) { khung[loai].dong(); });
        ve(true);
        $('#dgThan').scrollTop(0);
        tapTrungOThieu();
        if (id !== null) taiQuyenChup(id);
    }

    function taiQuyenChup(id) {
        var luot = ++luotAnh;
        Kho.layAnh(id).then(function (data) {
            return { data: data };
        }, function () {
            // Không biết được quyền thì vẫn cho chụp, server kiểm lại khi tải lên.
            return { loi: true };
        }).then(function (kq) {
            if (luot !== luotAnh) return;
            anhPhong = kq;
            ve();
        });
    }

    function deSau() {
        var id = idHienTai;
        var doi = T.boSoSai(Kho.layPhong(id), Kho.layNhap(id));
        if (Object.keys(doi).length) Kho.suaNhap(id, doi);
        sang(phongKe(id));
    }

    // Số bất thường hoặc kỳ bắt đầu theo dõi: hỏi lại một lần trước khi chốt.
    function hoiLai(p, canhBao) {
        var cau = canhBao.map(function (w) { return Bang.cauCanhBao(w, false); });
        if (p.coTheBatDauTheoDoi && Kho.layNhap(p.phongTroId).batDau) cau.push(Bang.cauBatDau([p.tenPhong]));
        if (cau.length === 0) return true;
        var batThuong = canhBao.length > 0;
        return Swal.fire({
            icon: batThuong ? 'warning' : 'question',
            titleText: batThuong ? 'Số của phòng ' + p.tenPhong + ' bất thường, vẫn chốt?' : 'Chốt phòng ' + p.tenPhong + '?',
            text: cau.join(' '),
            showCancelButton: true,
            confirmButtonText: batThuong ? 'Vẫn chốt' : 'Chốt phòng',
            cancelButtonText: 'Xem lại',
            returnFocus: false
        }).then(function (r) { return r.isConfirmed; });
    }

    function chot() {
        var id = idHienTai;
        var p = Kho.layPhong(id);
        // Đang gửi xác nhận ảnh thì đợi xong, không để hai yêu cầu cùng sửa một kỳ.
        if (!p || dangXuLy || LOAI.some(function (loai) { return khung[loai].dangGui(); })) return;
        var luot = luotMo;
        function conDung() { return cheDo.dangMo() && luot === luotMo && idHienTai === id; }

        dangXuLy = true;
        loiChot = '';
        ve();
        Kho.kiemNgay(id).then(function (canhBao) {
            return conDung() && hoiLai(p, canhBao);
        }).then(function (dongY) {
            if (!dongY || !conDung()) return false;
            return Bang.hoiNhamKy([id]).then(function (kq) {
                // Đã chuyển sang kỳ trước: về bảng để thấy kỳ mới cùng số vừa mang theo.
                if (kq === 'doi') cheDo.dong();
                return kq === 'chot';
            });
        }).then(function (dongY) {
            if (!dongY || !conDung()) return 'thoi';
            return Kho.chot([id], LY_DO).then(function () { return 'xong'; });
        }).catch(function (err) {
            var chu = (err && err.message) || 'Đang chốt phòng khác, hãy thử lại sau giây lát.';
            if (conDung()) loiChot = chu;
            else showError('Phòng ' + p.tenPhong + ': ' + chu);
            return 'loi';
        }).then(function (kq) {
            dangXuLy = false;
            if (kq === 'xong') {
                delete dangSua[id];
                Bang.xongSua(id);
            }
            ve();
            if (!conDung()) return;
            if (kq === 'xong') {
                sang(phongKe(id));
                $('#dgThongBao').text('Đã chốt phòng ' + p.tenPhong + '.');
            } else if (kq === 'loi') {
                tapTrung($('#btnDgChinh'));
                $('#dgLoi')[0].scrollIntoView({ block: 'nearest', behavior: 'instant' });
            } else {
                tapTrung(oDongHo('dien').find('.dg-in-moi'));
            }
        });
    }

    function lamViec(viec) {
        if (dangXuLy) return;
        var id = idHienTai;
        $('#dgThongBao').text('');
        if (viec === 'chot') {
            chot();
        } else if (viec === 'de-sau') {
            deSau();
        } else if (viec === 'sang') {
            sang(phongKe(id));
        } else if (viec === 'con-lai') {
            sang(phongKe(null));
        } else if (viec === 've-bang') {
            cheDo.dong();
        } else if (viec === 'sua') {
            dangSua[id] = true;
            ve(true);
            tapTrung(oDongHo('dien').find('.dg-in-moi'));
        } else if (viec === 'huy-sua') {
            delete dangSua[id];
            Kho.boNhap([id]);
            ve(true);
            tapTrung($('#btnDgChinh'));
        }
    }

    function guiAnh(id, loai, file) {
        var key = khoaAnh(id, loai);
        var ky = luotKy;
        if (dangTai[key]) return;
        dangTai[key] = true;
        delete loiAnh[key];
        delete anhVua[key];
        ve();
        Kho.taiLenAnh(id, loai, file).then(function (anh) {
            // Ảnh đọc rõ có thể đã được server tự xác nhận ngay sau khi tải lên: hỏi lại trạng thái mới nhất.
            return Kho.layAnh(id).then(function (data) {
                if (ky === luotKy && idHienTai === id) anhPhong = { data: data };
                return (data[loai === 'dien' ? 'anhDien' : 'anhNuoc'] || []).find(function (a) { return a.id === anh.id; }) || anh;
            }, function () { return anh; });
        }).then(function (anh) {
            if (ky === luotKy && !anh.laChinhThuc) anhVua[key] = anh;
        }, function (err) {
            if (ky === luotKy) loiAnh[key] = { message: (err && err.message) || 'Có lỗi xảy ra khi tải ảnh lên.', file: file };
        }).then(function () {
            if (ky !== luotKy) return;
            delete dangTai[key];
            ve();
        });
    }

    function ganSuKien() {
        $('#btnDiGhi').on('click', function () { mo(); });
        $('#btnDgDong').on('click', cheDo.dong);
        $('#btnDgLui').on('click', function () {
            $('#dgThongBao').text('');
            sang(idHienTai === null ? dsId[dsId.length - 1] : dsId[dsId.indexOf(idHienTai) - 1]);
        });
        $('#btnDgTien').on('click', function () {
            var ke = dsId[dsId.indexOf(idHienTai) + 1];
            $('#dgThongBao').text('');
            sang(ke === undefined ? null : ke);
        });
        $('#dgChonPhong').on('change', function () {
            var id = Number($(this).val());
            $('#dgThongBao').text('');
            if (id) sang(id);
        });
        $('#btnDgChinh, #btnDgPhu').on('click', function () { lamViec($(this).data('viec')); });

        $modal.on('wheel', 'input[type="number"]', function (e) {
            if (document.activeElement === this) e.preventDefault();
        });

        $modal.on('click', '.dg-dung-so-cu', function () {
            var loai = $(this).closest('.dg-dong-ho').data('loai');
            var p = Kho.layPhong(idHienTai);
            var nhap = Kho.layNhap(idHienTai);
            if (!p || !nhap) return;
            var val = String(T.chiSoCu(p, nhap, loai));
            var doi = {};
            doi[loai] = val;
            loiChot = '';
            $('#dgThongBao').text('');
            Kho.suaNhap(idHienTai, doi);
            Kho.kiemBatThuong(idHienTai, loai);
            ve(true);
        });

        $modal.on('click', '.dg-ap-dung-goi-y', function () {
            var loai = $(this).closest('.dg-dong-ho').data('loai');
            var val = String($(this).data('val'));
            var doi = {};
            doi[loai] = val;
            loiChot = '';
            $('#dgThongBao').text('');
            Kho.suaNhap(idHienTai, doi);
            Kho.kiemBatThuong(idHienTai, loai);
            ve(true);
            tapTrung(oDongHo(loai).find('.dg-in-moi'));
        });

        $modal.on('input', '.dg-in-moi, .dg-in-cu', function () {
            var loai = $(this).data('loai');
            var laSoMoi = $(this).hasClass('dg-in-moi');
            var doi = {};
            doi[laSoMoi ? loai : loai + 'Cu'] = this.validity && this.validity.badInput ? 'x' : String($(this).val());
            loiChot = '';
            $('#dgThongBao').text('');
            Kho.suaNhap(idHienTai, doi);
            if (laSoMoi) Kho.kiemBatThuong(idHienTai, loai);
        });

        $modal.on('keydown', '.dg-in-moi, .dg-in-cu', function (e) {
            if (e.key !== 'Enter') return;
            e.preventDefault();
            if (e.originalEvent.repeat) return;
            var loai = $(this).data('loai');
            if ($(this).hasClass('dg-in-cu')) tapTrung(oDongHo(loai).find('.dg-in-moi'));
            else if (loai === 'dien') tapTrung(oDongHo('nuoc').find(Kho.layNhap(idHienTai).batDau ? '.dg-in-cu' : '.dg-in-moi'));
            else tapTrung($('#btnDgChinh'));
        });

        // Giữ phím Enter không được chạy qua nhiều phòng.
        $('#btnDgChinh').on('keydown', function (e) {
            if (e.key === 'Enter' && e.originalEvent.repeat) e.preventDefault();
        });

        $('#dgBatDau').on('change', function () {
            var p = Kho.layPhong(idHienTai);
            loiChot = '';
            Kho.suaNhap(idHienTai, {
                batDau: this.checked,
                dienCu: String(p.chiSoDienCu),
                nuocCu: String(p.chiSoNuocCu)
            });
            LOAI.forEach(function (loai) { Kho.kiemBatThuong(idHienTai, loai); });
            ve(true);
            if (this.checked) tapTrung(oDongHo('dien').find('.dg-in-cu'));
        });

        $modal.on('click', '.dg-chup', function () {
            $(this).siblings('.dg-file').trigger('click');
        });
        $modal.on('click', '.dg-chup-lai', function () {
            $(this).closest('.dg-dong-ho').find('.dg-file').trigger('click');
        });
        $modal.on('change', '.dg-file', function () {
            var file = this.files && this.files[0];
            var loai = $(this).closest('.dg-dong-ho').data('loai');
            if (file) guiAnh(idHienTai, loai, file);
            this.value = '';
        });
        $modal.on('click', '.dg-tai-lai', function () {
            var loai = $(this).closest('.dg-dong-ho').data('loai');
            var loi = loiAnh[khoaAnh(idHienTai, loai)];
            if (loi) guiAnh(idHienTai, loai, loi.file);
        });

        Kho.khi('tai', function () {
            luotKy++;
            anhVua = Object.create(null);
            dangTai = Object.create(null);
            loiAnh = Object.create(null);
        });
        ['nhap', 'canh-bao', 'phong'].forEach(function (ten) {
            Kho.khi(ten, function () { ve(); });
        });
    }

    function mo(phongTroId) {
        if (cheDo.dangMo()) return;
        dsId = Kho.dsPhong().filter(T.ghiDuoc).map(function (p) { return p.phongTroId; });
        if (dsId.length === 0) return;
        $('#dgThongBao').text('');
        cheDo.mo();
        var id = Number(phongTroId);
        sang(dsId.indexOf(id) !== -1 ? id : phongKe(null));
    }

    LOAI.forEach(function (loai) {
        khung[loai] = window.DienNuocDungChung.taoKhungAnh(oDongHo(loai).find('.dg-khung-anh'), {
            id: 'dgAnh_' + loai,
            nhanSo: 'Số máy đọc được (sửa nếu sai)',
            cheDoAnh: false,
            khiXong: function (muc) {
                delete anhVua[khoaAnh(muc.phongTroId, muc.loai)];
                if (idHienTai !== muc.phongTroId) return;
                ve(true);
                tapTrungOThieu();
            }
        });
    });
    ganSuKien();

    window.DienNuocDiGhi = { mo: mo };
})(window, window.jQuery);
