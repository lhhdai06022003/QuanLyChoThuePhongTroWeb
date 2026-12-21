/* Phần dùng chung của Đi ghi số và Duyệt ảnh: khung toàn màn hình có nút Quay lại, khung xác nhận số đọc từ ảnh. */
(function (window, $) {
    'use strict';

    var T = window.DienNuocTrangThai;
    var Kho = window.DienNuocKho;
    var CHO_KIEM_MS = 400;
    var LOI_KIEM = 'Không kiểm tra được chỉ số bất thường. Hệ thống vẫn kiểm lại khi lưu.';

    // Tải lại trang khi đang ở trong một chế độ: mục lịch sử cũ còn sót, bỏ đi để Quay lại không bị bấm thừa.
    if (window.history.state && window.history.state.dnCheDo) {
        window.history.back();
    }

    // Khung toàn màn hình: mở thì thêm một mục lịch sử, nên nút Quay lại của điện thoại chỉ đóng khung.
    function taoCheDo(el, ten, khiDong) {
        var dangMo = false;
        var modalTam = null;

        window.addEventListener('popstate', function () {
            if (!dangMo) return;
            dangMo = false;
            document.body.classList.remove('dn-dang-che-do');
            if (window.Swal && window.Swal.isVisible()) window.Swal.close();
            if (modalTam) {
                $(modalTam).modal('hide');
                modalTam = null;
            }
            $(el).modal('hide');
            khiDong();
        });

        return {
            mo: function () {
                if (dangMo) return;
                dangMo = true;
                document.body.classList.add('dn-dang-che-do'); // thongbao.js không bật popup khi có lớp này
                window.history.pushState({ dnCheDo: ten }, '');
                $(el).modal('show');
            },
            dong: function () {
                if (dangMo) window.history.back();
            },
            dangMo: function () { return dangMo; },
            // Nhường chỗ cho một modal khác; modal kia đóng thì hiện lại khung này.
            nhuong: function (elKhac, moKhac, khiVe) {
                modalTam = elKhac;
                $(el).modal('hide');
                $(elKhac).one('hidden.bs.modal', function () {
                    modalTam = null;
                    if (!dangMo) return;
                    $(el).modal('show');
                    khiVe();
                });
                moKhac();
            }
        };
    }

    var LY_DO_KHONG_DOC_DUOC = ['Ảnh mờ, đã nhìn rõ', 'Đã xem trực tiếp đồng hồ'];
    var LY_DO_BAT_THUONG = ['Dùng nhiều hơn thường ngày', 'Thêm người ở', 'Máy đọc đúng ảnh'];

    /*
     * Khung xác nhận số của một ảnh đồng hồ. tuyChon: { id, $nut, khiXong(muc), cheDoAnh?, nhanSo? }
     * - id: tiền tố id cho nhãn và ô nhập; $nut: nút xác nhận có sẵn bên ngoài, không có thì khung tự vẽ nút "Dùng số này".
     * muc: { phongTroId, loai, anh, soCu }
     */
    function taoKhungAnh($goc, tuyChon) {
        var nhanSo = tuyChon.nhanSo || 'Số trên đồng hồ';
        var cheDoAnh = Boolean(tuyChon.cheDoAnh);
        $goc.html(
            '<label class="form-label" for="' + tuyChon.id + 'So">' + escapeHtml(nhanSo) + '</label>' +
            '<input type="number" inputmode="decimal" min="0" step="any" placeholder="Nhập số trên đồng hồ" autocomplete="off" class="form-control dn-ka-so" id="' + tuyChon.id + 'So">' +
            '<div class="dn-ka-muc-dung"></div>' +
            '<div class="dn-ka-canh-bao d-none" role="status"></div>' +
            '<div class="dn-ka-goi-y d-none"></div>' +
            '<div class="dn-ka-chan-ghi-chu text-secondary small d-none"></div>' +
            '<div class="dn-ka-o-ghi-chu d-none">' +
                '<label class="form-label" for="' + tuyChon.id + 'GhiChu">Ghi chú <span class="dn-ka-vi-sao"></span></label>' +
                '<div class="dn-ka-chip-ly-do d-flex flex-wrap gap-1 mb-2 d-none"></div>' +
                '<input type="text" class="form-control dn-ka-ghi-chu" id="' + tuyChon.id + 'GhiChu" maxlength="500" placeholder="Chọn gợi ý hoặc nhập lý do">' +
            '</div>' +
            '<div class="dn-ka-loi d-none" role="alert"></div>' +
            (tuyChon.$nut ? '' : '<button type="button" class="btn btn-primary w-100 dn-ka-nut">Dùng số này</button>'));

        var $so = $goc.find('.dn-ka-so');
        var $ghiChu = $goc.find('.dn-ka-ghi-chu');
        var $chips = $goc.find('.dn-ka-chip-ly-do');
        var $nut = tuyChon.$nut || $goc.find('.dn-ka-nut');
        var muc = null;
        var canhBao = null;
        var soDaKiem = null;
        var hen = null;
        var luot = 0;
        var dangGui = false;
        var loaiChip = '';

        function soDangGo() {
            return $so[0].validity && $so[0].validity.badInput ? NaN : T.docSo($so.val());
        }

        // Phòng và nháp tạm chỉ có số cũ của kỳ và số trong khung, để dùng lại cách tính của bảng.
        function nguCanh() {
            var phong = {};
            var nhap = { batDau: false };
            phong[muc.loai === 'dien' ? 'chiSoDienCu' : 'chiSoNuocCu'] = muc.soCu;
            nhap[muc.loai] = Number.isNaN(soDangGo()) ? 'x' : $so.val();
            return { phong: phong, nhap: nhap, kt: T.kiemSo(phong, nhap, muc.loai) };
        }

        function biChan() {
            return nguCanh().kt === 'nho-hon-cu' || Boolean(canhBao && canhBao.mucDo === 'Chan');
        }

        function viSaoGhiChu() {
            if (muc.anh.canLyDo) return '(bắt buộc vì máy không đọc được ảnh)';
            if (canhBao && canhBao.moTa && canhBao.mucDo !== 'Chan') return '(bắt buộc vì số bất thường)';
            return '';
        }

        function baoLoi(chu) {
            $goc.find('.dn-ka-loi').toggleClass('d-none', !chu).text(chu || '');
        }

        function veChipLyDo(loai) {
            if (loaiChip === loai) return;
            loaiChip = loai;
            var ds = loai === 'can-ly-do' ? LY_DO_KHONG_DOC_DUOC : loai === 'bat-thuong' ? LY_DO_BAT_THUONG : [];
            if (ds.length === 0) {
                $chips.addClass('d-none').empty();
                return;
            }
            $chips.removeClass('d-none').html(ds.map(function (c) {
                return '<button type="button" class="btn btn-sm btn-outline-secondary chip-reason dn-ka-chip" data-val="' +
                    escapeHtml(c) + '">' + escapeHtml(c) + '</button>';
            }).join(''));
        }

        function veCanhBao(kt) {
            var cau = [];
            var mau = 'text-warning';
            var goiY = null;
            if (canhBao && canhBao.moTa) {
                cau.push(window.DienNuocBang.cauCanhBao(canhBao, cheDoAnh));
                if (canhBao.mucDo !== 'Vang') mau = 'text-danger';
                if (canhBao.chiSoGoiY !== null && canhBao.chiSoGoiY !== undefined) {
                    goiY = Number(canhBao.chiSoGoiY);
                }
            } else if (kt === 'nho-hon-cu') {
                cau.push(cheDoAnh
                    ? 'Số nhỏ hơn số cũ. Nếu đã đổi đồng hồ hoặc quay vòng, bấm Mở chi tiết.'
                    : 'Số nhỏ hơn số cũ. Đổi đồng hồ hoặc quay vòng: mở ảnh đồng hồ.');
                mau = 'text-danger';
            } else {
                if (muc.anh.doTinCayThap && soDangGo() === muc.anh.giaTriAISo) {
                    cau.push('Độ tin cậy thấp, hãy xem lại số trên ảnh trước khi lưu.');
                }
                if (kt === 'hop-le' && soDangGo() === Number(muc.soCu)) {
                    cau.push('Bằng số cũ (không dùng). Kiểm tra nếu có dùng.');
                }
                if (canhBao && canhBao.loiKiem) cau.push(LOI_KIEM);
            }
            $goc.find('.dn-ka-canh-bao').attr('class', 'dn-ka-canh-bao ' + mau + (cau.length ? '' : ' d-none')).text(cau.join(' '));
            $goc.find('.dn-ka-goi-y')
                .toggleClass('d-none', goiY === null)
                .html(goiY === null ? '' : '<button type="button" class="btn btn-sm btn-outline-primary dn-ka-dung-goi-y" data-val="' +
                    escapeHtml(String(goiY)) + '">Dùng ' + escapeHtml(window.DienNuocBang.dinhDangSo(goiY)) + '</button>');
        }

        function ve() {
            if (!muc) return;
            var n = nguCanh();
            var md = window.DienNuocBang.chuMucDung(n.phong, n.nhap, muc.loai);
            $goc.find('.dn-ka-muc-dung').attr('class', 'dn-ka-muc-dung ' + md.lop)
                .text(n.kt === 'trong' || n.kt === 'nho-hon-cu' ? '' : md.text);
            veCanhBao(n.kt);

            var chan = biChan();
            $goc.find('.dn-ka-chan-ghi-chu')
                .toggleClass('d-none', !(chan && cheDoAnh))
                .text(chan && cheDoAnh ? 'Sửa số hoặc bấm Mở chi tiết để tiếp tục.' : '');

            var viSao = viSaoGhiChu();
            $goc.find('.dn-ka-o-ghi-chu').toggleClass('d-none', !viSao);
            $goc.find('.dn-ka-vi-sao').text(viSao);
            veChipLyDo(muc.anh.canLyDo ? 'can-ly-do' : (viSao ? 'bat-thuong' : ''));

            $so.prop('disabled', dangGui).toggleClass('is-invalid', n.kt === 'sai' || n.kt === 'nho-hon-cu');
            $ghiChu.prop('disabled', dangGui);
            $nut.prop('disabled', dangGui || chan).toggleClass('btn-loading', dangGui);
        }

        function kiem() {
            clearTimeout(hen);
            var so = soDangGo();
            if (!muc || so === null || Number.isNaN(so) || so === soDaKiem) return Promise.resolve();
            var l = ++luot;
            return Kho.kiemSoAnh(muc.phongTroId, muc.loai, so).then(function (w) {
                if (l !== luot) return;
                canhBao = w;
                soDaKiem = so;
                ve();
            }, function () {
                if (l !== luot) return;
                canhBao = { loiKiem: true };
                ve();
            });
        }

        function xacNhan() {
            if (!muc || dangGui) return;
            var so = soDangGo();
            if (so === null || Number.isNaN(so)) {
                baoLoi(so === null ? 'Nhập số trên đồng hồ.' : 'Số không hợp lệ.');
                $so.trigger('focus');
                return;
            }
            var mucGui = muc;
            baoLoi('');
            dangGui = true;
            ve();
            kiem().then(function () {
                if (muc !== mucGui || biChan()) return 'thoi';
                var ghiChu = String($ghiChu.val() || '').trim();
                if (viSaoGhiChu() && !ghiChu) return 'thieu-ghi-chu';
                return Kho.xacNhanAnh(mucGui.phongTroId, mucGui.anh.id, so, ghiChu).then(function () { return 'xong'; });
            }).catch(function (err) {
                var chu = (err && err.message) || 'Có lỗi xảy ra khi xác nhận chỉ số.';
                if (muc === mucGui) baoLoi(chu);
                else showError(chu);
                return 'loi';
            }).then(function (kq) {
                if (muc === mucGui) {
                    dangGui = false;
                    ve();
                    if (kq === 'thieu-ghi-chu') {
                        baoLoi('Cần nhập ghi chú trước khi xác nhận.');
                        $ghiChu.trigger('focus');
                    }
                }
                if (kq === 'xong') tuyChon.khiXong(mucGui);
            });
        }

        $so.on('wheel', function (e) {
            if (document.activeElement === this) e.preventDefault();
        });
        $so.on('input', function () {
            canhBao = null;
            soDaKiem = null;
            luot++;
            baoLoi('');
            ve();
            clearTimeout(hen);
            hen = setTimeout(kiem, CHO_KIEM_MS);
        });
        $goc.on('click', '.dn-ka-dung-goi-y', function () {
            $so.val(String($(this).data('val'))).trigger('input');
            kiem();
            $so[0].focus({ preventScroll: true });
        });
        $chips.on('click', '.dn-ka-chip', function () {
            $ghiChu.val(String($(this).data('val')));
            baoLoi('');
            $chips.find('.dn-ka-chip').removeClass('btn-outline-primary active').addClass('btn-outline-secondary');
            $(this).removeClass('btn-outline-secondary').addClass('btn-outline-primary active');
        });
        $ghiChu.on('input', function () {
            var v = $ghiChu.val();
            $chips.find('.dn-ka-chip').each(function () {
                var khop = String($(this).data('val')) === v;
                $(this).toggleClass('btn-outline-primary active', khop).toggleClass('btn-outline-secondary', !khop);
            });
        });
        $nut.on('click', xacNhan);
        $goc.on('keydown', 'input', function (e) {
            if (e.key !== 'Enter') return;
            e.preventDefault();
            if (!e.originalEvent.repeat && !$nut.prop('disabled')) xacNhan();
        });

        return {
            // soSan: số điền sẵn khi máy không đọc được.
            mo: function (mucMoi, soSan) {
                muc = mucMoi;
                canhBao = null;
                soDaKiem = null;
                dangGui = false;
                loaiChip = '';
                luot++;
                var ai = muc.anh.giaTriAISo;
                $so.val(ai !== null && ai !== undefined ? String(ai) : (soSan || ''));
                $ghiChu.val('');
                baoLoi('');
                $goc.removeClass('d-none');
                ve();
                kiem();
            },
            dong: function () {
                muc = null;
                luot++;
                clearTimeout(hen);
                $goc.addClass('d-none');
            },
            anhId: function () { return muc ? muc.anh.id : null; },
            dangGui: function () { return Boolean(muc && dangGui); },
            tapTrung: function () {
                $so[0].focus({ preventScroll: true });
                $so[0].select();
            }
        };
    }

    window.DienNuocDungChung = {
        taoCheDo: taoCheDo,
        taoKhungAnh: taoKhungAnh
    };
})(window, window.jQuery);
