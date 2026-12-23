(() => {
    const root = document.querySelector('.expense-page');
    if (!root) return;

    const baseUrl = root.dataset.url.replace(/\/$/, '');
    const token = document.querySelector('#expenseTokenForm input[name="__RequestVerificationToken"]').value;
    const modalElement = document.getElementById('expenseModal');
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
    const form = document.getElementById('expenseForm');
    const roomSelect = document.getElementById('expenseRoom');
    $('#expenseBranch').select2({ width: '100%', minimumResultsForSearch: 6 });
    $('#expenseCategory').select2({ width: '100%', minimumResultsForSearch: 6 });
    // Người dùng thấy dd/MM/yyyy HH:mm; ô gốc giữ dạng gửi lên server.
    const datePicker = flatpickr('#expenseDate', {
        enableTime: true, time_24hr: true, dateFormat: 'Y-m-d\\TH:i',
        altInput: true, altFormat: 'd/m/Y H:i',
        locale: flatpickr.l10ns.vn
    });
    // Nhãn trỏ tới ô người dùng thật sự thấy: trên điện thoại flatpickr dùng ô ngày giờ của máy.
    (datePicker.mobileInput || datePicker.altInput).id = 'expenseDateText';
    const allRooms = Array.from(roomSelect.options).slice(1).map(option => ({
        value: option.value, text: option.textContent, branch: option.dataset.branch
    }));
    const money = window.formatVND;
    const safe = window.escapeHtml;

    function dateInput(utc) {
        const date = utc ? new Date(utc) : new Date();
        const parts = Object.fromEntries(new Intl.DateTimeFormat('en-GB', {
            timeZone: 'Asia/Ho_Chi_Minh', year: 'numeric', month: '2-digit', day: '2-digit',
            hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
        }).formatToParts(date).map(part => [part.type, part.value]));
        return `${parts.year}-${parts.month}-${parts.day}T${parts.hour}:${parts.minute}`;
    }

    // dd/MM/yyyy HH:mm như ô ngày chi và các màn khác (Intl vi-VN mặc định đặt giờ trước ngày).
    function dateText(utc) {
        if (!utc) return '—';
        const [ngay, gio] = dateInput(utc).split('T');
        return `${ngay.split('-').reverse().join('/')} ${gio}`;
    }

    function setExpenseDate(utc) {
        datePicker.set('maxDate', `${dateInput().slice(0, 10)}T23:59`);
        datePicker.setDate(dateInput(utc), false, 'Y-m-d\\TH:i');
    }

    function filters() {
        const [nam, thang] = (document.getElementById('expenseMonth').value || '').split('-');
        return {
            chiNhanhId: document.getElementById('expenseBranch').value || 0,
            nam: nam || 0, thang: thang || 0,
            danhMuc: document.getElementById('expenseCategory').value,
            tuKhoa: document.getElementById('expenseSearch').value.trim(),
            hienPhieuHuy: document.getElementById('expenseShowVoided').checked
        };
    }

    async function json(url, options) {
        const response = await fetch(url, options);
        const body = await response.json().catch(() => ({}));
        if (!response.ok) throw new Error(body.message || 'Không tải được dữ liệu. Vui lòng thử lại.');
        return body;
    }

    function notify(message, error = false) {
        if (window.Swal) Swal.fire({ icon: error ? 'error' : 'success', text: message, timer: error ? undefined : 2500 });
        else window.alert(message);
    }

    function updateRooms(selected = '') {
        const branch = document.getElementById('expenseFormBranch').value;
        roomSelect.replaceChildren(new Option('Không gắn phòng', ''));
        allRooms.filter(room => room.branch === branch).forEach(room =>
            roomSelect.add(new Option(room.text, room.value)));
        roomSelect.value = selected;
    }

    let editingId = null;
    function openForm(detail) {
        editingId = detail?.phieuChiId ?? null;
        form.reset();
        // form.reset() không xóa ô ẩn: phải tự xóa, nếu không phiếu thường bị gắn vào sự cố vừa mở trước đó.
        document.getElementById('expenseIncidentId').value = detail?.yeuCauSuCoId || '';
        document.getElementById('expenseModalTitle').textContent = editingId ? 'Sửa phiếu chi' : 'Ghi phiếu chi';
        document.getElementById('expenseSave').textContent = editingId ? 'Lưu thay đổi' : 'Lưu phiếu chi';
        document.getElementById('expenseReasonBox').classList.toggle('d-none', !editingId);
        document.getElementById('expenseReason').required = !!editingId;
        setExpenseDate(detail?.ngayChiUtc);
        document.getElementById('expenseFormBranch').value = detail?.chiNhanhId || (Number(document.getElementById('expenseBranch').value) || '');
        updateRooms(detail?.phongTroId || '');
        if (detail) {
            document.getElementById('expenseFormCategory').value = detail.danhMuc;
            document.getElementById('expenseAmount').value = detail.soTien;
            document.getElementById('expenseMethod').value = detail.hinhThucChi;
            document.getElementById('expenseDescription').value = detail.noiDung || '';
        }
        modal.show();
    }

    const table = $('#expenseTable').DataTable({
        processing: true, serverSide: true, searching: false, ordering: false, pageLength: 10,
        autoWidth: false,
        language: { url: window.dataTablesViUrl, emptyTable: 'Không có phiếu chi nào khớp bộ lọc.', processing: 'Đang tải phiếu chi…' },
        ajax: {
            url: `${baseUrl}/DuLieu`, type: 'POST',
            data: data => Object.assign(data, filters(), { __RequestVerificationToken: token })
        },
        createdRow: (row, data) => { if (data.isDeleted) row.classList.add('expense-voided'); },
        columns: [
            { data: 'maPhieu', render: value => `<strong>${safe(value)}</strong>` },
            { data: 'ngayChiUtc', render: value => safe(dateText(value)) },
            { data: null, render: row => `${safe(row.tenChiNhanh)}${row.soPhong ? `<br><span class="text-secondary">Phòng ${safe(row.soPhong)}</span>` : ''}` },
            { data: 'danhMucText', render: value => `<span class="badge bg-azure-lt">${safe(value)}</span>` },
            { data: 'noiDung', render: (value, type, row) => `<span class="expense-content">${safe(value)}</span>${row.isDeleted ? `<br><small class="text-danger">Đã hủy: ${safe(row.lyDoHuy)}</small>` : ''}${row.anhChungTuUrl ? ` <a href="${safe(row.anhChungTuUrl)}" target="_blank" rel="noopener" aria-label="Xem ảnh chứng từ"><i class="ti ti-photo" aria-hidden="true"></i></a>` : ''}` },
            { data: 'soTien', className: 'text-end', render: value => `<span class="expense-money">${money(value)}</span>` },
            { data: 'hinhThucChiText', render: value => safe(value) },
            { data: 'nguoiTao', render: value => safe(value) },
            { data: null, className: 'text-end expense-actions', render: row => row.coTheSua ?
                `<button type="button" class="btn btn-sm btn-outline-primary" data-edit="${row.phieuChiId}">Sửa</button><button type="button" class="btn btn-sm btn-outline-danger" data-void="${row.phieuChiId}">Hủy</button>` : '—' }
        ]
    });

    async function refreshTotals() {
        try {
            const data = await json(`${baseUrl}/Tong?${new URLSearchParams(filters())}`);
            document.getElementById('expenseTotal').textContent = money(data.tongTien);
            document.getElementById('expenseCount').textContent = new Intl.NumberFormat('vi-VN').format(data.soPhieu);
        } catch (error) { notify(error.message, true); }
    }

    async function refreshIncidents() {
        const body = document.getElementById('expenseIncidents');
        try {
            const branch = document.getElementById('expenseBranch').value || 0;
            const rows = await json(`${baseUrl}/GoiYSuCo?chiNhanhId=${encodeURIComponent(branch)}`);
            document.getElementById('expenseIncidentCount').textContent = rows.length;
            body.innerHTML = rows.length ? rows.map(row => `<tr>
                <td>${safe(row.soPhong)}<br><small class="text-secondary">${safe(row.tenChiNhanh)}</small></td>
                <td>${safe(row.tieuDe)}${row.khachTraQuaHoaDon ? '<br><span class="badge bg-blue-lt">Khách trả qua hóa đơn</span>' : ''}</td>
                <td>${safe(dateText(row.ngayXuLyUtc))}</td><td class="text-end">${money(row.chiPhiSuaChua)}</td>
                <td class="text-end"><button type="button" class="btn btn-sm btn-outline-primary" data-incident="${row.yeuCauSuCoId}" data-branch="${row.chiNhanhId}" data-room="${row.phongTroId}" data-amount="${row.chiPhiSuaChua}" data-date="${safe(row.ngayXuLyUtc || '')}" data-title="${safe(row.tieuDe)}">Ghi phiếu chi</button></td>
            </tr>`).join('') : '<tr><td colspan="5" class="text-secondary">Không có sự cố nào cần ghi chi phí.</td></tr>';
        } catch (error) { body.innerHTML = `<tr><td colspan="5" class="text-danger">${safe(error.message)}</td></tr>`; }
    }

    function refresh() { table.ajax.reload(); refreshTotals(); refreshIncidents(); }
    // Select2 chỉ phát sự kiện change của jQuery, addEventListener không nhận được.
    $('#expenseBranch, #expenseMonth, #expenseCategory, #expenseShowVoided').on('change', refresh);
    let searchTimer;
    document.getElementById('expenseSearch').addEventListener('input', () => {
        clearTimeout(searchTimer); searchTimer = setTimeout(refresh, 300);
    });
    document.getElementById('expenseFormBranch').addEventListener('change', () => updateRooms());
    document.getElementById('expenseAdd').addEventListener('click', () => openForm());

    root.addEventListener('click', async event => {
        const edit = event.target.closest('[data-edit]');
        const voidButton = event.target.closest('[data-void]');
        const incident = event.target.closest('[data-incident]');
        if (edit) {
            try { openForm(await json(`${baseUrl}/ChiTiet/${edit.dataset.edit}`)); }
            catch (error) { notify(error.message, true); }
        }
        if (incident) {
            openForm();
            document.getElementById('expenseFormBranch').value = incident.dataset.branch;
            updateRooms(incident.dataset.room);
            document.getElementById('expenseFormCategory').value = '1';
            document.getElementById('expenseAmount').value = incident.dataset.amount;
            setExpenseDate(incident.dataset.date);
            document.getElementById('expenseDescription').value = `Sửa chữa: ${incident.dataset.title}`;
            document.getElementById('expenseIncidentId').value = incident.dataset.incident;
        }
        if (voidButton) {
            const answer = window.Swal ? await Swal.fire({ title: 'Hủy phiếu chi', input: 'textarea', inputLabel: 'Lý do hủy', inputValidator: value => !value?.trim() && 'Vui lòng nhập lý do hủy.', showCancelButton: true, confirmButtonText: 'Hủy phiếu', cancelButtonText: 'Đóng', confirmButtonColor: '#c73e48' }) : { value: window.prompt('Lý do hủy phiếu chi') };
            if (!answer.value?.trim()) return;
            const data = new FormData(); data.append('lyDoHuy', answer.value.trim()); data.append('__RequestVerificationToken', token);
            try { const result = await json(`${baseUrl}/Huy/${voidButton.dataset.void}`, { method: 'POST', body: data }); notify(result.message); refresh(); }
            catch (error) { notify(error.message, true); }
        }
    });

    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (!form.reportValidity()) return;
        const file = document.getElementById('expenseProof').files[0];
        if (file && file.size > 5 * 1024 * 1024) { notify('Ảnh chứng từ không được quá 5 MB.', true); return; }
        const save = document.getElementById('expenseSave');
        const data = new FormData(form); data.append('__RequestVerificationToken', token);
        save.disabled = true;
        try {
            const action = editingId ? `Sua/${editingId}` : 'Tao';
            const result = await json(`${baseUrl}/${action}`, { method: 'POST', body: data });
            modal.hide(); notify(result.message); refresh();
        } catch (error) { notify(error.message, true); }
        finally { save.disabled = false; }
    });

    refreshTotals(); refreshIncidents();
})();
