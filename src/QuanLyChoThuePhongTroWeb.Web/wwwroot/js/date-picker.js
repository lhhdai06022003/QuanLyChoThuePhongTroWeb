(() => {
    'use strict';

    const nativeFields = 'input[type="date"], input[type="datetime-local"], input[type="month"]';
    const localizedField = 'input[data-date-picker-source]';
    const months = Array.from({ length: 12 }, (_, index) => 'Tháng ' + (index + 1));
    const vietnamese = {
        ...flatpickr.l10ns.vn,
        months: { ...flatpickr.l10ns.vn.months, longhand: months },
        yearAriaLabel: 'Năm',
        monthAriaLabel: 'Tháng',
        hourAriaLabel: 'Giờ',
        minuteAriaLabel: 'Phút',
        scrollTitle: 'Cuộn để thay đổi',
        toggleTitle: 'Bấm để đổi buổi',
        time_24hr: true
    };
    flatpickr.l10ns.vn = vietnamese;
    flatpickr.localize(vietnamese);
    flatpickr.setDefaults({
        ariaDateFormat: 'd F Y',
        disableMobile: true,
        onOpen: (_, __, picker) => {
            const monthOnly = picker.config.dateFormat === 'Y-m';
            picker.prevMonthNav?.setAttribute('aria-label', monthOnly ? 'Năm trước' : 'Tháng trước');
            picker.nextMonthNav?.setAttribute('aria-label', monthOnly ? 'Năm sau' : 'Tháng sau');
        }
    });

    function addActions(picker, monthOnly) {
        const footer = document.createElement('div');
        footer.className = 'date-picker-actions';
        const clear = document.createElement('button');
        clear.type = 'button';
        clear.textContent = 'Xóa';
        const today = document.createElement('button');
        today.type = 'button';
        today.textContent = monthOnly ? 'Tháng này' : 'Hôm nay';
        const getToday = () => {
            const now = new Date();
            return monthOnly ? new Date(now.getFullYear(), now.getMonth(), 1) : now;
        };
        picker.config.onOpen.push(() => { today.disabled = !picker.isEnabled(getToday()); });
        function close() {
            picker.altInput.focus({ preventScroll: true });
            picker.close();
        }
        clear.addEventListener('click', () => {
            picker.clear();
            close();
        });
        today.addEventListener('click', () => {
            picker.setDate(getToday(), true);
            close();
        });
        footer.append(clear, today);
        picker.calendarContainer.append(footer);
    }

    function init(input) {
        if (input._flatpickr) return input._flatpickr;
        const type = input.type;
        const monthOnly = type === 'month';
        const dateTime = type === 'datetime-local';
        const labels = Array.from(input.labels || []);
        const dateFormat = monthOnly ? 'Y-m' : dateTime ? 'Y-m-d\\TH:i' : 'Y-m-d';
        const altFormat = monthOnly ? 'm/Y' : dateTime ? 'd/m/Y H:i' : 'd/m/Y';
        const requiredMessage = monthOnly ? 'Vui lòng chọn tháng.' : dateTime
            ? 'Vui lòng chọn ngày và giờ.'
            : 'Vui lòng chọn ngày.';
        const options = {
            altInput: true,
            altFormat,
            dateFormat,
            allowInput: true,
            enableTime: dateTime,
            time_24hr: true,
            minuteIncrement: 1,
            static: Boolean(input.closest('.modal')),
            minDate: input.min || undefined,
            maxDate: input.max || undefined,
            onReady: (_, __, picker) => {
                const visible = picker.altInput;
                visible.placeholder ||= monthOnly ? 'MM/YYYY' : dateTime ? 'DD/MM/YYYY HH:mm' : 'DD/MM/YYYY';
                if (input.id) {
                    visible.id = input.id + 'Text';
                    for (const label of labels) label.htmlFor = visible.id;
                }
                for (const name of ['aria-label', 'aria-labelledby', 'aria-describedby']) {
                    if (input.hasAttribute(name)) visible.setAttribute(name, input.getAttribute(name));
                }
                if (visible.required) {
                    visible.addEventListener('invalid', () => {
                        if (visible.validity.valueMissing) visible.setCustomValidity(requiredMessage);
                    });
                    visible.addEventListener('input', () => visible.setCustomValidity(''));
                }
                addActions(picker, monthOnly);
            },
            onChange: (_, __, picker) => picker.altInput.setCustomValidity('')
        };
        if (monthOnly) options.plugins = [new monthSelectPlugin({ dateFormat, altFormat })];
        input.dataset.datePickerSource = '';
        return flatpickr(input, options);
    }

    function eachField(node, selector, apply) {
        if (node.nodeType !== Node.ELEMENT_NODE) return;
        if (node.matches(selector)) apply(node);
        node.querySelectorAll(selector).forEach(apply);
    }

    eachField(document.body, nativeFields, init);
    const observer = new MutationObserver(records => {
        for (const record of records) {
            for (const node of record.removedNodes) {
                if (!node.isConnected) {
                    eachField(node, localizedField, input => {
                        if (input.isConnected) return;
                        delete input.dataset.datePickerSource;
                        input._flatpickr?.destroy();
                        delete input._flatpickr;
                    });
                }
            }
            for (const node of record.addedNodes) {
                if (node.isConnected) eachField(node, nativeFields, init);
            }
        }
    });
    observer.observe(document.body, { childList: true, subtree: true });

    window.TroDatePicker = {
        setValue(input, value) {
            const picker = input._flatpickr;
            if (picker) {
                picker.setDate(value || '', false);
                picker.altInput?.setCustomValidity('');
            } else {
                input.value = value || '';
            }
        }
    };
})();
