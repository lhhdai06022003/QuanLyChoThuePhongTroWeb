/* Bảng nhập Chỉ số điện nước: điều phối bộ lọc, bàn phím, nháp và hộp xác nhận chốt qua DienNuocKho. */
(function (window, $) {
    'use strict';

    var T = window.DienNuocTrangThai;
    var Kho = window.DienNuocKho;
    var fmtSo = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 3 });

    var TRANG_THAI_META = {
        'da-khoa': { ten: 'Đã khóa', lop: 'bg-danger-lt' },
        'da-chot': { ten: 'Đã chốt', lop: 'bg-success-lt' },
        'cho-chot': { ten: 'Chờ chốt', lop: 'bg-primary-lt' },
        'cho-duyet-anh': { ten: 'Chờ duyệt ảnh', lop: 'bg-warning-lt' },
        'chua-ghi': { ten: 'Chưa ghi', lop: 'bg-secondary-lt' }
    };

    var LY_DO_MAC_DINH = 'Nhân viên ghi số trực tiếp tại phòng';

    var nguoiDungId = String($('#dnTrang').data('nguoi-dung-id') || '');
    var boLocHienTai = 'tat-ca';
    var tuKhoa = '';
    var focusPhongTroId = null;
    var dangSuaPhong = Object.create(null);
    var thongBaoKhoiPhuc = 0;
    var thongBaoBoQua = [];

    function dinhDangSo(val) {
        if (val === null || val === undefined || val === '' || Number.isNaN(Number(val))) return '—';
        return fmtSo.format(Number(val));
    }

    function khoaChiNhanh() {
        return 'dn-chi-nhanh:' + nguoiDungId;
    }

    function docChiNhanhNho() {
        try {
            return window.localStorage ? window.localStorage.getItem(khoaChiNhanh()) : null;
        } catch (e) {
            return null;
        }
    }

    function luuChiNhanhNho(val) {
        try {
            if (!window.localStorage) return;
            if (val) window.localStorage.setItem(khoaChiNhanh(), String(val));
        } catch (e) {
            // Trình duyệt chặn bộ nhớ: bỏ qua.
        }
    }

    function coOptionChiNhanh(val) {
        if (!val) return false;
        return $('#filterChiNhanh option').filter(function () {
            return $(this).val() === String(val);
        }).length > 0;
    }

    function coCanhBaoMoTa(id) {
        var d = Kho.canhBao(id, 'dien');
        var n = Kho.canhBao(id, 'nuoc');
        return Boolean((d && d.moTa) || (n && n.moTa));
    }

    function laTuAnhDaXacNhan(phong, nhap, loai) {
        var co = loai === 'dien' ? phong.coAnhDienChinhThuc : phong.coAnhNuocChinhThuc;
        var gtAnh = loai === 'dien' ? phong.giaTriDienXacNhanTuAnh : phong.giaTriNuocXacNhanTuAnh;
        var gtNhap = T.docSo(nhap[loai]);
        return Boolean(co && gtAnh !== null && gtAnh !== undefined && gtNhap !== null && !Number.isNaN(gtNhap) && gtNhap === Number(gtAnh));
    }

    function dangMoNhapChoPhong(phong, nhap) {
        if (T.biKhoa(phong, nhap)) return false;
        if (phong.isDaChot && !T.daSua(phong, nhap) && !dangSuaPhong[phong.phongTroId]) return false;
        return true;
    }

    function chuMucDung(phong, nhap, loai) {
        var donVi = loai === 'dien' ? 'kWh' : 'm³';
        var kt = T.kiemSo(phong, nhap, loai);
        if (kt === 'thieu-dau-ky') return { text: 'Thiếu đầu kỳ', lop: 'dn-loi-so', loi: true };
        if (kt === 'trong') return { text: 'Chưa ghi', lop: 'dn-delta-trong', loi: false };
        if (kt === 'sai') return { text: 'Số không hợp lệ', lop: 'dn-loi-so', loi: true };
        if (kt === 'nho-hon-cu') return { text: 'Mới phải ≥ cũ', lop: 'dn-loi-so', loi: true };

        var cu = T.chiSoCu(phong, nhap, loai);
        var moi = T.docSo(nhap[loai]);
        var diff = Math.round((moi - cu) * 1000) / 1000;
        if (diff === 0) return { text: 'Không dùng', lop: 'dn-delta', loi: false };
        return {
            text: '+' + fmtSo.format(diff) + ' ' + donVi,
            lop: 'dn-delta ' + (loai === 'dien' ? 'dn-delta-dien' : 'dn-delta-nuoc'),
            loi: false
        };
    }

    // Rút gọn thuật ngữ thống kê của server sang câu dễ hiểu cho chủ trọ; giữ nguyên nếu không khớp mẫu.
    function rutGonMoTaBatThuong(text) {
        return String(text).replace(
            /^Tiêu thụ\s+([\d.,]+)\s+(kWh|m³),\s+trung vị\s+\d+\s+kỳ của hợp đồng\s+([\d.,]+)\s+(kWh|m³)\s*\(cho phép\s+([\d.,]+)-([\d.,]+)\s+(kWh|m³)\)\.?$/i,
            'Dùng $1 $2 (bình thường $5–$6 $7, thường ~$3 $4)'
        );
    }

    // Câu cảnh báo bất thường của server kèm gợi ý, dùng chung cho bảng, đi ghi số và khung ảnh.
    function cauCanhBao(w, cheDoAnh) {
        var text = String(w.moTa).replace(/^(Điện|Nước):\s*/, '');
        text = text.charAt(0).toUpperCase() + text.slice(1);
        text = rutGonMoTaBatThuong(text);
        if (w.chiSoGoiY !== null && w.chiSoGoiY !== undefined) {
            text += '. Gợi ý: ' + fmtSo.format(Number(w.chiSoGoiY));
            if (w.sanLuongTheoGoiY !== null && w.sanLuongTheoGoiY !== undefined) {
                text += ' (tiêu thụ ' + fmtSo.format(Number(w.sanLuongTheoGoiY)) + ')';
            }
        }
        if (w.mucDo === 'Chan') {
            text += cheDoAnh
                ? '. Nếu đã đổi đồng hồ hoặc quay vòng, bấm Mở chi tiết.'
                : '. Đổi đồng hồ hoặc quay vòng: mở ảnh đồng hồ.';
        }
        return text;
    }

    function cauBatDau(dsTen) {
        return 'Bắt đầu theo dõi từ kỳ này: ' + dsTen.join(', ') +
            '. Chỉ số cũ lấy theo số đầu kỳ bạn đã nhập, các tháng trước coi như đã tính ngoài hệ thống.';
    }

    // Hỏi lại khi có phòng nghi chọn nhầm kỳ. Trả 'chot' (vẫn chốt kỳ đang mở), 'doi' (đã chuyển sang kỳ trước) hoặc 'thoi'.
    function hoiNhamKy(dsId) {
        var nghi = dsId.filter(function (id) { return T.nghiNhamKy(Kho.layPhong(id), Kho.layNhap(id)); });
        if (nghi.length === 0) return Promise.resolve('chot');

        var loc = Kho.boLoc();
        var truoc = T.kyTruoc(loc);
        var kyTruoc = 'tháng ' + truoc.thang + '/' + truoc.nam;
        var kyNay = 'tháng ' + loc.thang + '/' + loc.nam;
        var tenPhong = nghi.map(function (id) { return Kho.layPhong(id).tenPhong; }).join(', ');
        var mau = window.getComputedStyle(document.documentElement);
        return Swal.fire({
            icon: 'warning',
            titleText: 'Bạn đang chốt ' + kyNay + ', có đúng không?',
            text: tenPhong + ' có hợp đồng từ ' + kyTruoc + ' nhưng chưa có số điện nước ' + kyTruoc + '. Chốt ' + kyNay +
                ' xong sẽ không nhập được ' + kyTruoc + ' nữa.' +
                (Kho.luuDuoc() ? '' : ' Trình duyệt đang chặn lưu tạm nên đổi kỳ thì phải gõ lại số.'),
            showDenyButton: true,
            showCancelButton: true,
            // Hộp cảnh báo mặc định có nút xác nhận đỏ; ở đây đổi kỳ là lựa chọn an toàn nên dùng màu chính.
            confirmButtonColor: mau.getPropertyValue('--tblr-primary').trim() || undefined,
            denyButtonColor: mau.getPropertyValue('--tblr-secondary').trim() || undefined,
            confirmButtonText: 'Đổi sang tháng ' + truoc.thang,
            denyButtonText: 'Vẫn chốt tháng ' + loc.thang,
            cancelButtonText: 'Xem lại'
        }).then(function (r) {
            if (r.isDenied) return 'chot';
            if (!r.isConfirmed) return 'thoi';
            Kho.chuyenNhapVeKyTruoc(nghi);
            doiKy(-1);
            return 'doi';
        });
    }

    function tinhCanhBaoHtml(phong, nhap, loai) {
        if (T.biKhoa(phong, nhap) || nhap.batDau) return { show: false, lop: '', text: '', goiY: null };
        var w = Kho.canhBao(phong.phongTroId, loai);
        if (w && w.loiKiem) {
            return {
                show: true,
                lop: 'text-secondary',
                text: 'Không kiểm tra được bất thường. Hệ thống vẫn kiểm lại khi lưu.',
                goiY: null
            };
        }
        if (w && w.moTa) {
            return {
                show: true,
                lop: w.mucDo === 'Vang' ? 'text-warning' : 'text-danger',
                text: cauCanhBao(w, false),
                goiY: (w.chiSoGoiY !== null && w.chiSoGoiY !== undefined) ? Number(w.chiSoGoiY) : null
            };
        }
        var kt = T.kiemSo(phong, nhap, loai);
        if (kt === 'hop-le') {
            var cu = T.chiSoCu(phong, nhap, loai);
            var moi = T.docSo(nhap[loai]);
            if (cu !== null && moi === cu) {
                return {
                    show: true,
                    lop: 'text-warning',
                    text: 'Bằng số cũ (không dùng). Kiểm tra nếu có dùng.',
                    goiY: null
                };
            }
        }
        return { show: false, lop: '', text: '', goiY: null };
    }

    function htmlBadgeTrangThai(phong, nhap) {
        var tt = T.trangThai(phong, nhap);
        var meta = TRANG_THAI_META[tt] || TRANG_THAI_META['chua-ghi'];
        var nhan = tt === 'chua-ghi' ? T.nhanThieu(phong, nhap) : meta.ten;
        var html = '<div class="dn-tt-dong"><span class="badge ' + meta.lop + '">' + escapeHtml(nhan) + '</span></div>';
        if (tt === 'da-khoa') {
            if (phong.coTheBatDauTheoDoi) {
                html += '<div class="dn-lock-reason" title="' + escapeHtml(phong.lyDoKhoa || '') + '">Chưa có lịch sử. Nhập số đầu kỳ để bắt đầu ghi.</div>';
            } else if (phong.lyDoKhoa) {
                html += '<div class="dn-lock-reason">' + escapeHtml(phong.lyDoKhoa) + '</div>';
            }
            if (phong.suaQuaHoaDon) {
                var loc = Kho.boLoc();
                html += '<div class="small mt-1 dn-sua-hoa-don"><a href="/QuanLyNhaTro/QuanLyHoaDon?thang=' +
                    encodeURIComponent(loc.thang) + '&nam=' + encodeURIComponent(loc.nam) + '">Sửa qua hóa đơn</a></div>';
            }
        }
        return html;
    }

    function htmlHanhDong(phong, nhap) {
        var tt = T.trangThai(phong, nhap);
        var soAnh = (phong.soAnhDien || 0) + (phong.soAnhNuoc || 0);
        var tenEsc = escapeHtml(phong.tenPhong);
        var parts = [];

        if (tt === 'cho-duyet-anh') {
            parts.push('<button type="button" class="btn btn-sm btn-outline-warning btn-duyet-anh-dong" data-phong-tro-id="' + phong.phongTroId + '">Duyệt ảnh</button>');
        }
        if (tt === 'da-chot' && !dangSuaPhong[phong.phongTroId]) {
            parts.push('<button type="button" class="btn btn-sm btn-outline-secondary btn-sua-so" data-phong-tro-id="' + phong.phongTroId + '">Sửa số</button>');
        } else if (tt === 'cho-chot' || (tt !== 'da-khoa' && dangSuaPhong[phong.phongTroId])) {
            parts.push('<button type="button" class="btn btn-sm btn-outline-primary btn-chot-phong" title="Chốt phòng ' + tenEsc + '">' +
                '<i class="ti ti-lock-check me-1" aria-hidden="true"></i>' + (phong.isDaChot ? 'Chốt lại' : 'Chốt') + '</button>');
            if (tt !== 'da-khoa' && phong.isDaChot && dangSuaPhong[phong.phongTroId]) {
                parts.push('<button type="button" class="btn btn-sm btn-ghost-secondary btn-huy-sua" data-phong-tro-id="' + phong.phongTroId + '">Hủy sửa</button>');
            }
        }

        var nhanAnh = soAnh > 0 ? String(soAnh) + ' ảnh' : 'Ảnh';
        parts.push('<button type="button" class="btn btn-sm btn-ghost-secondary btn-anh-chi-so" data-phong-tro-id="' + phong.phongTroId + '" title="Xem ảnh hoặc đổi/quay vòng đồng hồ">' +
            '<i class="ti ti-camera me-1" aria-hidden="true"></i>' + escapeHtml(nhanAnh) + '</button>');

        return parts.join('');
    }

    function htmlSoPhu(phong, nhap, loai, locked, md, kt) {
        if (locked && nhap[loai] === '') return '';
        var moNhap = dangMoNhapChoPhong(phong, nhap);
        var batDau = Boolean(phong.coTheBatDauTheoDoi && nhap.batDau);
        if (moNhap && kt === 'trong' && !batDau) {
            var cu = T.chiSoCu(phong, nhap, loai);
            if (cu !== null && !Number.isNaN(cu)) {
                return '<button type="button" class="dn-dung-so-cu" data-loai="' + loai + '" tabindex="-1" title="Điền lại số cũ (' +
                    escapeHtml(dinhDangSo(cu)) + ') khi phòng không dùng">= số cũ</button>';
            }
        }
        return '<span class="dn-delta ' + md.lop + '">' + escapeHtml(md.text) + '</span>';
    }

    function htmlNutGoiY(loai, goiY) {
        if (goiY === null || goiY === undefined) return '';
        return '<button type="button" class="btn btn-sm btn-outline-primary dn-ap-dung-goi-y" data-loai="' + loai +
            '" data-val="' + escapeHtml(String(goiY)) + '">Dùng ' + escapeHtml(dinhDangSo(goiY)) + '</button>';
    }

    function htmlOCapSo(phong, nhap, loai) {
        var isDien = loai === 'dien';
        var cuClass = isDien ? 'in-dien-cu' : 'in-nuoc-cu';
        var moiClass = isDien ? 'in-dien-moi' : 'in-nuoc-moi';
        var cuKey = isDien ? 'dienCu' : 'nuocCu';
        var nhanLoai = isDien ? 'điện' : 'nước';
        var tenEsc = escapeHtml(phong.tenPhong);
        var locked = T.biKhoa(phong, nhap);
        var moNhap = dangMoNhapChoPhong(phong, nhap);
        var batDau = Boolean(phong.coTheBatDauTheoDoi && nhap.batDau);
        var iconAnh = laTuAnhDaXacNhan(phong, nhap, loai)
            ? '<i class="ti ti-camera dn-icon-anh" title="Số từ ảnh đã xác nhận" aria-label="Số từ ảnh đã xác nhận"></i>'
            : '';

        var kt = T.kiemSo(phong, nhap, loai);
        var moiLoi = moNhap && (kt === 'sai' || kt === 'nho-hon-cu');
        var cuLoi = moNhap && batDau && kt === 'thieu-dau-ky';
        var capHtml;

        if (moNhap) {
            var cuHtml = batDau
                ? '<input type="number" inputmode="decimal" min="0" step="any" placeholder="Đầu kỳ" class="form-control form-control-sm dn-old-nhap ' + cuClass + (cuLoi ? ' is-invalid' : '') + '" value="' + escapeHtml(nhap[cuKey]) + '" aria-label="Chỉ số ' + nhanLoai + ' đầu kỳ phòng ' + tenEsc + '">'
                : '<span class="dn-old ' + cuClass + '">' + escapeHtml(dinhDangSo(T.chiSoCu(phong, nhap, loai))) + '</span>';
            var moiHtml = '<input type="number" inputmode="decimal" min="0" step="any" placeholder="Số mới" class="form-control form-control-sm ' + moiClass + (moiLoi ? ' is-invalid' : '') + '" value="' + escapeHtml(nhap[loai]) + '" aria-label="Chỉ số ' + nhanLoai + ' mới phòng ' + tenEsc + '">';

            capHtml = batDau
                ? '<div class="dn-cap-so dn-cap-so-bat-dau">' +
                    '<div class="dn-cap-truong"><span class="dn-cap-nhan">Đầu kỳ</span>' + cuHtml + '</div>' +
                    '<span class="dn-mui-ten" aria-hidden="true">→</span>' +
                    '<div class="dn-cap-truong"><span class="dn-cap-nhan">Tháng này</span>' + moiHtml + '</div>' +
                    iconAnh +
                  '</div>'
                : '<div class="dn-cap-so">' + cuHtml + '<span class="dn-mui-ten" aria-hidden="true">→</span>' + moiHtml + iconAnh + '</div>';
        } else {
            var cuVal = locked && !phong.isDaChot ? phong[isDien ? 'chiSoDienCu' : 'chiSoNuocCu'] : T.chiSoCu(phong, nhap, loai);
            var moiVal = nhap[loai] !== '' ? T.docSo(nhap[loai]) : null;
            capHtml = '<div class="dn-cap-so">' +
                '<span class="dn-old ' + cuClass + '">' + escapeHtml(dinhDangSo(cuVal)) + '</span>' +
                '<span class="dn-mui-ten" aria-hidden="true">→</span>' +
                '<span class="dn-so-moi-chot">' + (moiVal !== null && !Number.isNaN(moiVal) ? escapeHtml(dinhDangSo(moiVal)) : '—') + '</span>' +
                iconAnh + '</div>';
        }

        var md = chuMucDung(phong, nhap, loai);
        var cb = tinhCanhBaoHtml(phong, nhap, loai);
        // Cảnh báo đỏ đã giải thích rõ lỗi giảm số: ẩn dòng "Mới phải ≥ cũ" để khỏi lặp.
        var anMucDung = cb.show && cb.lop !== 'text-warning' && cb.lop !== 'text-secondary' && kt === 'nho-hon-cu';

        return capHtml +
            '<div class="dn-so-phu' + (anMucDung ? ' d-none' : '') + '">' + htmlSoPhu(phong, nhap, loai, locked, md, kt) + '</div>' +
            '<div class="dn-anomaly dn-anomaly-' + loai + ' ' + (cb.lop || '') + (cb.show ? '' : ' d-none') + '">' + (cb.show ? escapeHtml(cb.text) : '') + '</div>' +
            '<div class="dn-goi-y-wrap dn-goi-y-' + loai + (cb.goiY !== null ? '' : ' d-none') + '">' + htmlNutGoiY(loai, cb.goiY) + '</div>';
    }

    function taoNoiDungDong(phong) {
        var nhap = Kho.layNhap(phong.phongTroId) || T.nhapMacDinh(phong);
        var tenEsc = escapeHtml(phong.tenPhong);
        var batDau = Boolean(phong.coTheBatDauTheoDoi && nhap.batDau);
        var batDauHtml = phong.coTheBatDauTheoDoi
            ? '<label class="form-check dn-bat-dau mb-0' + (batDau ? ' is-active' : '') + '" title="Phòng chưa có kỳ điện nước nào trong hệ thống: nhập chỉ số đọc trên đồng hồ đầu kỳ">' +
                '<input type="checkbox" class="form-check-input dn-bat-dau-input"' + (batDau ? ' checked' : '') + '>' +
                '<span class="form-check-label">' + (batDau ? 'Đang nhập số đầu kỳ' : 'Nhập số đầu kỳ để bắt đầu') + '</span>' +
              '</label>'
            : '';

        return '<td class="dn-o-phong">' +
                '<span class="dn-ten-phong">' + tenEsc + '</span>' +
                '<div class="dn-nguoi-thue">' + escapeHtml(phong.tenNguoiDaiDien || '') + '</div>' +
                batDauHtml +
            '</td>' +
            '<td data-label="Điện" class="diennuoc-input-td dn-o-dien">' + htmlOCapSo(phong, nhap, 'dien') + '</td>' +
            '<td data-label="Nước" class="diennuoc-input-td dn-o-nuoc">' + htmlOCapSo(phong, nhap, 'nuoc') + '</td>' +
            '<td data-label="Trạng thái" class="dn-o-trang-thai">' +
                '<div class="dn-tt-dau">' + htmlBadgeTrangThai(phong, nhap) + '</div>' +
                '<div class="dn-hanh-dong">' + htmlHanhDong(phong, nhap) + '</div>' +
            '</td>';
    }

    function timDong(id) {
        return $('#tbodyDienNuoc tr[data-phong-tro-id="' + Number(id) + '"]');
    }

    function veDong(id) {
        var phong = Kho.layPhong(id);
        var $tr = timDong(id);
        if (!phong || $tr.length === 0) return;
        var nhap = Kho.layNhap(id) || T.nhapMacDinh(phong);
        $tr.toggleClass('row-locked', T.biKhoa(phong, nhap));
        $tr.html(taoNoiDungDong(phong));
    }

    function capNhatMotDong(id) {
        var phong = Kho.layPhong(id);
        var $tr = timDong(id);
        if (!phong || $tr.length === 0) return;
        var nhap = Kho.layNhap(id) || T.nhapMacDinh(phong);
        var locked = T.biKhoa(phong, nhap);
        $tr.toggleClass('row-locked', locked);

        ['dien', 'nuoc'].forEach(function (loai) {
            var $td = $tr.find(loai === 'dien' ? '.dn-o-dien' : '.dn-o-nuoc');
            var $moi = $td.find(loai === 'dien' ? '.in-dien-moi' : '.in-nuoc-moi');
            var $cu = $td.find(loai === 'dien' ? '.in-dien-cu' : '.in-nuoc-cu');
            var kt = T.kiemSo(phong, nhap, loai);
            var cb = tinhCanhBaoHtml(phong, nhap, loai);
            var md = chuMucDung(phong, nhap, loai);
            var anMucDung = cb.show && cb.lop !== 'text-warning' && cb.lop !== 'text-secondary' && kt === 'nho-hon-cu';

            if ($moi.length) {
                $moi.toggleClass('is-invalid', kt === 'sai' || kt === 'nho-hon-cu');
            }
            if ($cu.is('input')) {
                $cu.toggleClass('is-invalid', Boolean(nhap.batDau && kt === 'thieu-dau-ky'));
            }

            var $icon = $td.find('.dn-icon-anh');
            var hienIcon = laTuAnhDaXacNhan(phong, nhap, loai);
            if (hienIcon && $icon.length === 0) {
                $td.find('.dn-cap-so').append('<i class="ti ti-camera dn-icon-anh" title="Số từ ảnh đã xác nhận" aria-label="Số từ ảnh đã xác nhận"></i>');
            } else if (!hienIcon && $icon.length > 0) {
                $icon.remove();
            }

            var $phu = $td.find('.dn-so-phu');
            $phu.toggleClass('d-none', anMucDung).html(htmlSoPhu(phong, nhap, loai, locked, md, kt));

            var $box = $td.find('.dn-anomaly-' + loai);
            $box.toggleClass('d-none', !cb.show)
                .removeClass('text-secondary text-warning text-danger')
                .addClass(cb.lop || '')
                .text(cb.show ? cb.text : '');

            var $goiY = $td.find('.dn-goi-y-' + loai);
            $goiY.html(htmlNutGoiY(loai, cb.goiY)).toggleClass('d-none', cb.goiY === null);
        });

        $tr.find('.dn-tt-dau').html(htmlBadgeTrangThai(phong, nhap));
        $tr.find('.dn-hanh-dong').html(htmlHanhDong(phong, nhap));
    }

    function veBang() {
        var ds = Kho.dsPhong();
        var $tbody = $('#tbodyDienNuoc');
        if (ds.length === 0) {
            $tbody.html('<tr><td colspan="4" class="text-center text-secondary py-5">Chi nhánh này chưa có phòng đang thuê.</td></tr>');
            return;
        }
        var html = ds.map(function (p) {
            var nhap = Kho.layNhap(p.phongTroId) || T.nhapMacDinh(p);
            return '<tr data-phong-tro-id="' + p.phongTroId + '"' + (T.biKhoa(p, nhap) ? ' class="row-locked"' : '') + '>' +
                taoNoiDungDong(p) + '</tr>';
        }).join('');
        $tbody.html(html);
    }

    function capNhatTienDoVaLoc() {
        var ds = Kho.dsPhong();
        var dem = {
            'tat-ca': ds.length,
            'chua-ghi': 0,
            'cho-duyet-anh': 0,
            'cho-chot': 0,
            'bat-thuong': 0,
            'da-chot': 0,
            'da-khoa': 0
        };
        var daSuaCount = 0;

        ds.forEach(function (p) {
            var nhap = Kho.layNhap(p.phongTroId) || T.nhapMacDinh(p);
            var tt = T.trangThai(p, nhap);
            if (dem[tt] !== undefined) dem[tt]++;
            if (coCanhBaoMoTa(p.phongTroId)) dem['bat-thuong']++;
            if (T.daSua(p, nhap)) daSuaCount++;
        });

        var total = ds.length;
        var done = ds.filter(function (p) { return p.isDaChot; }).length;
        $('#dnSummaryText').text('Đã chốt ' + done + '/' + total + ' phòng');
        $('#dnSummaryBar').css('width', (total ? Math.round(done * 100 / total) : 0) + '%');
        $('#dnSummary').toggleClass('d-none', total === 0);

        $('#dnLoc .dn-loc-btn').each(function () {
            var $btn = $(this);
            var key = $btn.data('loc');
            var count = dem[key] || 0;
            $btn.find('.dn-loc-dem').text(String(count));
            var dangChon = key === boLocHienTai;
            $btn.toggleClass('active', dangChon).attr('aria-pressed', dangChon ? 'true' : 'false');
            $btn.toggleClass('d-none', key !== 'tat-ca' && !dangChon && count === 0);
        });

        capNhatThanhDay(dem['cho-chot'], daSuaCount);
        capNhatNutCheDo(ds);
        capNhatHuongDanKy(ds, dem, done);
    }

    // Dải dẫn dắt ngắn ngay đầu thẻ: chỉ rõ bước tiếp theo theo tình hình kỳ hiện tại.
    function capNhatHuongDanKy(ds, dem, done) {
        var $hd = $('#dnHuongDanKy');
        if (!ds || ds.length === 0) {
            $hd.addClass('d-none').empty();
            return;
        }
        var soAnhCho = T.hangDoiAnh(ds, Kho.layNhap).length;
        var soDauKy = ds.filter(function (p) {
            return p.coTheBatDauTheoDoi && T.biKhoa(p, Kho.layNhap(p.phongTroId));
        }).length;
        var html = '';

        if (soAnhCho > 0) {
            html = '<span class="dn-hd-text"><i class="ti ti-photo-check text-warning me-1" aria-hidden="true"></i>Có <strong>' + soAnhCho + '</strong> ảnh chờ xem trước khi chốt.</span>' +
                '<button type="button" class="btn btn-sm btn-outline-warning dn-hd-nut" data-hanh-dong="duyet-anh">Duyệt ảnh ngay</button>';
        } else if (dem['cho-chot'] > 0) {
            html = '<span class="dn-hd-text"><i class="ti ti-lock-check text-primary me-1" aria-hidden="true"></i><strong>' + dem['cho-chot'] + '</strong> phòng đã đủ số, sẵn sàng chốt.</span>' +
                '<button type="button" class="btn btn-sm btn-primary dn-hd-nut" data-hanh-dong="chot-nhom">Chốt ' + dem['cho-chot'] + ' phòng</button>';
        } else if (dem['chua-ghi'] > 0) {
            html = '<span class="dn-hd-text"><i class="ti ti-pencil me-1" aria-hidden="true"></i>Còn <strong>' + dem['chua-ghi'] + '</strong> phòng chưa ghi số. <span class="dn-hd-phu">Gõ thẳng vào bảng (Enter để xuống phòng sau) hoặc:</span></span>' +
                '<button type="button" class="btn btn-sm btn-outline-primary dn-hd-nut" data-hanh-dong="di-ghi">Đi ghi từng phòng</button>';
        } else if (soDauKy > 0) {
            html = '<span class="dn-hd-text"><i class="ti ti-info-circle text-primary me-1" aria-hidden="true"></i>Có <strong>' + soDauKy + '</strong> phòng chưa có lịch sử. Bấm <strong>Nhập số đầu kỳ để bắt đầu</strong> trên dòng phòng đó.</span>';
        } else if (done === ds.length) {
            html = '<span class="dn-hd-text text-success"><i class="ti ti-circle-check me-1" aria-hidden="true"></i>Đã chốt đủ ' + done + '/' + ds.length + ' phòng của kỳ này.</span>';
        }
        $hd.html(html).toggleClass('d-none', html === '');
    }

    // Nút mở Đi ghi số và Duyệt ảnh; ds rỗng thì ẩn cả hai.
    function capNhatNutCheDo(ds) {
        var soAnhCho = T.hangDoiAnh(ds, Kho.layNhap).length;
        $('#btnDiGhi').toggleClass('d-none', !ds.some(T.ghiDuoc));
        $('#btnDuyetAnh').toggleClass('d-none', soAnhCho === 0);
        $('#btnDuyetAnhChu').text('Duyệt ảnh (' + soAnhCho + ')');
    }

    function capNhatThanhDay(choChotCount, daSuaCount) {
        var $bar = $('#stickyActionBar');
        var hien = Kho.dsPhong().length > 0 && (choChotCount > 0 || daSuaCount > 0);
        $bar.toggleClass('show-bar', hien);
        if (!hien) return;

        $('#dnBarTitle').text(choChotCount + ' phòng chờ chốt');
        $('#dnBarHint').text(Kho.luuDuoc() ? 'đã lưu nháp trên máy này' : '');
        $('#dnBarSaveLabel').text('Chốt ' + choChotCount + ' phòng');
        $('#btnChotTatCa').prop('disabled', choChotCount === 0 || Kho.dangChot());
        $('#btnBoThayDoi').toggleClass('d-none', daSuaCount === 0).prop('disabled', Kho.dangChot());
    }

    function apDungLoc() {
        var q = tuKhoa.trim().toLowerCase();
        var coHien = 0;

        Kho.dsPhong().forEach(function (p) {
            var nhap = Kho.layNhap(p.phongTroId) || T.nhapMacDinh(p);
            var tt = T.trangThai(p, nhap);
            var khopLoc = boLocHienTai === 'tat-ca' ||
                (boLocHienTai === 'bat-thuong' ? coCanhBaoMoTa(p.phongTroId) : tt === boLocHienTai);
            var khopTim = !q ||
                String(p.tenPhong || '').toLowerCase().indexOf(q) !== -1 ||
                String(p.tenNguoiDaiDien || '').toLowerCase().indexOf(q) !== -1;
            var hien = khopLoc && khopTim;
            timDong(p.phongTroId).toggleClass('d-none', !hien);
            if (hien) coHien++;
        });

        $('#tbodyDienNuoc .dn-khong-khop').remove();
        if (Kho.dsPhong().length > 0 && coHien === 0) {
            $('#tbodyDienNuoc').append('<tr class="dn-khong-khop"><td colspan="4" class="text-center text-secondary py-4">Không có phòng nào khớp bộ lọc hiện tại.</td></tr>');
        }
    }

    function capNhatThongBaoNhap() {
        var parts = [];
        if (thongBaoKhoiPhuc > 0) {
            parts.push('<div>Đã khôi phục số đang ghi dở của ' + thongBaoKhoiPhuc + ' phòng.</div>');
        }
        if (thongBaoBoQua.length > 0) {
            parts.push('<div class="dn-nhap-bo">Số trên hệ thống đã thay đổi nên bỏ số ghi dở của: ' +
                escapeHtml(thongBaoBoQua.join(', ')) + '.</div>');
        }
        var $box = $('#dnThongBaoNhap');
        $box.html(parts.join('')).toggleClass('d-none', parts.length === 0);
    }

    function cuonKhoiThanhDay($tr) {
        if (!$tr || $tr.length === 0) return;
        var rect = $tr[0].getBoundingClientRect();
        var viewBottom = window.innerHeight || document.documentElement.clientHeight;
        var bar = document.getElementById('stickyActionBar');
        if (bar && bar.classList.contains('show-bar')) {
            var barBottom = parseFloat(window.getComputedStyle(bar).bottom) || 0;
            var barTop = viewBottom - bar.offsetHeight - barBottom;
            if (barTop > 0 && barTop < viewBottom) {
                viewBottom = barTop;
            }
        } else {
            var nav = document.querySelector('.ts-bottom-nav');
            if (nav) {
                var navRect = nav.getBoundingClientRect();
                if (navRect.height > 0 && navRect.top > 0 && navRect.top < viewBottom) {
                    viewBottom = navRect.top;
                }
            }
        }
        var margin = 12;
        if (rect.bottom + margin > viewBottom) {
            window.scrollBy({ top: rect.bottom + margin - viewBottom, behavior: 'instant' });
        } else if (rect.top < margin) {
            window.scrollBy({ top: rect.top - margin, behavior: 'instant' });
        }
    }

    function focusO($el) {
        if (!$el || $el.length === 0) return;
        // Trang đặt scroll-behavior: smooth: để focus() tự cuộn thì nó tranh với lệnh cuộn bên dưới, ô đang gõ vẫn bị che.
        $el[0].focus({ preventScroll: true });
        $el[0].select();
        cuonKhoiThanhDay($el.closest('tr'));
    }

    function chonPhong(id) {
        var $tr = timDong(id);
        if ($tr.length > 0 && $tr.hasClass('d-none')) {
            boLocHienTai = 'tat-ca';
            tuKhoa = '';
            $('#dnTim').val('');
            capNhatTienDoVaLoc();
            apDungLoc();
            $tr = timDong(id);
        }
        if (window.TroFocus) {
            window.TroFocus.row($tr[0] || null, null);
        }
    }

    function taiDanhSach() {
        var chiNhanhId = $('#filterChiNhanh').val();
        var thang = parseInt($('#filterThang').val(), 10);
        var nam = parseInt($('#filterNam').val(), 10);

        capNhatNutCheDo([]);
        if (!chiNhanhId) {
            $('#emptyState').removeClass('d-none');
            $('#tableContainer').addClass('d-none');
            $('#dnToolbar').addClass('d-none');
            $('#dnSummary').addClass('d-none');
            $('#dnHuongDanKy').addClass('d-none').empty();
            $('#dnThongBaoNhap').addClass('d-none').empty();
            $('#stickyActionBar').removeClass('show-bar');
            return;
        }

        if (isNaN(thang) || thang < 1 || thang > 12 || isNaN(nam) || nam < 2000) {
            showError('Kỳ ghi số không hợp lệ.');
            return;
        }

        $('#emptyState').addClass('d-none');
        $('#tableContainer').removeClass('d-none');
        $('#dnToolbar').removeClass('d-none');
        $('#tbodyDienNuoc').html('<tr><td colspan="4" class="text-center text-secondary py-5"><span class="spinner-border spinner-border-sm me-2" role="status"></span>Đang tải danh sách phòng</td></tr>');
        $('#stickyActionBar').removeClass('show-bar');

        Kho.taiDanhSach(chiNhanhId, thang, nam).then(function (kq) {
            if (kq === null || !$('#filterChiNhanh').val()) return;
            dangSuaPhong = Object.create(null);
            thongBaoKhoiPhuc = kq.khoiPhuc || 0;
            thongBaoBoQua = kq.boQua || [];
            veBang();
            capNhatThongBaoNhap();
            capNhatTienDoVaLoc();
            apDungLoc();

            // Khôi phục từ nháp thì kiểm tra bất thường lại cho các phòng có số đang gõ dở.
            Kho.dsPhong().forEach(function (p) {
                var nhap = Kho.layNhap(p.phongTroId);
                if (!nhap || T.biKhoa(p, nhap) || nhap.batDau || !T.daSua(p, nhap)) return;
                if (nhap.dien !== '') Kho.kiemBatThuong(p.phongTroId, 'dien');
                if (nhap.nuoc !== '') Kho.kiemBatThuong(p.phongTroId, 'nuoc');
            });

            if (focusPhongTroId) {
                var pid = focusPhongTroId;
                focusPhongTroId = null;
                setTimeout(function () { chonPhong(pid); }, 80);
            }
        }).catch(function (err) {
            showError((err && err.message) || 'Có lỗi xảy ra khi tải dữ liệu.');
            $('#tableContainer').addClass('d-none');
            $('#dnToolbar').addClass('d-none');
            $('#dnSummary').addClass('d-none');
            $('#dnHuongDanKy').addClass('d-none').empty();
            $('#emptyState').removeClass('d-none');
        });
    }

    function doiKy(delta) {
        var thang = parseInt($('#filterThang').val(), 10) || 1;
        var nam = parseInt($('#filterNam').val(), 10) || 2000;
        thang += delta;
        if (thang < 1) {
            thang = 12;
            nam -= 1;
        } else if (thang > 12) {
            thang = 1;
            nam += 1;
        }
        if (nam < 2000) return;
        $('#filterThang').val(String(thang));
        $('#filterNam').val(String(nam));
        taiDanhSach();
    }

    function datDangChot(busy) {
        $('#btnChotTatCa, .btn-chot-phong, #btnBoThayDoi').prop('disabled', busy);
        $('#btnChotTatCa').toggleClass('btn-loading', busy);
    }

    function kiemPhongThieuSo(phong) {
        var nhap = Kho.layNhap(phong.phongTroId) || T.nhapMacDinh(phong);
        var dsLoai = ['dien', 'nuoc'];
        for (var i = 0; i < dsLoai.length; i++) {
            var loai = dsLoai[i];
            var kt = T.kiemSo(phong, nhap, loai);
            if (kt === 'hop-le') continue;
            var nhan = loai === 'dien' ? 'điện' : 'nước';
            var msg;
            var selector;
            if (kt === 'thieu-dau-ky') {
                msg = 'Phòng ' + phong.tenPhong + ': thiếu chỉ số đầu kỳ ' + nhan + '.';
                selector = loai === 'dien' ? '.in-dien-cu' : '.in-nuoc-cu';
            } else if (kt === 'trong') {
                msg = 'Phòng ' + phong.tenPhong + ': thiếu số ' + nhan + '.';
                selector = loai === 'dien' ? '.in-dien-moi' : '.in-nuoc-moi';
            } else if (kt === 'sai') {
                msg = 'Phòng ' + phong.tenPhong + ': chỉ số ' + nhan + ' không hợp lệ.';
                selector = loai === 'dien' ? '.in-dien-moi' : '.in-nuoc-moi';
            } else {
                msg = 'Phòng ' + phong.tenPhong + ': chỉ số ' + nhan + ' mới nhỏ hơn chỉ số cũ.';
                selector = loai === 'dien' ? '.in-dien-moi' : '.in-nuoc-moi';
            }
            return { message: msg, selector: selector };
        }
        return null;
    }

    function canLyDoNhapTay(phong, nhap) {
        return !laTuAnhDaXacNhan(phong, nhap, 'dien') || !laTuAnhDaXacNhan(phong, nhap, 'nuoc');
    }

    function moHopXacNhanChot(dsId) {
        if (!dsId || dsId.length === 0 || Kho.dangChot()) return;
        hoiNhamKy(dsId).then(function (kq) {
            if (kq === 'chot') hienHopXacNhanChot(dsId);
        });
    }

    function hienHopXacNhanChot(dsId) {

        var items = dsId.map(function (id) {
            var p = Kho.layPhong(id);
            var n = Kho.layNhap(id);
            return p && n ? { phong: p, nhap: n } : null;
        }).filter(Boolean);

        if (items.length === 0) return;

        var loc = Kho.boLoc();
        var nhieu = items.length >= 2;
        var title = nhieu ? ('Chốt ' + items.length + ' phòng?') : ('Chốt phòng ' + escapeHtml(items[0].phong.tenPhong) + '?');
        var confirmText = nhieu ? 'Chốt nhóm' : 'Chốt phòng';

        var danhSachHtml = '';
        if (nhieu) {
            danhSachHtml = '<div class="dn-ds-chot text-start mb-3">';
            items.forEach(function (it) {
                var dCu = T.chiSoCu(it.phong, it.nhap, 'dien');
                var dMoi = T.docSo(it.nhap.dien);
                var nCu = T.chiSoCu(it.phong, it.nhap, 'nuoc');
                var nMoi = T.docSo(it.nhap.nuoc);
                var dDiff = Math.round((dMoi - dCu) * 1000) / 1000;
                var nDiff = Math.round((nMoi - nCu) * 1000) / 1000;
                var diffText = (dDiff === 0 ? 'Điện 0' : '+' + fmtSo.format(dDiff) + ' kWh') + ' · ' +
                    (nDiff === 0 ? 'Nước 0' : '+' + fmtSo.format(nDiff) + ' m³');
                var coChuY = dDiff === 0 || nDiff === 0 || coCanhBaoMoTa(it.phong.phongTroId);
                danhSachHtml += '<label class="form-check dn-ds-chot-muc mb-0">' +
                    '<input type="checkbox" class="form-check-input dn-chon-chot" value="' + it.phong.phongTroId + '" checked>' +
                    '<span class="form-check-label dn-ds-chot-noi-dung">' +
                        '<span class="dn-ds-chot-dong1"><strong>' + escapeHtml(it.phong.tenPhong) + '</strong>' +
                        '<span class="dn-ds-chot-delta' + (coChuY ? ' text-warning' : '') + '">' + escapeHtml(diffText) + '</span></span>' +
                        '<span class="dn-ds-chot-so">Điện ' + escapeHtml(dinhDangSo(dCu)) + ' → ' + escapeHtml(dinhDangSo(dMoi)) +
                        ' · Nước ' + escapeHtml(dinhDangSo(nCu)) + ' → ' + escapeHtml(dinhDangSo(nMoi)) + '</span>' +
                    '</span></label>';
            });
            danhSachHtml += '</div>';
        }

        var lyDoHtml =
            '<div id="swalReasonWrap" class="text-start">' +
                '<div id="swalReasonHint" class="text-secondary mb-2 small"></div>' +
                '<label class="form-label fw-bold mb-2">Ghi chú chốt số (chỉ cần khi nhập tay):</label>' +
                '<div class="d-flex flex-wrap gap-1 mb-2" id="swalReasonChips">' +
                    '<button type="button" class="btn btn-sm btn-outline-primary active chip-reason" data-val="' + escapeHtml(LY_DO_MAC_DINH) + '">Ghi trực tiếp</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="Khách thuê chưa gửi ảnh đồng hồ">Khách chưa gửi ảnh</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="Ảnh đồng hồ mờ / khó nhận diện">Ảnh mờ / khó đọc</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="Đồng hồ mới thay / điều chỉnh công tơ">Thay đồng hồ</button>' +
                    '<button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="">Khác</button>' +
                '</div>' +
                '<input type="text" id="swalReasonInput" class="form-control" placeholder="Nhập lý do điều chỉnh..." value="' + escapeHtml(LY_DO_MAC_DINH) + '" maxlength="250">' +
            '</div>';

        var bodyHtml =
            '<div id="swalStartNote" class="alert alert-info text-start small mb-3 d-none"></div>' +
            '<div id="swalAnomalyNote" class="alert alert-warning text-start small mb-3 d-none"></div>' +
            danhSachHtml +
            '<div id="swalAutoNote" class="small text-secondary mb-2 d-none"></div>' +
            lyDoHtml;

        function layMucDangTick() {
            if (!nhieu) return items;
            var chon = Object.create(null);
            $('.dn-chon-chot:checked').each(function () {
                chon[String($(this).val())] = true;
            });
            return items.filter(function (it) { return Boolean(chon[String(it.phong.phongTroId)]); });
        }

        function dongBoHopXacNhan() {
            var ticked = layMucDangTick();
            if (nhieu) {
                var titleEl = Swal.getTitle();
                var confirmEl = Swal.getConfirmButton();
                if (titleEl) {
                    titleEl.textContent = ticked.length === 0 ? 'Chưa chọn phòng nào'
                        : ticked.length === 1 ? ('Chốt phòng ' + ticked[0].phong.tenPhong + '?')
                        : ('Chốt ' + ticked.length + ' phòng?');
                }
                if (confirmEl) {
                    confirmEl.textContent = ticked.length === 0 ? 'Chọn ít nhất 1 phòng'
                        : ('Chốt ' + ticked.length + ' phòng');
                }
            }

            var startRooms = ticked.filter(function (it) { return Boolean(it.phong.coTheBatDauTheoDoi && it.nhap.batDau); });
            var $start = $('#swalStartNote');
            if (startRooms.length > 0) {
                $start.removeClass('d-none').text(cauBatDau(startRooms.map(function (it) { return it.phong.tenPhong; })));
            } else {
                $start.addClass('d-none').text('');
            }

            var noteRooms = ticked.filter(function (it) {
                var d0 = T.docSo(it.nhap.dien) === T.chiSoCu(it.phong, it.nhap, 'dien');
                var n0 = T.docSo(it.nhap.nuoc) === T.chiSoCu(it.phong, it.nhap, 'nuoc');
                return d0 || n0 || coCanhBaoMoTa(it.phong.phongTroId);
            });
            var $anNote = $('#swalAnomalyNote');
            if (noteRooms.length > 0) {
                $anNote.removeClass('d-none').text('Lưu ý kiểm tra lại: ' + noteRooms.map(function (it) { return it.phong.tenPhong; }).join(', ') + ' (bằng số cũ hoặc bất thường).');
            } else {
                $anNote.addClass('d-none').text('');
            }

            var manualRooms = ticked.filter(function (it) { return canLyDoNhapTay(it.phong, it.nhap); });
            var hasManual = manualRooms.length > 0;
            $('#swalReasonWrap').toggleClass('d-none', !hasManual);

            if (hasManual) {
                var hintText = ticked.length === 1
                    ? ('Phòng ' + ticked[0].phong.tenPhong + ' có chỉ số nhập tay. Xác nhận ghi chú trước khi chốt:')
                    : (manualRooms.length + '/' + ticked.length + ' phòng nhập tay (' +
                        manualRooms.map(function (it) { return it.phong.tenPhong; }).join(', ') + '). Xác nhận ghi chú:');
                $('#swalReasonHint').text(hintText);
                $('#swalAutoNote').addClass('d-none').text('');
            } else if (ticked.length > 0) {
                var autoText = ticked.length === 1
                    ? ('Chốt chỉ số điện và nước tháng ' + loc.thang + '/' + loc.nam + ' của phòng ' + ticked[0].phong.tenPhong + '.')
                    : ('Chốt chỉ số tháng ' + loc.thang + '/' + loc.nam + ' cho: ' + ticked.map(function (it) { return it.phong.tenPhong; }).join(', ') + '. Nếu một phòng không hợp lệ, cả nhóm sẽ không được chốt.');
                $('#swalAutoNote').removeClass('d-none').text(autoText);
            } else {
                $('#swalAutoNote').addClass('d-none').text('');
            }
        }

        Swal.fire({
            icon: 'question',
            title: title,
            html: bodyHtml,
            showCancelButton: true,
            confirmButtonText: confirmText,
            cancelButtonText: 'Xem lại',
            focusConfirm: false,
            didOpen: function () {
                var $chips = $('#swalReasonChips .chip-reason');
                var $input = $('#swalReasonInput');

                $chips.on('click', function () {
                    $chips.removeClass('btn-outline-primary active').addClass('btn-outline-secondary');
                    $(this).removeClass('btn-outline-secondary').addClass('btn-outline-primary active');
                    var val = String($(this).data('val'));
                    $input.val(val);
                    if (!val) $input.focus().select();
                });

                $input.on('input', function () {
                    var currentVal = $input.val();
                    var matched = false;
                    $chips.each(function () {
                        if (String($(this).data('val')) === currentVal) {
                            $chips.removeClass('btn-outline-primary active').addClass('btn-outline-secondary');
                            $(this).removeClass('btn-outline-secondary').addClass('btn-outline-primary active');
                            matched = true;
                            return false;
                        }
                    });
                    if (!matched) {
                        $chips.removeClass('btn-outline-primary active').addClass('btn-outline-secondary');
                        $chips.filter('[data-val=""]').removeClass('btn-outline-secondary').addClass('btn-outline-primary active');
                    }
                });

                $('.dn-chon-chot').on('change', dongBoHopXacNhan);
                dongBoHopXacNhan();
            },
            preConfirm: function () {
                var ticked = layMucDangTick();
                if (ticked.length === 0) {
                    Swal.showValidationMessage('Chọn ít nhất một phòng.');
                    return false;
                }
                var hasManual = ticked.some(function (it) { return canLyDoNhapTay(it.phong, it.nhap); });
                var reason = '';
                if (hasManual) {
                    reason = String($('#swalReasonInput').val() || '').trim();
                    if (!reason) {
                        Swal.showValidationMessage('Vui lòng nhập lý do nhập tay cho chỉ số.');
                        return false;
                    }
                }
                return {
                    ids: ticked.map(function (it) { return it.phong.phongTroId; }),
                    reason: reason || LY_DO_MAC_DINH
                };
            }
        }).then(function (result) {
            if (!result.isConfirmed || !result.value) return;
            datDangChot(true);
            Kho.chot(result.value.ids, result.value.reason)
                .then(function (res) {
                    result.value.ids.forEach(function (id) {
                        delete dangSuaPhong[id];
                        veDong(id);
                    });
                    thongBaoKhoiPhuc = 0;
                    thongBaoBoQua = [];
                    capNhatThongBaoNhap();
                    showSuccess((res && res.message) || 'Lưu chỉ số điện nước thành công!');
                })
                .catch(function (err) {
                    if (err && err.dangBan) return;
                    showError((err && err.message) || 'Có lỗi xảy ra khi chốt chỉ số.');
                })
                .then(function () {
                    if (!Kho.dangChot()) {
                        datDangChot(false);
                    }
                    capNhatTienDoVaLoc();
                });
        });
    }

    function ganSuKien() {
        $('#filterChiNhanh').on('change', function () {
            luuChiNhanhNho($(this).val());
            taiDanhSach();
        });
        $('#filterThang, #filterNam').on('change', taiDanhSach);
        $('#btnKyTruoc').on('click', function () { doiKy(-1); });
        $('#btnKySau').on('click', function () { doiKy(1); });

        $('#dnLoc').on('click', '.dn-loc-btn', function () {
            boLocHienTai = String($(this).data('loc'));
            capNhatTienDoVaLoc();
            apDungLoc();
        });

        $('#dnTim').on('input', function () {
            tuKhoa = String($(this).val() || '');
            apDungLoc();
        });

        $('#dnHuongDanKy').on('click', '.dn-hd-nut', function () {
            var hd = $(this).data('hanh-dong');
            if (hd === 'duyet-anh') window.DienNuocDuyetAnh.mo();
            else if (hd === 'di-ghi') window.DienNuocDiGhi.mo();
            else if (hd === 'chot-nhom') $('#btnChotTatCa').trigger('click');
        });

        // Chặn lăn chuột vô tình đổi số trên ô đang chọn.
        $('#tbodyDienNuoc').on('wheel', 'input[type="number"]', function (e) {
            if (document.activeElement === this) e.preventDefault();
        });

        $('#tbodyDienNuoc').on('click', '.dn-dung-so-cu', function () {
            var $btn = $(this);
            var $tr = $btn.closest('tr');
            var id = Number($tr.data('phong-tro-id'));
            var loai = String($btn.data('loai'));
            var p = Kho.layPhong(id);
            var nhap = Kho.layNhap(id);
            if (!p || !nhap) return;
            var val = String(T.chiSoCu(p, nhap, loai));
            var doi = {};
            doi[loai] = val;
            $tr.find(loai === 'dien' ? '.in-dien-moi' : '.in-nuoc-moi').val(val);
            Kho.suaNhap(id, doi);
            Kho.kiemBatThuong(id, loai);
        });

        $('#tbodyDienNuoc').on('click', '.dn-ap-dung-goi-y', function () {
            var $btn = $(this);
            var $tr = $btn.closest('tr');
            var id = Number($tr.data('phong-tro-id'));
            var loai = String($btn.data('loai'));
            var val = String($btn.data('val'));
            var doi = {};
            doi[loai] = val;
            var $o = $tr.find(loai === 'dien' ? '.in-dien-moi' : '.in-nuoc-moi');
            $o.val(val);
            Kho.suaNhap(id, doi);
            Kho.kiemBatThuong(id, loai);
            focusO($o);
        });

        $('#tbodyDienNuoc').on('input', '.in-dien-moi, .in-nuoc-moi', function () {
            var $input = $(this);
            var id = Number($input.closest('tr').data('phong-tro-id'));
            var loai = $input.hasClass('in-dien-moi') ? 'dien' : 'nuoc';
            var raw = this.validity && this.validity.badInput ? 'x' : String($input.val());
            var doi = {};
            doi[loai] = raw;
            Kho.suaNhap(id, doi);
            Kho.kiemBatThuong(id, loai);
        });

        $('#tbodyDienNuoc').on('input', '.dn-old-nhap', function () {
            var $input = $(this);
            var id = Number($input.closest('tr').data('phong-tro-id'));
            var isDien = $input.hasClass('in-dien-cu');
            var raw = this.validity && this.validity.badInput ? 'x' : String($input.val());
            var doi = {};
            doi[isDien ? 'dienCu' : 'nuocCu'] = raw;
            Kho.suaNhap(id, doi);
        });

        $('#tbodyDienNuoc').on('change', '.dn-bat-dau-input', function () {
            var $tr = $(this).closest('tr');
            var id = Number($tr.data('phong-tro-id'));
            var p = Kho.layPhong(id);
            if (!p) return;
            var checked = this.checked;
            Kho.suaNhap(id, {
                batDau: checked,
                dienCu: String(p.chiSoDienCu),
                nuocCu: String(p.chiSoNuocCu)
            });
            veDong(id);
            Kho.kiemBatThuong(id, 'dien');
            Kho.kiemBatThuong(id, 'nuoc');
            if (checked) {
                focusO($tr.find('.in-dien-cu'));
            }
        });

        $('#tbodyDienNuoc').on('keydown', '.in-dien-moi, .in-nuoc-moi, .dn-old-nhap', function (e) {
            var key = e.key;
            if (key !== 'Enter' && key !== 'ArrowDown' && key !== 'ArrowUp' && key !== 'ArrowRight' && key !== 'ArrowLeft') return;

            var $cur = $(this);
            var $tr = $cur.closest('tr');
            var isDienMoi = $cur.hasClass('in-dien-moi');
            var isNuocMoi = $cur.hasClass('in-nuoc-moi');
            var isDienCu = $cur.hasClass('in-dien-cu');
            var isNuocCu = $cur.hasClass('in-nuoc-cu');

            function focusNextRow(dir, selector) {
                var rows = dir > 0 ? $tr.nextAll('tr:not(.d-none)') : $tr.prevAll('tr:not(.d-none)');
                for (var i = 0; i < rows.length; i++) {
                    var $target = $(rows[i]).find(selector + ':not(:disabled)').first();
                    if ($target.length > 0) {
                        focusO($target);
                        return true;
                    }
                }
                return false;
            }

            if (key === 'Enter') {
                e.preventDefault();
                if (isDienCu) {
                    var $dMoi = $tr.find('.in-dien-moi:not(:disabled)');
                    if ($dMoi.length) focusO($dMoi);
                } else if (isNuocCu) {
                    var $nMoi = $tr.find('.in-nuoc-moi:not(:disabled)');
                    if ($nMoi.length) focusO($nMoi);
                } else if (isDienMoi) {
                    var $nuoc = $tr.find('.in-nuoc-moi:not(:disabled)');
                    if ($nuoc.length) focusO($nuoc);
                    else focusNextRow(1, '.in-dien-moi');
                } else if (isNuocMoi) {
                    focusNextRow(1, '.in-dien-moi');
                }
            } else if (key === 'ArrowDown' || key === 'ArrowUp') {
                e.preventDefault();
                var colSelector = isDienMoi ? '.in-dien-moi' : isNuocMoi ? '.in-nuoc-moi' : isDienCu ? '.in-dien-cu' : '.in-nuoc-cu';
                focusNextRow(key === 'ArrowDown' ? 1 : -1, colSelector);
            } else if (key === 'ArrowRight' && isDienMoi) {
                e.preventDefault();
                var $right = $tr.find('.in-nuoc-moi:not(:disabled)');
                if ($right.length) focusO($right);
            } else if (key === 'ArrowLeft' && isNuocMoi) {
                e.preventDefault();
                var $left = $tr.find('.in-dien-moi:not(:disabled)');
                if ($left.length) focusO($left);
            }
        });

        $('#tbodyDienNuoc').on('click', '.btn-sua-so', function () {
            var id = Number($(this).data('phong-tro-id'));
            dangSuaPhong[id] = true;
            veDong(id);
            capNhatTienDoVaLoc();
            focusO(timDong(id).find('.in-dien-moi'));
        });

        $('#tbodyDienNuoc').on('click', '.btn-huy-sua', function () {
            // Đang gửi chốt thì không xóa nháp, giống nút "Bỏ thay đổi".
            if (Kho.dangChot()) return;
            var id = Number($(this).data('phong-tro-id'));
            delete dangSuaPhong[id];
            // Bỏ số vừa gõ để dòng trở về đúng số đã chốt, giống chế độ đi ghi số.
            Kho.boNhap([id]);
            veDong(id);
            capNhatTienDoVaLoc();
        });

        $('#tbodyDienNuoc').on('click', '.btn-chot-phong', function () {
            var id = Number($(this).closest('tr').data('phong-tro-id'));
            var p = Kho.layPhong(id);
            if (!p) return;
            var thieu = kiemPhongThieuSo(p);
            if (thieu) {
                chonPhong(id);
                Swal.fire({
                    icon: 'warning',
                    title: 'Thông báo',
                    text: thieu.message,
                    confirmButtonColor: window.getComputedStyle(document.documentElement).getPropertyValue('--tblr-primary').trim() || undefined,
                    returnFocus: false,
                    didClose: function () {
                        focusO(timDong(id).find(thieu.selector));
                    }
                });
                return;
            }
            moHopXacNhanChot([id]);
        });

        $('#tbodyDienNuoc').on('click', '.btn-duyet-anh-dong', function () {
            window.DienNuocDuyetAnh.mo(Number($(this).data('phong-tro-id')));
        });

        $('#tbodyDienNuoc').on('click', '.btn-anh-chi-so', function () {
            var id = Number($(this).data('phong-tro-id'));
            var p = Kho.layPhong(id);
            var loc = Kho.boLoc();
            if (window.openAnhChiSoModal) {
                window.openAnhChiSoModal(id, loc.thang, loc.nam, p ? p.tenPhong : '');
            }
        });

        $('#btnChotTatCa').on('click', function () {
            var ids = Kho.dsPhong().filter(function (p) {
                return T.trangThai(p, Kho.layNhap(p.phongTroId)) === 'cho-chot';
            }).map(function (p) { return p.phongTroId; });
            if (ids.length === 0) {
                showWarning('Chưa có phòng nào đủ số điện và nước để chốt.');
                return;
            }
            moHopXacNhanChot(ids);
        });

        $('#btnBoThayDoi').on('click', function () {
            var suaIds = Kho.dsPhong().filter(function (p) {
                return T.daSua(p, Kho.layNhap(p.phongTroId));
            }).map(function (p) { return p.phongTroId; });
            if (suaIds.length === 0) return;

            Swal.fire({
                icon: 'warning',
                title: 'Bỏ số đang ghi của ' + suaIds.length + ' phòng?',
                text: 'Các số chưa chốt đã lưu nháp trên máy này sẽ bị xóa.',
                showCancelButton: true,
                confirmButtonText: 'Đồng ý bỏ'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                dangSuaPhong = Object.create(null);
                thongBaoKhoiPhuc = 0;
                thongBaoBoQua = [];
                capNhatThongBaoNhap();
                Kho.boNhap(null);
            });
        });

        Kho.khi('nhap', function (id) {
            capNhatMotDong(id);
            capNhatTienDoVaLoc();
        });

        Kho.khi('canh-bao', function (id) {
            capNhatMotDong(id);
            capNhatTienDoVaLoc();
        });

        Kho.khi('phong', function (ids) {
            (ids || []).forEach(function (id) {
                veDong(id);
            });
            capNhatTienDoVaLoc();
        });
    }

    window.DienNuocBang = {
        veDong: veDong,
        capNhatDong: capNhatMotDong,
        chonPhong: chonPhong,
        // Phòng vừa chốt lại ở chế độ khác: đóng ô nhập đang mở trên dòng của nó.
        xongSua: function (id) {
            delete dangSuaPhong[id];
            veDong(id);
        },
        trangThaiMeta: TRANG_THAI_META,
        dinhDangSo: dinhDangSo,
        chuMucDung: chuMucDung,
        tinhCanhBao: tinhCanhBaoHtml,
        laTuAnhDaXacNhan: laTuAnhDaXacNhan,
        cauCanhBao: cauCanhBao,
        cauBatDau: cauBatDau,
        hoiNhamKy: hoiNhamKy
    };

    $(document).ready(function () {
        Kho.khoiTao({ nguoiDungId: nguoiDungId });
        ganSuKien();

        var urlParams = new URLSearchParams(window.location.search);
        focusPhongTroId = urlParams.get('phongTroId');

        if (urlParams.has('thang')) {
            $('#filterThang').val(urlParams.get('thang'));
        }
        if (urlParams.has('nam')) {
            $('#filterNam').val(urlParams.get('nam'));
        }

        var chiNhanhQuery = urlParams.get('chiNhanhId');
        var chiNhanhNho = docChiNhanhNho();
        var options = $('#filterChiNhanh option').filter(function () { return $(this).val() !== ''; });

        if (chiNhanhQuery && coOptionChiNhanh(chiNhanhQuery)) {
            $('#filterChiNhanh').val(chiNhanhQuery);
            luuChiNhanhNho(chiNhanhQuery);
        } else if (chiNhanhNho && coOptionChiNhanh(chiNhanhNho)) {
            $('#filterChiNhanh').val(chiNhanhNho);
        } else if (options.length === 1) {
            $('#filterChiNhanh').val(options.first().val());
        }

        if ($('#filterChiNhanh').val()) {
            taiDanhSach();
        }
    });
})(window, window.jQuery);
