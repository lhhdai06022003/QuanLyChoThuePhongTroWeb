// Tính lại hóa đơn nháp theo dữ liệu hiện tại: hiện số cũ và số mới, người dùng đồng ý mới lưu.
(function (window, $) {
    'use strict';

    var MODAL_ID = 'hdTinhLaiModal';
    var xem = null;      // dữ liệu xem trước đang hiện
    var xong = null;     // gọi lại sau khi lưu

    function field(ten) { return $('#' + MODAL_ID + ' [data-f="' + ten + '"]'); }

    function tien(n) { return n === null || n === undefined ? '—' : window.formatVND(n); }

    function dongHeThong(d) {
        var bo = d.tenMoi === null || d.tenMoi === undefined;
        var them = d.tenCu === null || d.tenCu === undefined;
        var doi = bo || them || d.tienCu !== d.tienMoi;
        var nhan = bo ? ' <span class="badge bg-danger-lt">Bỏ</span>' : them ? ' <span class="badge bg-success-lt">Mới</span>' : '';
        return '<tr><td>' + window.escapeHtml(bo ? d.tenCu : d.tenMoi) + nhan + '</td>' +
            '<td class="text-end num-tabular text-secondary">' + tien(d.tienCu) + '</td>' +
            '<td class="text-end num-tabular' + (doi ? ' fw-bold' : '') + '">' + tien(d.tienMoi) + '</td></tr>';
    }

    function dongTuThem(d) {
        var id = 'hdTinhLaiGiu' + d.chiTietHoaDonId;
        return '<tr><td><label class="form-check mb-0" for="' + id + '">' +
            '<input type="checkbox" class="form-check-input hd-giu-dong" id="' + id + '" value="' + d.chiTietHoaDonId + '" checked>' +
            '<span class="form-check-label">' + window.escapeHtml(d.ten) +
            (d.coTheTrung ? ' <span class="badge bg-warning-lt">Có thể trùng</span>' : '') + '</span></label></td>' +
            '<td class="text-end num-tabular text-secondary">' + tien(d.thanhTien) + '</td>' +
            '<td class="text-end num-tabular hd-tien-giu">' + tien(d.thanhTien) + '</td></tr>';
    }

    function boDong() {
        return $('#' + MODAL_ID + ' .hd-giu-dong:not(:checked)').map(function () { return Number(this.value); }).get();
    }

    // Tổng cuối cùng khi bỏ các dòng tự thêm đã chọn; server tính lại và so với số này trước khi lưu.
    function tongSauKhiBo(duLieu, bo) {
        return duLieu.dongTuThem.reduce(function (tong, d) {
            return bo.indexOf(d.chiTietHoaDonId) >= 0 ? tong - d.thanhTien : tong;
        }, duLieu.tongMoi);
    }

    function capNhat() {
        var bo = boDong();
        $('#' + MODAL_ID + ' .hd-giu-dong').each(function () {
            $(this).closest('tr').find('.hd-tien-giu').toggleClass('text-decoration-line-through text-secondary', !this.checked);
        });
        field('tong-moi').text(tien(tongSauKhiBo(xem, bo)));
        var coDoi = xem.coThayDoi || bo.length > 0;
        field('khong-doi').toggleClass('d-none', coDoi);
        field('luu').prop('disabled', !coDoi);
    }

    function dungModal() {
        if (document.getElementById(MODAL_ID)) return;
        $('body').append(
            '<div class="modal fade" id="' + MODAL_ID + '" tabindex="-1" aria-labelledby="hdTinhLaiTieuDe" aria-hidden="true">' +
            '<div class="modal-dialog modal-lg modal-dialog-centered modal-dialog-scrollable"><div class="modal-content">' +
            '<div class="modal-header py-2"><h5 class="modal-title" id="hdTinhLaiTieuDe">Tính lại hóa đơn nháp</h5>' +
            '<button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Đóng"></button></div>' +
            '<div class="modal-body py-3">' +
            '<p class="mb-3" data-f="mo-ta"></p>' +
            '<div class="alert alert-info py-2 d-none" data-f="khong-doi">Hóa đơn đã khớp với dữ liệu hiện tại, không có gì cần tính lại.</div>' +
            '<div class="alert alert-warning py-2 d-none" data-f="trung">Có dòng tự thêm giống khoản hệ thống vừa tính. Bỏ tick dòng đó nếu không muốn thu hai lần.</div>' +
            '<div class="table-responsive"><table class="table table-vcenter table-sm mb-0">' +
            '<thead><tr><th>Khoản phí</th><th class="text-end">Số cũ</th><th class="text-end">Số mới</th></tr></thead>' +
            '<tbody data-f="he-thong"></tbody>' +
            '<tbody data-f="tu-them"></tbody>' +
            '<tfoot><tr class="fw-bold"><td>Tổng cộng</td><td class="text-end num-tabular" data-f="tong-cu"></td><td class="text-end num-tabular" data-f="tong-moi"></td></tr></tfoot>' +
            '</table></div></div>' +
            '<div class="modal-footer"><button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Đóng</button>' +
            '<button type="button" class="btn btn-primary" data-f="luu">Lưu số mới</button></div>' +
            '</div></div></div>');

        $('#' + MODAL_ID).on('change', '.hd-giu-dong', capNhat);
        field('luu').on('click', luu);
    }

    function hien() {
        field('mo-ta').text('Phòng ' + xem.soPhong + ', tháng ' + xem.thang + '/' + xem.nam + ' (' + xem.maHoaDon + ')');
        field('he-thong').html(xem.dongHeThong.map(dongHeThong).join(''));
        field('tu-them').html(xem.dongTuThem.length === 0 ? '' :
            '<tr><th colspan="3" class="text-secondary">Dòng tự thêm (bỏ tick để xóa)</th></tr>' + xem.dongTuThem.map(dongTuThem).join(''));
        field('trung').toggleClass('d-none', !xem.dongTuThem.some(function (d) { return d.coTheTrung; }));
        field('tong-cu').text(tien(xem.tongCu));
        capNhat();
        window.bootstrap.Modal.getOrCreateInstance(document.getElementById(MODAL_ID)).show();
    }

    function luu() {
        var $nut = field('luu');
        var bo = boDong();
        $nut.prop('disabled', true).html('<i class="ti ti-loader ti-spin me-1"></i>Đang lưu...');
        $.ajax({
            url: '/HoaDon/TinhLai/' + xem.hoaDonId,
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ boDongIds: bo, tongTienDaXem: tongSauKhiBo(xem, bo) })
        }).done(function (res) {
            window.bootstrap.Modal.getOrCreateInstance(document.getElementById(MODAL_ID)).hide();
            window.showSuccess(res.message);
            if (xong) xong();
        }).fail(function (xhr) {
            window.showError((xhr.responseJSON && xhr.responseJSON.message) || 'Không lưu được số mới.');
        }).always(function () {
            $nut.prop('disabled', false).text('Lưu số mới');
        });
    }

    function open(hoaDonId, onDone) {
        dungModal();
        xong = onDone;
        $.get('/HoaDon/TinhLai/' + hoaDonId).done(function (duLieu) {
            xem = duLieu;
            hien();
        }).fail(function (xhr) {
            window.showError((xhr.responseJSON && xhr.responseJSON.message) || 'Không tính lại được hóa đơn này.');
        });
    }

    // ===== Tính lại nhiều bản nháp: xem trước cả danh sách, tích bản nào thì lưu bản đó =====
    var NHIEU_ID = 'hdTinhLaiNhieuModal';
    var nhieu = null;    // { ds: [{ id, ten, xem | loi, daLuu }], xong }

    function fieldNhieu(ten) { return $('#' + NHIEU_ID + ' [data-f="' + ten + '"]'); }

    // Dòng tự thêm có thể trùng thì phải nhìn từng dòng mới biết giữ hay bỏ, nên không lưu hàng loạt.
    function phanLoai(x) {
        if (x.dongTuThem.some(function (d) { return d.coTheTrung; })) {
            return { luuDuoc: false, mau: 'warning', ghiChu: 'Có dòng tự thêm có thể trùng, hãy tính lại riêng hóa đơn này' };
        }
        return x.coThayDoi ? { luuDuoc: true, ghiChu: '' } : { luuDuoc: false, mau: 'secondary', ghiChu: 'Đã khớp, không cần tính lại' };
    }

    function dongNhieu(hd) {
        var loai = hd.daLuu ? { luuDuoc: false, mau: 'success', ghiChu: 'Đã lưu số mới' }
            : hd.loi ? { luuDuoc: false, mau: 'danger', ghiChu: hd.loi } : phanLoai(hd.xem);
        var ten = window.escapeHtml(hd.ten.charAt(0).toUpperCase() + hd.ten.slice(1));
        var dau = loai.luuDuoc
            ? '<label class="form-check mb-0"><input type="checkbox" class="form-check-input hd-chon-luu" value="' + hd.id + '" checked><span class="form-check-label">' + ten + '</span></label>'
            : '<div>' + ten + '</div><div class="small text-' + loai.mau + '">' + window.escapeHtml(loai.ghiChu) + '</div>';
        var cu = tien(hd.xem && hd.xem.tongCu);
        // Điện thoại không đủ chỗ cho ba cột: số cũ nằm trên số mới.
        return '<tr><td class="text-break">' + dau + '</td>' +
            '<td class="text-end num-tabular text-nowrap text-secondary d-none d-sm-table-cell">' + cu + '</td>' +
            '<td class="text-end num-tabular text-nowrap">' +
            (hd.xem ? '<div class="small text-secondary d-sm-none">Cũ: ' + cu + '</div>' : '') +
            '<div' + (loai.luuDuoc ? ' class="fw-bold"' : '') + '>' + tien(hd.xem && hd.xem.tongMoi) + '</div></td></tr>';
    }

    function chonLuu() {
        return $('#' + NHIEU_ID + ' .hd-chon-luu:checked').map(function () { return Number(this.value); }).get();
    }

    function capNhatNhieu() {
        var so = chonLuu().length;
        fieldNhieu('luu').prop('disabled', so === 0).text('Lưu số mới (' + so + ')');
    }

    function hienNhieu() {
        fieldNhieu('ds').html(nhieu.ds.map(dongNhieu).join(''));
        capNhatNhieu();
    }

    // Khóa hộp thoại khi đang tải hoặc đang lưu để không đóng giữa chừng.
    function ban(dang, chu) {
        $('#' + NHIEU_ID + ' [data-bs-dismiss]').prop('disabled', dang);
        $('#' + NHIEU_ID + ' .hd-chon-luu').prop('disabled', dang);
        if (dang) fieldNhieu('luu').prop('disabled', true).html('<i class="ti ti-loader ti-spin me-1"></i>' + chu);
        else capNhatNhieu();
    }

    function loiTu(xhr, macDinh) { return (xhr.responseJSON && xhr.responseJSON.message) || macDinh; }

    // Chạy lần lượt từng hóa đơn; một bản lỗi không chặn các bản còn lại.
    function lanLuot(ds, viec, xongHet) {
        var i = 0;
        (function tiep() {
            if (i >= ds.length) { xongHet(); return; }
            viec(ds[i], i++).always(tiep);
        })();
    }

    function dungModalNhieu() {
        if (document.getElementById(NHIEU_ID)) return;
        $('body').append(
            '<div class="modal fade" id="' + NHIEU_ID + '" tabindex="-1" data-bs-backdrop="static" data-bs-keyboard="false" aria-labelledby="hdTinhLaiNhieuTieuDe" aria-hidden="true">' +
            '<div class="modal-dialog modal-lg modal-dialog-centered modal-dialog-scrollable"><div class="modal-content">' +
            '<div class="modal-header py-2"><h5 class="modal-title" id="hdTinhLaiNhieuTieuDe">Tính lại hóa đơn nháp</h5>' +
            '<button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Đóng"></button></div>' +
            '<div class="modal-body py-3">' +
            '<p class="mb-3">Bỏ tick hóa đơn không muốn đổi. Các dòng tự thêm được giữ nguyên.</p>' +
            '<div class="table-responsive"><table class="table table-vcenter table-sm mb-0">' +
            '<thead><tr><th>Hóa đơn</th><th class="text-end d-none d-sm-table-cell">Số cũ</th><th class="text-end">Số mới</th></tr></thead>' +
            '<tbody data-f="ds"></tbody></table></div></div>' +
            '<div class="modal-footer"><button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Đóng</button>' +
            '<button type="button" class="btn btn-primary" data-f="luu"></button></div>' +
            '</div></div></div>');
        $('#' + NHIEU_ID).on('change', '.hd-chon-luu', capNhatNhieu);
        fieldNhieu('luu').on('click', luuNhieu);
    }

    function luuNhieu() {
        var chon = chonLuu();
        var ds = nhieu.ds.filter(function (hd) { return chon.indexOf(hd.id) >= 0; });
        if (ds.length === 0) return;
        ban(true, 'Đang lưu...');
        lanLuot(ds, function (hd, i) {
            ban(true, 'Đang lưu ' + (i + 1) + '/' + ds.length + '...');
            return $.ajax({
                url: '/HoaDon/TinhLai/' + hd.id,
                type: 'POST',
                contentType: 'application/json',
                data: JSON.stringify({ boDongIds: [], tongTienDaXem: hd.xem.tongMoi })
            }).done(function () { hd.daLuu = true; })
                .fail(function (xhr) { hd.loi = loiTu(xhr, 'Không lưu được số mới.'); });
        }, function () {
            var daLuu = ds.filter(function (hd) { return hd.daLuu; }).map(function (hd) { return hd.id; });
            hienNhieu();
            ban(false);
            if (daLuu.length === ds.length) {
                window.bootstrap.Modal.getOrCreateInstance(document.getElementById(NHIEU_ID)).hide();
                window.showSuccess('Đã tính lại ' + daLuu.length + ' hóa đơn nháp.');
            } else {
                window.showWarning('Đã tính lại ' + daLuu.length + '/' + ds.length + ' hóa đơn. Xem lý do ở từng dòng.');
            }
            if (nhieu.xong) nhieu.xong(daLuu);
        });
    }

    // ds: [{ id, ten }]; onDone nhận id các hóa đơn đã lưu.
    function openNhieu(ds, onDone) {
        dungModalNhieu();
        nhieu = { ds: ds.map(function (hd) { return { id: hd.id, ten: hd.ten }; }), xong: onDone };
        fieldNhieu('ds').html('<tr><td colspan="3" class="text-center text-secondary py-4">Đang tính lại...</td></tr>');
        ban(true, 'Đang tính...');
        window.bootstrap.Modal.getOrCreateInstance(document.getElementById(NHIEU_ID)).show();
        lanLuot(nhieu.ds, function (hd, i) {
            ban(true, 'Đang tính ' + (i + 1) + '/' + nhieu.ds.length + '...');
            return $.get('/HoaDon/TinhLai/' + hd.id)
                .done(function (duLieu) { hd.xem = duLieu; })
                .fail(function (xhr) { hd.loi = loiTu(xhr, 'Không tính lại được hóa đơn này.'); });
        }, function () { hienNhieu(); ban(false); });
    }

    window.HdTinhLai = {
        open: open, openNhieu: openNhieu, tongSauKhiBo: tongSauKhiBo,
        dongHeThong: dongHeThong, dongTuThem: dongTuThem, phanLoai: phanLoai, dongNhieu: dongNhieu
    };
})(window, window.jQuery);
