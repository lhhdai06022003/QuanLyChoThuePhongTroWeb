        $(document).ready(function () {
            let currentData = [];
            let table = null;
            // Ô "Bắt đầu theo dõi từ kỳ này" theo phòng: { checked, dienCu, nuocCu }. Xóa khi tải lại hoặc vừa chốt.
            let batDauState = {};

            function isBatDau(item) {
                const st = batDauState[item.phongTroId];
                return st ? st.checked : !!item.laKyBatDau;
            }

            // Dòng chỉ bị khóa vì kỳ trước chưa chốt thì tick "Bắt đầu theo dõi" là mở được.
            function isRowLocked(item) {
                return item.isLocked && !(item.khoaViKyTruoc && isBatDau(item));
            }

            function oldReadings(item) {
                const st = batDauState[item.phongTroId];
                if (st && st.checked) return { dien: st.dienCu, nuoc: st.nuocCu };
                return { dien: item.chiSoDienCu, nuoc: item.chiSoNuocCu };
            }

            // Đọc query params (nếu có, VD click từ Dashboard qua)
            const urlParams = new URLSearchParams(window.location.search);
            let hasQueryParams = false;
            // Phòng cần làm nổi bật khi mở từ thông báo; chỉ dùng cho lần vẽ bảng đầu tiên.
            let focusPhongTroId = urlParams.get('phongTroId');
            
            if (urlParams.has('chiNhanhId')) {
                $('#filterChiNhanh').val(urlParams.get('chiNhanhId'));
                hasQueryParams = true;
            }
            if (urlParams.has('thang')) {
                $('#filterThang').val(urlParams.get('thang'));
                hasQueryParams = true;
            }
            if (urlParams.has('nam')) {
                $('#filterNam').val(urlParams.get('nam'));
                hasQueryParams = true;
            }

            // Nếu có param thì tự động load data luôn
            if (hasQueryParams) {
                setTimeout(function() {
                    loadData();
                }, 100);
            }

            // Auto-tab navigation between input fields using Enter and Arrow keys
            $('#tbodyDienNuoc').on('keydown', '.in-dien-moi, .in-nuoc-moi', function (e) {
                const key = e.key;
                const isDien = $(this).hasClass('in-dien-moi');
                const targetClass = isDien ? '.in-dien-moi' : '.in-nuoc-moi';
                const tr = $(this).closest('tr');
                let targetTr = null;

                if (key === 'Enter' || key === 'ArrowDown') {
                    e.preventDefault();
                    // Find the next available unlocked row
                    let nextRows = tr.nextAll('tr');
                    for (let i = 0; i < nextRows.length; i++) {
                        let nextTr = $(nextRows[i]);
                        if (!nextTr.hasClass('row-locked')) {
                            targetTr = nextTr;
                            break;
                        }
                    }
                } else if (key === 'ArrowUp') {
                    e.preventDefault();
                    // Find the previous available unlocked row
                    let prevRows = tr.prevAll('tr');
                    for (let i = 0; i < prevRows.length; i++) {
                        let prevTr = $(prevRows[i]);
                        if (!prevTr.hasClass('row-locked')) {
                            targetTr = prevTr;
                            break;
                        }
                    }
                } else if (key === 'ArrowRight' && isDien) {
                    e.preventDefault();
                    tr.find('.in-nuoc-moi').focus().select();
                } else if (key === 'ArrowLeft' && !isDien) {
                    e.preventDefault();
                    tr.find('.in-dien-moi').focus().select();
                }

                if (targetTr) {
                    targetTr.find(targetClass).focus().select();
                }
            });

            // Auto-load trigger when filters change
            $('#filterChiNhanh, #filterThang, #filterNam').on('change', function () {
                loadData();
            });

            function loadData() {
                let chiNhanhId = $('#filterChiNhanh').val();
                let thang = $('#filterThang').val();
                let nam = $('#filterNam').val();

                if (!chiNhanhId) {
                    $('#emptyState').show();
                    $('#tableContainer').hide();
                    $('#saveActionArea').hide();
                    $('#dnSummary').hide();
                    hideStickyBar();
                    return;
                }

                $('#emptyState').hide();
                $('#tableContainer').show();
                $('#tbodyDienNuoc').html('<tr><td colspan="11" class="text-center text-secondary py-5"><span class="spinner-border spinner-border-sm me-2" role="status"></span>Đang tải danh sách phòng</td></tr>');
                hideStickyBar();

                $.ajax({
                    url: '/DienNuoc/GetDanhSachPhongs',
                    type: 'GET',
                    data: { chiNhanhId: chiNhanhId, thang: thang, nam: nam },
                    success: function (res) {
                        currentData = res;
                        batDauState = {};
                        renderTable(res);
                        $('#saveActionArea').show();
                    },
                    error: function (xhr) {
                        Swal.fire({
                            icon: 'error',
                            title: 'Lỗi tải dữ liệu',
                            text: xhr.responseJSON?.message || 'Có lỗi xảy ra khi tải dữ liệu.'
                        });
                        $('#tableContainer').hide();
                        $('#emptyState').show();
                        $('#saveActionArea').hide();
                    }
                });
            }

            const STATUS_LABELS = {
                0: 'Mới tải lên',
                1: 'Đang nhận diện',
                2: 'Đọc được',
                3: 'Lỗi',
                4: 'Không đọc được',
                5: 'Cần chụp lại',
                6: 'Đã xác nhận',
                7: 'Đã thay thế'
            };

            function getTrangThaiAnhLabel(status) {
                if (status === null || status === undefined) return 'Chưa có';
                return STATUS_LABELS[status] || 'Có ảnh';
            }

            function deltaText(cu, moi, unit) {
                const d = (parseFloat(moi) || 0) - (parseFloat(cu) || 0);
                if (d < 0) return '';
                if (d === 0) return 'Chưa dùng';
                return '+' + new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 3 }).format(d) + ' ' + unit;
            }

            function updateSummary(data) {
                const total = data.length;
                const done = data.filter(x => x.isDaChot).length;
                $('#dnSummaryText').text(`Đã chốt ${done}/${total} phòng`);
                $('#dnSummaryBar').css('width', (total ? Math.round(done * 100 / total) : 0) + '%');
                $('#dnSummary').toggle(total > 0);
            }

            function renderRow(item, index) {
                let statusBadge = '';
                let rowClass = '';
                let disabledAttr = '';
                const locked = isRowLocked(item);
                const batDau = item.coTheBatDauTheoDoi && isBatDau(item);
                const cu = oldReadings(item);

                if (locked) {
                    statusBadge = '<span class="status status-red"><span class="status-dot"></span>Đã khóa</span>'
                        + (item.lyDoKhoa ? `<div class="dn-lock-reason">${escapeHtml(item.lyDoKhoa)}</div>` : '')
                        + (item.suaQuaHoaDon ? `<div class="small mt-1"><a href="/QuanLyNhaTro/QuanLyHoaDon?thang=${encodeURIComponent($('#filterThang').val())}&nam=${encodeURIComponent($('#filterNam').val())}">Sửa qua hóa đơn</a></div>` : '');
                    rowClass = 'row-locked';
                    disabledAttr = 'disabled';
                } else if (item.isDaChot) {
                    statusBadge = '<span class="status status-green"><span class="status-dot"></span>Đã chốt</span>';
                } else {
                    statusBadge = '<span class="status status-secondary"><span class="status-dot"></span>Chưa chốt</span>';
                }

                let defaultDienMoi = (item.chiSoDienMoi === 0 && !item.isDaChot) ? item.chiSoDienCu : item.chiSoDienMoi;
                let defaultNuocMoi = (item.chiSoNuocMoi === 0 && !item.isDaChot) ? item.chiSoNuocCu : item.chiSoNuocMoi;

                // Ô tick chỉ có ở phòng chưa có kỳ nào trước kỳ đang xem.
                const batDauHtml = item.coTheBatDauTheoDoi
                    ? `<label class="form-check dn-bat-dau mb-0" title="Phòng chưa có kỳ điện nước nào trong hệ thống: nhập chỉ số đọc trên đồng hồ đầu kỳ vào ô cũ">
                            <input type="checkbox" class="form-check-input dn-bat-dau-input" ${batDau ? 'checked' : ''}>
                            <span class="form-check-label">Bắt đầu theo dõi từ kỳ này</span>
                       </label>`
                    : '';
                const oldAttrs = batDau
                    ? 'class="form-control text-center in-dien-cu dn-old-nhap" min="0" step="any"'
                    : 'class="form-control text-center dn-old in-dien-cu" tabindex="-1" readonly';
                const oldAttrsNuoc = batDau
                    ? 'class="form-control text-center in-nuoc-cu dn-old-nhap" min="0" step="any"'
                    : 'class="form-control text-center dn-old in-nuoc-cu" tabindex="-1" readonly';

                let anhDienSummary = item.soAnhDien > 0 ? `${item.soAnhDien} ảnh, ${getTrangThaiAnhLabel(item.trangThaiAnhDien).toLowerCase()}` : 'Chưa có ảnh';
                let anhNuocSummary = item.soAnhNuoc > 0 ? `${item.soAnhNuoc} ảnh, ${getTrangThaiAnhLabel(item.trangThaiAnhNuoc).toLowerCase()}` : 'Chưa có ảnh';

                let btnContent = '';
                if ((!item.soAnhDien || item.soAnhDien === 0) && (!item.soAnhNuoc || item.soAnhNuoc === 0)) {
                    btnContent = '<span class="text-secondary"><i class="ti ti-camera me-1"></i>Chưa có ảnh</span>';
                } else {
                    btnContent = `
                        <div class="text-start small lh-sm">
                            <div><i class="ti ti-bolt me-1 text-yellow"></i>${escapeHtml(anhDienSummary)}</div>
                            <div class="mt-1"><i class="ti ti-droplet me-1 text-azure"></i>${escapeHtml(anhNuocSummary)}</div>
                        </div>
                    `;
                }

                let anhBtn = `
                    <button type="button" class="btn btn-sm btn-ghost-secondary btn-anh-chi-so" data-phong-tro-id="${item.phongTroId}" data-index="${index}" title="Xem và thao tác ảnh chỉ số">
                        ${btnContent}
                    </button>
                `;

                const actionCell = locked
                    ? '<span class="text-secondary">—</span>'
                    : `<button type="button" class="btn btn-sm ${item.isDaChot ? 'btn-ghost-primary' : 'btn-outline-primary'} btn-chot-phong" title="Chốt riêng phòng ${escapeHtml(item.tenPhong)}">
                            <i class="ti ti-lock-check me-1"></i>${item.isDaChot ? 'Chốt lại' : 'Chốt phòng'}
                       </button>`;

                return `
                    <tr data-index="${index}" data-phong-tro-id="${item.phongTroId}" class="${rowClass}">
                        <td data-label="" class="text-center align-middle dn-col-check dn-o-chon">
                            <input type="checkbox" class="form-check-input m-0 dn-select" aria-label="Chọn phòng ${escapeHtml(item.tenPhong)}" ${disabledAttr}>
                        </td>
                        <td data-label="STT" class="text-center align-middle dn-o-stt">${index + 1}</td>
                        <td data-label="Phòng" class="align-middle fw-medium dn-o-phong"><span class="dn-ten-phong">${escapeHtml(item.tenPhong)}</span>${batDauHtml}</td>
                        <td data-label="Người đại diện" class="align-middle dn-o-nguoi">${escapeHtml(item.tenNguoiDaiDien)}</td>
                        <td data-label="Điện cũ" class="text-center align-middle diennuoc-input-td dn-o-dien-cu">
                            <input type="number" ${oldAttrs} value="${cu.dien}" aria-label="Chỉ số điện cũ phòng ${escapeHtml(item.tenPhong)}">
                        </td>
                        <td data-label="Điện mới" class="text-center align-middle diennuoc-input-td dn-o-dien-moi">
                            <input type="number" class="form-control text-center in-dien-moi" value="${defaultDienMoi}" min="0" ${disabledAttr}>
                            <div class="dn-delta">${deltaText(cu.dien, defaultDienMoi, 'kWh')}</div>
                            <div class="dn-anomaly dn-anomaly-dien text-warning small" style="display: none;"></div>
                            <div class="invalid-feedback text-center small" style="display: none;">Mới phải ≥ cũ</div>
                        </td>
                        <td data-label="Nước cũ" class="text-center align-middle diennuoc-input-td dn-o-nuoc-cu">
                            <input type="number" ${oldAttrsNuoc} value="${cu.nuoc}" aria-label="Chỉ số nước cũ phòng ${escapeHtml(item.tenPhong)}">
                        </td>
                        <td data-label="Nước mới" class="text-center align-middle diennuoc-input-td dn-o-nuoc-moi">
                            <input type="number" class="form-control text-center in-nuoc-moi" value="${defaultNuocMoi}" min="0" ${disabledAttr}>
                            <div class="dn-delta">${deltaText(cu.nuoc, defaultNuocMoi, 'm³')}</div>
                            <div class="dn-anomaly dn-anomaly-nuoc text-warning small" style="display: none;"></div>
                            <div class="invalid-feedback text-center small" style="display: none;">Mới phải ≥ cũ</div>
                        </td>
                        <td data-label="" class="text-center align-middle dn-o-anh">${anhBtn}</td>
                        <td data-label="" class="text-center align-middle dn-o-trang-thai">${statusBadge}</td>
                        <td data-label="" class="text-center align-middle dn-col-action dn-o-thao-tac">${actionCell}</td>
                    </tr>
                `;
            }

            function renderTable(data) {
                // Hủy DataTable nếu đang có để vẽ lại
                if ($.fn.DataTable.isDataTable('#dienNuocTable')) {
                    $('#dienNuocTable').DataTable().destroy();
                }

                let html = '';
                if (data.length === 0) {
                    html = '<tr><td colspan="11" class="text-center text-secondary py-5">Chi nhánh này chưa có phòng đang thuê.</td></tr>';
                } else {
                    data.forEach((item, index) => {
                        html += renderRow(item, index);
                    });
                }
                
                $('#tbodyDienNuoc').html(html);
                $('#dnSelectAll').prop('checked', false).prop('indeterminate', false);
                updateSummary(data);

                // Khởi tạo lại DataTable (Giữ cuộn dọc, chỉ tìm kiếm và sắp xếp)
                if (data.length > 0) {
                    table = $('#dienNuocTable').DataTable({
                        "language": { "url": window.dataTablesViUrl },
                        "paging": false,
                        "ordering": true,
                        "searching": true,
                        "info": false,
                        "autoWidth": false,
                        "columnDefs": [
                            { "orderable": false, "targets": [0, 1, 4, 5, 6, 7, 8, 9, 10] } // Không sort trên ô chọn, STT, các cột chỉ số, ảnh, trạng thái và thao tác
                        ]
                    });
                    
                    // Tự động căn chỉnh lại độ rộng cột của header sau khi vẽ để thẳng hàng tuyệt đối với body
                    setTimeout(function() {
                        if (table) {
                            table.columns.adjust().draw();
                        }
                    }, 50);
                }

                if (focusPhongTroId) {
                    const phongTroId = focusPhongTroId;
                    focusPhongTroId = null;
                    setTimeout(function () {
                        const rowEl = table && data.length > 0
                            ? table.rows().nodes().to$().filter(function () { return String($(this).data('phong-tro-id')) === phongTroId; })[0]
                            : null;
                        window.TroFocus.row(rowEl, table);
                    }, 100);
                }
            }

            // Real-time validation viền đỏ khi nhập sai chỉ số điện mới
            $('#tbodyDienNuoc').on('input change', '.in-dien-moi', function () {
                let tr = $(this).closest('tr');
                let cu = parseFloat(tr.find('.in-dien-cu').val()) || 0;
                let moi = parseFloat($(this).val()) || 0;

                if (moi < cu || moi < 0) {
                    $(this).addClass('is-invalid');
                    tr.find('.in-dien-moi').siblings('.invalid-feedback').show();
                } else {
                    $(this).removeClass('is-invalid');
                    tr.find('.in-dien-moi').siblings('.invalid-feedback').hide();
                }
            });

            // Real-time validation viền đỏ khi nhập sai chỉ số nước mới
            $('#tbodyDienNuoc').on('input change', '.in-nuoc-moi', function () {
                let tr = $(this).closest('tr');
                let cu = parseFloat(tr.find('.in-nuoc-cu').val()) || 0;
                let moi = parseFloat($(this).val()) || 0;

                if (moi < cu || moi < 0) {
                    $(this).addClass('is-invalid');
                    tr.find('.in-nuoc-moi').siblings('.invalid-feedback').show();
                } else {
                    $(this).removeClass('is-invalid');
                    tr.find('.in-nuoc-moi').siblings('.invalid-feedback').hide();
                }
            });

            $('#tbodyDienNuoc').on('input change', '.in-dien-moi, .in-nuoc-moi', function () {
                const isDien = $(this).hasClass('in-dien-moi');
                const tr = $(this).closest('tr');
                const cu = tr.find(isDien ? '.in-dien-cu' : '.in-nuoc-cu').val();
                $(this).siblings('.dn-delta').text(deltaText(cu, $(this).val(), isDien ? 'kWh' : 'm³'));
            });

            // ===== Bắt đầu theo dõi từ kỳ này =====
            // Vẽ lại một dòng (đổi khóa, ô chỉ số cũ) mà giữ số mới đang gõ dở.
            function rerenderRow($tr) {
                const idx = $tr.data('index');
                const item = currentData[idx];
                if (!item) return;
                const dienMoi = $tr.find('.in-dien-moi').val();
                const nuocMoi = $tr.find('.in-nuoc-moi').val();
                const selected = $tr.find('.dn-select').is(':checked');
                const $newTr = $(renderRow(item, idx));
                $tr.attr('class', $newTr.attr('class') || '');
                $tr.html($newTr.html());
                if (table) table.row($tr[0]).invalidate('dom');
                if (!isRowLocked(item)) {
                    $tr.find('.in-dien-moi').val(dienMoi);
                    $tr.find('.in-nuoc-moi').val(nuocMoi);
                    $tr.find('.dn-select').prop('checked', selected);
                    $tr.toggleClass('dn-selected', selected);
                }
                $tr.find('.in-dien-moi, .in-nuoc-moi').trigger('change');
            }

            $('#tbodyDienNuoc').on('change', '.dn-bat-dau-input', function () {
                const $tr = $(this).closest('tr');
                const item = currentData[$tr.data('index')];
                if (!item) return;
                const checked = this.checked;
                batDauState[item.phongTroId] = checked
                    ? { checked: true, dienCu: item.chiSoDienCu, nuocCu: item.chiSoNuocCu }
                    : { checked: false };
                rerenderRow($tr);
                syncSelectAll();
                updateBar();
                if (checked) $tr.find('.in-dien-cu').focus().select();
            });

            $('#tbodyDienNuoc').on('input change', '.dn-old-nhap', function () {
                const $tr = $(this).closest('tr');
                const item = currentData[$tr.data('index')];
                const st = item ? batDauState[item.phongTroId] : null;
                if (!st || !st.checked) return;
                const val = parseFloat($(this).val());
                $(this).toggleClass('is-invalid', isNaN(val) || val < 0);
                if ($(this).hasClass('in-dien-cu')) st.dienCu = isNaN(val) ? 0 : val;
                else st.nuocCu = isNaN(val) ? 0 : val;
                $tr.find($(this).hasClass('in-dien-cu') ? '.in-dien-moi' : '.in-nuoc-moi').trigger('change');
            });

            // ===== Chọn phòng, đếm thay đổi và thanh thao tác =====
            function allRowNodes() {
                return table ? table.rows().nodes().to$() : $('#tbodyDienNuoc tr');
            }

            function defaultsOf(rowData) {
                return {
                    dien: (rowData.chiSoDienMoi === 0 && !rowData.isDaChot) ? rowData.chiSoDienCu : rowData.chiSoDienMoi,
                    nuoc: (rowData.chiSoNuocMoi === 0 && !rowData.isDaChot) ? rowData.chiSoNuocCu : rowData.chiSoNuocMoi
                };
            }

            function rowHasChanges($tr) {
                const rowData = currentData[$tr.data('index')];
                if (!rowData || isRowLocked(rowData)) return false;
                const d = defaultsOf(rowData);
                if (rowData.coTheBatDauTheoDoi && isBatDau(rowData) !== !!rowData.laKyBatDau) return true;
                if (rowData.coTheBatDauTheoDoi && isBatDau(rowData)) {
                    const cu = oldReadings(rowData);
                    if (cu.dien !== rowData.chiSoDienCu || cu.nuoc !== rowData.chiSoNuocCu) return true;
                }
                return (parseFloat($tr.find('.in-dien-moi').val()) || 0) !== d.dien
                    || (parseFloat($tr.find('.in-nuoc-moi').val()) || 0) !== d.nuoc;
            }

            function changedRows() {
                return allRowNodes().filter(function () { return rowHasChanges($(this)); });
            }

            function selectedRows() {
                return allRowNodes().filter(function () { return $(this).find('.dn-select').is(':checked'); });
            }

            function roomNames($rows) {
                return $rows.map(function () {
                    const rowData = currentData[$(this).data('index')];
                    return rowData ? rowData.tenPhong : null;
                }).get();
            }

            function syncSelectAll() {
                const $boxes = allRowNodes().find('.dn-select:not(:disabled)');
                const checked = $boxes.filter(':checked').length;
                $('#dnSelectAll')
                    .prop('checked', $boxes.length > 0 && checked === $boxes.length)
                    .prop('indeterminate', checked > 0 && checked < $boxes.length);
            }

            function updateBar() {
                const $selected = selectedRows();
                const $changed = changedRows();
                const $bar = $('#stickyActionBar');

                if ($selected.length > 0) {
                    $('#dnBarTitle').text(`Đã chọn ${$selected.length} phòng`);
                    $('#dnBarHint').text(`${roomNames($selected).join(', ')}. Chốt cùng lúc: một phòng lỗi thì cả nhóm không được chốt.`);
                    $('#dnBarSaveLabel').text(`Chốt ${$selected.length} phòng`);
                    $('#btnCancelChanges').text('Bỏ chọn');
                    $bar.attr('data-mode', 'selection').addClass('show-bar');
                } else if ($changed.length > 0) {
                    $('#dnBarTitle').text(`${$changed.length} phòng có chỉ số mới chưa chốt`);
                    $('#dnBarHint').text(roomNames($changed).join(', '));
                    $('#dnBarSaveLabel').text(`Chốt ${$changed.length} phòng`);
                    $('#btnCancelChanges').text('Bỏ thay đổi');
                    $bar.attr('data-mode', 'changes').addClass('show-bar');
                } else {
                    $bar.removeClass('show-bar');
                }
            }

            function hideStickyBar() {
                $('#stickyActionBar').removeClass('show-bar');
            }

            $('#tbodyDienNuoc').on('input change', '.in-dien-moi, .in-nuoc-moi', function () {
                updateBar();
            });

            $('#tbodyDienNuoc').on('change', '.dn-select', function () {
                $(this).closest('tr').toggleClass('dn-selected', this.checked);
                syncSelectAll();
                updateBar();
            });

            $('#dnSelectAll').on('change', function () {
                const on = this.checked;
                allRowNodes().each(function () {
                    const $box = $(this).find('.dn-select:not(:disabled)');
                    $box.prop('checked', on);
                    $(this).toggleClass('dn-selected', on && $box.length > 0);
                });
                updateBar();
            });

            // Click open modal ảnh chỉ số
            $('#tbodyDienNuoc').on('click', '.btn-anh-chi-so', function () {
                let phongTroId = $(this).data('phong-tro-id');
                let index = $(this).data('index');
                let item = currentData ? currentData[index] : null;
                let thang = parseInt($('#filterThang').val());
                let nam = parseInt($('#filterNam').val());
                let tenPhong = item ? item.tenPhong : '';
                if (window.openAnhChiSoModal) {
                    window.openAnhChiSoModal(phongTroId, thang, nam, tenPhong);
                }
            });

            // Làm mới đúng các phòng đã đổi (sau khi chốt hoặc thao tác ảnh); số đang gõ dở ở phòng khác được giữ nguyên
            function refreshRooms(phongTroIds) {
                const chiNhanhId = $('#filterChiNhanh').val();
                const thang = $('#filterThang').val();
                const nam = $('#filterNam').val();
                if (!chiNhanhId || !phongTroIds.length) return;

                $.ajax({
                    url: '/DienNuoc/GetDanhSachPhongs',
                    type: 'GET',
                    data: { chiNhanhId: chiNhanhId, thang: thang, nam: nam },
                    success: function (res) {
                        if (!res || !Array.isArray(res)) return;

                        phongTroIds.forEach(function (phongTroId) {
                            const updatedItem = res.find(x => x.phongTroId === phongTroId);
                            const idx = currentData.findIndex(x => x.phongTroId === phongTroId);
                            if (!updatedItem || idx === -1) return;

                            currentData[idx] = updatedItem;
                            delete batDauState[phongTroId];

                            // Hàng đang bị DataTables ẩn do tìm kiếm không nằm trong DOM nên lấy qua danh sách node của bảng
                            const $tr = allRowNodes().filter(function () { return $(this).data('index') === idx; });
                            if ($tr.length > 0) {
                                const $newTr = $(renderRow(updatedItem, idx));
                                $tr.attr('class', $newTr.attr('class') || '');
                                $tr.html($newTr.html());
                                if (table) {
                                    table.row($tr[0]).invalidate('dom');
                                }
                            }
                        });

                        updateSummary(currentData);
                        syncSelectAll();
                        updateBar();
                    }
                });
            }

            window.refreshDienNuocRow = function (phongTroId) {
                refreshRooms([phongTroId]);
            };

            // Bỏ chọn (khi đang chọn phòng) hoặc bỏ thay đổi (khi chỉ có chỉ số chưa chốt)
            $('#btnCancelChanges').on('click', function () {
                if ($('#stickyActionBar').attr('data-mode') === 'selection') {
                    allRowNodes().each(function () {
                        $(this).removeClass('dn-selected').find('.dn-select').prop('checked', false);
                    });
                    syncSelectAll();
                    updateBar();
                    return;
                }

                batDauState = {};
                renderTable(currentData);
                hideStickyBar();
            });

            // Cảnh báo chỉ số bất thường (không chặn: nhập tay đã bắt lý do). Debounce theo từng ô.
            const anomalyTimers = {};
            $('#tbodyDienNuoc').on('input change', '.in-dien-moi, .in-nuoc-moi', function () {
                const $input = $(this);
                const $tr = $input.closest('tr');
                const rowData = currentData[$tr.data('index')];
                if (!rowData || isRowLocked(rowData)) return;
                const isDien = $input.hasClass('in-dien-moi');
                const $box = $tr.find(isDien ? '.dn-anomaly-dien' : '.dn-anomaly-nuoc');
                const timerKey = rowData.phongTroId + (isDien ? 'd' : 'n');
                clearTimeout(anomalyTimers[timerKey]);
                // Kiểm bất thường của server tính theo chỉ số cũ đã lưu, không theo chỉ số đầu kỳ đang nhập: bỏ qua ở kỳ bắt đầu.
                if (rowData.coTheBatDauTheoDoi && isBatDau(rowData)) { $box.hide().text(''); return; }

                const raw = $input.val();
                if (raw === '' || isNaN(parseFloat(raw))) { $box.hide().text(''); return; }

                anomalyTimers[timerKey] = setTimeout(function () {
                    const query = { phongTroId: rowData.phongTroId, thang: $('#filterThang').val(), nam: $('#filterNam').val() };
                    query[isDien ? 'chiSoDienMoi' : 'chiSoNuocMoi'] = raw;
                    $.get('/DienNuoc/KiemTraBatThuong', query).done(function (res) {
                        // Bỏ qua kết quả cũ nếu ô đã đổi trong lúc chờ.
                        if ($input.val() !== raw) return;
                        const w = isDien ? res.dien : res.nuoc;
                        const fmt = function (n) { return Number(n).toLocaleString('vi-VN', { maximumFractionDigits: 3 }); };
                        const cuVal = parseFloat($tr.find(isDien ? '.in-dien-cu' : '.in-nuoc-cu').val());
                        const moiVal = parseFloat(raw);
                        if (w && w.moTa) {
                            // Chan/Do: đỏ; Vang: vàng. Gợi ý chỉ hiện dạng chữ, sửa nhanh nằm ở modal ảnh chỉ số.
                            // Bỏ tiền tố "Điện: "/"Nước: " vì cột đã ghi rõ; câu ngắn để vừa ô.
                            let text = w.moTa.replace(/^(Điện|Nước):\s*/, '');
                            text = text.charAt(0).toUpperCase() + text.slice(1);
                            if (w.chiSoGoiY !== null && w.chiSoGoiY !== undefined) {
                                text += '. Gợi ý: ' + fmt(w.chiSoGoiY);
                                if (w.sanLuongTheoGoiY !== null && w.sanLuongTheoGoiY !== undefined) {
                                    text += ' (tiêu thụ ' + fmt(w.sanLuongTheoGoiY) + ')';
                                }
                            }
                            if (w.mucDo === 'Chan') {
                                text += '. Đổi đồng hồ hoặc quay vòng: mở ảnh đồng hồ.';
                            }
                            $box.removeClass('text-secondary text-warning text-danger')
                                .addClass(w.mucDo === 'Vang' ? 'text-warning' : 'text-danger')
                                .text(text).show();
                            // Cảnh báo đỏ đã nói rõ lỗi, ẩn dòng "Mới phải ≥ cũ" để khỏi lặp.
                            if (w.mucDo !== 'Vang') $input.siblings('.invalid-feedback').hide();
                        } else if (!isNaN(cuVal) && !isNaN(moiVal) && moiVal === cuVal) {
                            // Hợp lệ nhưng tiêu thụ bằng 0: chỉ nhắc, không bắt ghi chú.
                            $box.removeClass('text-secondary text-danger').addClass('text-warning')
                                .text('Tiêu thụ bằng 0, hãy kiểm tra đồng hồ có kẹt số hoặc ảnh có phải ảnh cũ không.').show();
                        } else {
                            $box.hide().text('');
                        }
                    }).fail(function (xhr) {
                        if ($input.val() !== raw) return;
                        console.warn('Không kiểm tra được chỉ số bất thường', xhr.status);
                        $box.removeClass('text-warning text-danger').addClass('text-secondary')
                            .text('Không kiểm tra được chỉ số bất thường. Hệ thống vẫn kiểm lại khi lưu.').show();
                    });
                }, 400);
            });

            // Chốt: gom đúng các hàng cần chốt, kiểm tra từng hàng, rồi gửi một giao dịch duy nhất (một phòng lỗi thì cả nhóm hủy)
            function collectPayload($rows) {
                const danhSachPhong = [];
                let ok = true;

                $rows.each(function () {
                    const $tr = $(this);
                    const index = $tr.data('index');
                    if (index === undefined) return;

                    const rowData = currentData[index];
                    if (isRowLocked(rowData)) return;
                    const batDau = rowData.coTheBatDauTheoDoi && isBatDau(rowData);

                    const dienCu = parseFloat($tr.find('.in-dien-cu').val()) || 0;
                    const dienMoi = parseFloat($tr.find('.in-dien-moi').val()) || 0;
                    const nuocCu = parseFloat($tr.find('.in-nuoc-cu').val()) || 0;
                    const nuocMoi = parseFloat($tr.find('.in-nuoc-moi').val()) || 0;

                    if (batDau) {
                        const rawDienCu = $tr.find('.in-dien-cu').val();
                        const rawNuocCu = $tr.find('.in-nuoc-cu').val();
                        if (rawDienCu === '' || rawNuocCu === '' || dienCu < 0 || nuocCu < 0) {
                            Swal.fire({ icon: 'error', title: 'Thiếu chỉ số đầu kỳ', text: `Phòng ${rowData.tenPhong}: bắt đầu theo dõi thì phải nhập chỉ số điện và nước đầu kỳ, không âm.` });
                            $tr.find(rawDienCu === '' || dienCu < 0 ? '.in-dien-cu' : '.in-nuoc-cu').addClass('is-invalid').focus();
                            ok = false;
                            return false;
                        }
                    }

                    if (dienMoi < 0 || nuocMoi < 0) {
                        Swal.fire({ icon: 'error', title: 'Chỉ số không hợp lệ', text: `Phòng ${rowData.tenPhong}: Chỉ số điện/nước mới không được âm.` });
                        ok = false;
                        return false;
                    }

                    if (dienMoi < dienCu) {
                        Swal.fire({ icon: 'error', title: 'Chỉ số điện sai lệch', text: `Phòng ${rowData.tenPhong}: Chỉ số điện mới (${dienMoi}) không được nhỏ hơn chỉ số điện cũ (${dienCu}). Mở modal ảnh chỉ số để dùng thao tác đổi đồng hồ hoặc quay vòng.` });
                        $tr.find('.in-dien-moi').addClass('is-invalid');
                        ok = false;
                        return false;
                    }

                    if (nuocMoi < nuocCu) {
                        Swal.fire({ icon: 'error', title: 'Chỉ số nước sai lệch', text: `Phòng ${rowData.tenPhong}: Chỉ số nước mới (${nuocMoi}) không được nhỏ hơn chỉ số nước cũ (${nuocCu}). Mở modal ảnh chỉ số để dùng thao tác đổi đồng hồ hoặc quay vòng.` });
                        $tr.find('.in-nuoc-moi').addClass('is-invalid');
                        ok = false;
                        return false;
                    }

                    const isOfficialDien = rowData.coAnhDienChinhThuc && (rowData.giaTriDienXacNhanTuAnh != null ? dienMoi === rowData.giaTriDienXacNhanTuAnh : dienMoi === dienCu);
                    const isOfficialNuoc = rowData.coAnhNuocChinhThuc && (rowData.giaTriNuocXacNhanTuAnh != null ? nuocMoi === rowData.giaTriNuocXacNhanTuAnh : nuocMoi === nuocCu);

                    danhSachPhong.push({
                        dichVuDienNuocCuaPhongId: rowData.dichVuDienNuocCuaPhongId,
                        phongTroId: rowData.phongTroId,
                        dienMode: isOfficialDien ? 1 : 2,
                        nuocMode: isOfficialNuoc ? 1 : 2,
                        chiSoDienCu: dienCu,
                        chiSoDienMoi: dienMoi,
                        chiSoNuocCu: nuocCu,
                        chiSoNuocMoi: nuocMoi,
                        isOfficialDien: isOfficialDien,
                        isOfficialNuoc: isOfficialNuoc,
                        batDauTheoDoi: batDau,
                        tenPhong: rowData.tenPhong
                    });
                });

                return ok ? danhSachPhong : null;
            }

            function setChotBusy(busy) {
                $('#btnSaveData, #btnSaveDataSticky, .btn-chot-phong, #btnCancelChanges').prop('disabled', busy);
                $('#btnSaveDataSticky').toggleClass('btn-loading', busy);
            }

            function runChot($rows) {
                const items = collectPayload($rows);
                if (items === null) return;

                if (items.length === 0) {
                    Swal.fire({
                        icon: 'info',
                        title: 'Chưa có phòng nào để chốt',
                        text: 'Nhập chỉ số mới cho phòng cần chốt, hoặc đánh dấu chọn phòng rồi chốt.'
                    });
                    return;
                }

                const thang = parseInt($('#filterThang').val());
                const nam = parseInt($('#filterNam').val());
                const names = roomNames($rows);
                const single = items.length === 1;

                const roomsNeedingReason = items.filter(i => !i.isOfficialDien || !i.isOfficialNuoc);
                const hasManual = roomsNeedingReason.length > 0;
                const startRooms = items.filter(i => i.batDauTheoDoi);
                const startNoteHtml = startRooms.length > 0
                    ? `<div class="alert alert-info text-start small mb-3">Bắt đầu theo dõi từ kỳ này: ${escapeHtml(startRooms.map(r => r.tenPhong).join(', '))}. Chỉ số cũ lấy theo số đầu kỳ bạn đã nhập, các tháng trước coi như đã tính ngoài hệ thống.</div>`
                    : '';

                let title = single ? `Chốt phòng ${escapeHtml(names[0])}?` : `Chốt ${items.length} phòng?`;
                let confirmText = single ? 'Chốt phòng' : 'Chốt nhóm';

                let swalConfig = {
                    icon: 'question',
                    title: title,
                    showCancelButton: true,
                    confirmButtonText: confirmText,
                    cancelButtonText: 'Xem lại',
                    focusConfirm: false
                };

                if (!hasManual) {
                    const plainText = single
                        ? `Chốt chỉ số điện và nước tháng ${thang}/${nam} của phòng ${names[0]}. Các phòng khác không bị ảnh hưởng.`
                        : `Chốt chỉ số tháng ${thang}/${nam} cho: ${names.join(', ')}. Nếu một phòng không hợp lệ, cả nhóm sẽ không được chốt.`;
                    if (startNoteHtml) {
                        swalConfig.html = startNoteHtml + `<div>${escapeHtml(plainText)}</div>`;
                    } else {
                        swalConfig.text = plainText;
                    }
                } else {
                    const defaultReason = 'Nhân viên ghi số trực tiếp tại phòng';
                    const manualRoomNames = roomsNeedingReason.map(r => r.tenPhong).join(', ');
                    const hintHtml = single
                        ? `Phòng <strong>${escapeHtml(names[0])}</strong> có chỉ số điều chỉnh nhập tay.`
                        : `Có <strong>${roomsNeedingReason.length}/${items.length}</strong> phòng có chỉ số nhập tay (${escapeHtml(manualRoomNames)}).`;

                    swalConfig.html = startNoteHtml + `
                        <div class="text-secondary mb-3 small">
                            ${hintHtml} Vui lòng xác nhận lý do ghi nhận:
                        </div>
                        <div class="text-start">
                            <label class="form-label fw-bold mb-2">Lý do nhập tay:</label>
                            <div class="d-flex flex-wrap gap-1 mb-2" id="swalReasonChips">
                                <button type="button" class="btn btn-sm btn-outline-primary active chip-reason" data-val="Nhân viên ghi số trực tiếp tại phòng">Ghi trực tiếp</button>
                                <button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="Khách thuê chưa gửi ảnh đồng hồ">Khách chưa gửi ảnh</button>
                                <button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="Ảnh đồng hồ mờ / khó nhận diện">Ảnh mờ / khó đọc</button>
                                <button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="Đồng hồ mới thay / điều chỉnh công tơ">Thay đồng hồ</button>
                                <button type="button" class="btn btn-sm btn-outline-secondary chip-reason" data-val="">Khác</button>
                            </div>
                            <input type="text" id="swalReasonInput" class="form-control" placeholder="Nhập lý do điều chỉnh..." value="${defaultReason}" maxlength="250">
                        </div>
                    `;

                    swalConfig.didOpen = () => {
                        const $chips = $('#swalReasonChips .chip-reason');
                        const $input = $('#swalReasonInput');

                        $chips.on('click', function () {
                            $chips.removeClass('btn-outline-primary active').addClass('btn-outline-secondary');
                            $(this).removeClass('btn-outline-secondary').addClass('btn-outline-primary active');

                            const val = $(this).data('val');
                            $input.val(val);
                            if (!val) {
                                $input.focus().select();
                            }
                        });

                        $input.on('input', function () {
                            const currentVal = $(this).val();
                            let matched = false;
                            $chips.each(function () {
                                if ($(this).data('val') === currentVal) {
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
                    };

                    swalConfig.preConfirm = () => {
                        const reason = $('#swalReasonInput').val().trim();
                        if (!reason) {
                            Swal.showValidationMessage('Vui lòng nhập lý do nhập tay cho chỉ số.');
                            return false;
                        }
                        return reason;
                    };
                }

                Swal.fire(swalConfig).then((result) => {
                    if (!result.isConfirmed) return;

                    const reason = result.value || 'Nhân viên ghi số trực tiếp tại phòng';
                    const payloadItems = items.map(item => ({
                        dichVuDienNuocCuaPhongId: item.dichVuDienNuocCuaPhongId,
                        phongTroId: item.phongTroId,
                        dienMode: item.dienMode,
                        nuocMode: item.nuocMode,
                        chiSoDienCu: item.chiSoDienCu,
                        chiSoDienMoi: item.chiSoDienMoi,
                        chiSoNuocCu: item.chiSoNuocCu,
                        chiSoNuocMoi: item.chiSoNuocMoi,
                        lyDoNhapThuCongDien: item.isOfficialDien ? null : reason,
                        lyDoNhapThuCongNuoc: item.isOfficialNuoc ? null : reason,
                        batDauTheoDoi: item.batDauTheoDoi,
                        chiSoDienDauKy: item.batDauTheoDoi ? item.chiSoDienCu : null,
                        chiSoNuocDauKy: item.batDauTheoDoi ? item.chiSoNuocCu : null
                    }));

                    setChotBusy(true);
                    $.ajax({
                        url: '/DienNuoc/SaveChotDienNuoc',
                        type: 'POST',
                        contentType: 'application/json',
                        data: JSON.stringify({
                            chiNhanhId: parseInt($('#filterChiNhanh').val()),
                            thang: thang,
                            nam: nam,
                            danhSachPhong: payloadItems
                        }),
                        success: function (res) {
                            showSuccess(res.message);
                            refreshRooms(items.map(i => i.phongTroId));
                        },
                        error: function (xhr) {
                            // Giữ nguyên các hàng và lựa chọn để người dùng sửa phòng lỗi rồi chốt lại
                            showError(xhr.responseJSON?.message || 'Có lỗi xảy ra khi chốt chỉ số.');
                        },
                        complete: function () {
                            setChotBusy(false);
                        }
                    });
                });
            }

            // Chốt tất cả: các phòng đã có chỉ số mới hoặc ảnh chính thức; phòng chưa nhập gì và phòng đã chốt không đổi thì bỏ qua
            function chotAll() {
                if (currentData.length === 0) return;

                const $rows = allRowNodes().filter(function () {
                    const rowData = currentData[$(this).data('index')];
                    if (!rowData || isRowLocked(rowData)) return false;
                    if (rowHasChanges($(this))) return true;
                    if (rowData.isDaChot) return false;
                    return !!(rowData.coAnhDienChinhThuc || rowData.coAnhNuocChinhThuc);
                });

                runChot($rows);
            }

            $('#btnSaveData').on('click', chotAll);

            $('#btnSaveDataSticky').on('click', function () {
                runChot($('#stickyActionBar').attr('data-mode') === 'selection' ? selectedRows() : changedRows());
            });

            $('#tbodyDienNuoc').on('click', '.btn-chot-phong', function () {
                runChot($(this).closest('tr'));
            });
        });
