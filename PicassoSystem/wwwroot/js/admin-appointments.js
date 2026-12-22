(() => {
    'use strict';
    const root = document.getElementById('appointments-calendar');
    if (!root) return;
    const t = window.picassoText;
    const locale = document.documentElement.lang === 'ar' ? 'ar-AE' : 'en';
    const find = id => document.getElementById(`appointment-${id}`);
    const grid = find('grid'), employee = find('employee'), dialog = find('confirm'), form = find('form');
    const deleteDialog = find('delete-confirm'), status = find('status');
    const offset = Number(root.dataset.utcOffsetMinutes) * 60000;
    const slotHeight = () => parseFloat(getComputedStyle(root).getPropertyValue('--appointment-slot-height')) || 28;
    const dayFormat = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
    const dateFormat = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
    // Takvim UTC tabanlı yerel saat temsilini kullanır; cihazın saat diliminden etkilenmez.
    const salonDate = instant => new Date(new Date(instant).getTime() + offset);
    const utcTime = date => new Date(date.getTime() - offset).toISOString();
    const startOfDay = date => new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), date.getUTCDate()));
    // Takvim bugünden başlar (bugün + 6 gün); geçmiş günler gösterilmez. Engel yalnızca arayüzdedir.
    const today = () => startOfDay(salonDate(new Date()));
    const isPast = date => date.getTime() < salonDate(new Date()).getTime();
    const dateKey = date => date.toISOString().slice(0, 10);
    const time = slot => `${String(Math.floor(slot / 2)).padStart(2, '0')}:${slot % 2 ? '30' : '00'}`;
    const clock = date => date.toISOString().slice(11, 16);
    let week = today(), appointments = [], selection = null, dragging = false;
    let editingId = null, focusSlot = null, loading = false, saving = false, loaded = false, requestVersion = 0;
    let pointerType = 'mouse', invalidDrag = false;
    function dayDate(day) { const date = new Date(week); date.setUTCDate(date.getUTCDate() + day); return date; }
    function slotDate(day, slot) { const date = dayDate(day); date.setUTCMinutes(slot * 30); return date; }
    function booked(day) {
        const start = dayDate(day).getTime(), end = dayDate(day + 1).getTime();
        return appointments.filter(item => salonDate(item.startsAt).getTime() < end && salonDate(item.endsAt).getTime() > start);
    }
    function layoutBookings(day) {
        const items = booked(day).sort((a, b) => new Date(a.startsAt) - new Date(b.startsAt) || a.id.localeCompare(b.id));
        const result = []; let group = [], laneEnds = [], groupEnd = 0;
        const finish = () => { group.forEach(entry => { entry.columns = laneEnds.length; result.push(entry); }); group = []; laneEnds = []; };
        // Aynı saatte farklı berberlerin randevuları birbirini kapatmadan yan yana görünür.
        items.forEach(item => {
            const start = new Date(item.startsAt).getTime(), end = new Date(item.endsAt).getTime();
            if (group.length && start >= groupEnd) finish();
            let lane = laneEnds.findIndex(value => value <= start);
            if (lane < 0) lane = laneEnds.length;
            laneEnds[lane] = end; group.push({ item, lane });
            groupEnd = Math.max(group.length === 1 ? 0 : groupEnd, end);
        });
        finish(); return result;
    }
    function free(day, start, end) {
        if (isPast(slotDate(day, start))) return false;
        if (!employee.value) return true;
        const from = slotDate(day, start).getTime(), to = slotDate(day, end).getTime();
        return !booked(day).some(item => from < salonDate(item.endsAt).getTime() && to > salonDate(item.startsAt).getTime());
    }
    function bounds() {
        const start = Math.min(selection.anchor, selection.end), end = Math.max(selection.anchor, selection.end) + 1;
        return end - start >= 2 ? { start, end } : start === 47 ? { start: 46, end: 48 } : { start, end: start + 2 };
    }
    function message(text, error = false) { status.textContent = text; status.classList.toggle('appointment-error', error); }
    function clear() { selection = null; dragging = false; invalidDrag = false; paint(); }
    function paint() {
        const range = selection ? bounds() : null;
        grid.querySelectorAll('.appointment-slot').forEach(button => {
            const selected = range && Number(button.dataset.day) === selection.day && Number(button.dataset.slot) >= range.start && Number(button.dataset.slot) < range.end;
            button.classList.toggle('is-selected', !!selected); button.setAttribute('aria-pressed', String(!!selected));
        });
    }
    function render() {
        clear(); grid.replaceChildren();
        const bookings = Array.from({ length: 7 }, (_, day) => layoutBookings(day));
        const columns = Math.max(1, ...bookings.flat().map(entry => entry.columns));
        grid.style.setProperty('--appointment-day-width', `${Math.max(112, columns * 100)}px`);
        find('week').textContent = `${dateFormat.format(week)} – ${dateFormat.format(dayDate(6))}`;
        grid.setAttribute('aria-busy', String(loading));
        find('prev').disabled = week.getTime() <= today().getTime();
        find('edit-date').min = dateKey(today());
        const corner = document.createElement('div'); corner.className = 'appointment-corner'; corner.textContent = 'UTC+4'; grid.append(corner);
        for (let day = 0; day < 7; day++) {
            const date = dayDate(day), heading = document.createElement('div');
            heading.className = 'appointment-day' + (dateKey(date) === dateKey(salonDate(new Date())) ? ' is-today' : '');
            const label = document.createElement('span'); label.textContent = dayFormat.format(date);
            const number = document.createElement('strong'); number.textContent = date.getUTCDate(); heading.append(label, number); grid.append(heading);
        }
        const hours = document.createElement('div'); hours.className = 'appointment-hours';
        for (let slot = 0; slot < 48; slot++) { const label = document.createElement('span'); label.textContent = slot % 2 ? '' : time(slot); hours.append(label); }
        grid.append(hours);
        for (let day = 0; day < 7; day++) {
            const column = document.createElement('div'); column.className = 'appointment-column'; column.dataset.day = day;
            for (let slot = 0; slot < 48; slot++) {
                const button = document.createElement('button'); button.type = 'button'; button.className = 'appointment-slot';
                button.dataset.day = day; button.dataset.slot = slot;
                button.disabled = !loaded || loading || !free(day, slot, slot + 1);
                button.setAttribute('aria-label', t("{0}, {1} to {2}", dateFormat.format(dayDate(day)), time(slot), time(slot + 1)));
                button.setAttribute('aria-pressed', 'false'); column.append(button);
            }
            bookings[day].forEach(({ item, lane, columns }) => {
                const start = Math.max(0, (salonDate(item.startsAt) - dayDate(day)) / 1800000);
                const end = Math.min(48, (salonDate(item.endsAt) - dayDate(day)) / 1800000);
                const block = document.createElement('button'); block.type = 'button'; block.className = 'appointment-block';
                block.dataset.id = item.id; block.style.top = `${start * slotHeight()}px`; block.style.height = `${(end - start) * slotHeight()}px`; block.disabled = loading || !loaded;
                block.style.left = `calc(${lane * 100 / columns}% + 3px)`; block.style.right = 'auto'; block.style.width = `calc(${100 / columns}% - 6px)`;
                const title = document.createElement('strong'); title.textContent = item.employeeName;
                const range = document.createElement('span'); range.textContent = `${clock(salonDate(item.startsAt))} – ${clock(salonDate(item.endsAt))}`;
                const hint = document.createElement('small'); hint.textContent = t("Edit / Delete"); block.append(title, range);
                const customer = [item.customerName, item.customerPhone].filter(Boolean).join(' · ');
                if (customer) { const info = document.createElement('span'); info.textContent = customer; block.append(info); }
                block.append(hint);
                block.title = [item.employeeName, range.textContent, customer].filter(Boolean).join(' · ');
                block.setAttribute('aria-label', t("Manage appointment, {0}, {1}, {2}", item.employeeName, dateFormat.format(dayDate(day)), range.textContent)); column.append(block);
            });
            grid.append(column);
        }
    }
    async function readResponse(response) {
        if (response.redirected || !(response.headers.get('content-type') || '').includes('application/json'))
            throw new Error(t("Your session may have expired. Refresh the page and sign in again."));
        const data = await response.json();
        if (!response.ok) throw new Error(data.message || t("The request could not be completed. Please try again.")); return data;
    }
    async function load(successMessage) {
        const version = ++requestVersion; appointments = []; loaded = false;
        loading = true; render(); message(t("Loading appointments…"));
        const url = new URL(root.dataset.weekUrl, window.location.origin);
        url.search = new URLSearchParams({ employeeId: employee.value, startsAt: utcTime(week), endsAt: utcTime(dayDate(7)) });
        try {
            const data = await readResponse(await fetch(url, { cache: 'no-store', headers: { Accept: 'application/json' } }));
            if (version !== requestVersion) return;
            appointments = data; loaded = true;
            message(successMessage || t("Select a time first, then choose a barber. The barber filter is optional."));
        } catch (error) { if (version === requestVersion) message(error.message + ' ' + t("Use Today or the period controls to retry."), true); }
        finally { if (version === requestVersion) { loading = false; render(); } }
    }
    function extend(day, slot) {
        if (!selection || day !== selection.day) { invalidDrag = true; return false; }
        selection.end = slot; const range = bounds(); invalidDrag = !free(day, range.start, range.end); paint();
        message(invalidDrag ? t("This selection overlaps an appointment. Choose a free time.") : t("{0} · {1} – {2} · Release to continue.", dateFormat.format(dayDate(day)), time(range.start), time(range.end)), invalidDrag);
        return !invalidDrag;
    }
    function inputDates() {
        const date = find('edit-date').value, start = find('edit-start').value, end = find('edit-end').value;
        if (!date || !start || !end) return null;
        const startsAt = new Date(`${date}T${start}:00Z`), endsAt = new Date(`${date}T${end}:00Z`);
        if (find('edit-next-day').checked) endsAt.setUTCDate(endsAt.getUTCDate() + 1);
        return Number.isFinite(startsAt.getTime()) && Number.isFinite(endsAt.getTime()) ? { startsAt, endsAt } : null;
    }
    function summary() {
        const dates = inputDates();
        find('confirm-summary').textContent = dates ? `${dateFormat.format(dates.startsAt)} · ${clock(dates.startsAt)} – ${clock(dates.endsAt)}${find('edit-next-day').checked ? ' ' + t("(next day)") : ''} · ${t("{0} hours", (dates.endsAt - dates.startsAt) / 3600000)} · ${t("Abu Dhabi (UTC+4)")}` : '';
    }
    function openEditor(start, end, item = null) {
        editingId = item?.id || null; form.reset(); find('form-error').textContent = '';
        form.querySelectorAll('input, select').forEach(control => control.setCustomValidity(''));
        find('edit-employee').value = item?.employeeId || employee.value;
        find('edit-customer-name').value = item?.customerName || ''; find('edit-customer-phone').value = item?.customerPhone || '';
        find('edit-date').value = dateKey(start); find('edit-start').value = clock(start); find('edit-end').value = clock(end);
        find('edit-next-day').checked = dateKey(start) !== dateKey(end);
        const duration = (end - start) / 3600000;
        find('duration').value = Number.isInteger(duration) && duration >= 1 && duration <= 6 ? String(duration) : '';
        find('confirm-title').textContent = editingId ? t("Edit appointment") : t("Create appointment");
        find('save').textContent = editingId ? t("Save changes") : t("Create appointment");
        find('save').classList.toggle('action-save', !!editingId);
        find('save').classList.toggle('action-add', !editingId);
        find('delete').hidden = !editingId; summary(); dialog.showModal();
    }
    function confirmSelection() {
        if (!selection || invalidDrag) { clear(); return; }
        const range = bounds();
        if (!free(selection.day, range.start, range.end)) { message(t("Choose at least one free hour."), true); clear(); return; }
        openEditor(slotDate(selection.day, range.start), slotDate(selection.day, range.end));
    }
    function tap(button) {
        const day = Number(button.dataset.day), slot = Number(button.dataset.slot); focusSlot = button;
        if (!selection || selection.day !== day) {
            selection = { day, anchor: slot, end: slot }; paint(); message(t("Start selected. Tap the last slot to include. Minimum duration: 1 hour."));
        } else if (extend(day, slot)) confirmSelection();
    }
    grid.addEventListener('pointerdown', event => {
        pointerType = event.pointerType; const button = event.target.closest('.appointment-slot');
        if (!button || button.disabled || event.pointerType !== 'mouse' || event.button !== 0) return;
        event.preventDefault(); focusSlot = button; button.focus({ preventScroll: true });
        selection = { day: Number(button.dataset.day), anchor: Number(button.dataset.slot), end: Number(button.dataset.slot) };
        dragging = true; extend(selection.day, selection.anchor);
    });
    // Blokların üzerinden geçerken de çakışma kontrolü sürer.
    grid.addEventListener('pointermove', event => {
        if (!dragging) return;
        const column = event.target.closest('.appointment-column'); if (!column) { invalidDrag = true; return; }
        const slot = Math.max(0, Math.min(47, Math.floor((event.clientY - column.getBoundingClientRect().top) / slotHeight())));
        extend(Number(column.dataset.day), slot);
        const viewport = root.querySelector('.appointment-scroll'), box = viewport.getBoundingClientRect();
        if (event.clientY > box.bottom - 36) viewport.scrollTop += 16; else if (event.clientY < box.top + 100) viewport.scrollTop -= 16;
    });
    document.addEventListener('pointerup', event => {
        if (!dragging || event.pointerType !== 'mouse') return; dragging = false;
        if (!event.target.closest('.appointment-column')) { clear(); return; } confirmSelection();
    });
    grid.addEventListener('click', event => {
        const block = event.target.closest('.appointment-block');
        if (block && !block.disabled) {
            const item = appointments.find(value => value.id === block.dataset.id); focusSlot = block; clear();
            openEditor(salonDate(item.startsAt), salonDate(item.endsAt), item); return;
        }
        const button = event.target.closest('.appointment-slot');
        if (button && !button.disabled && (event.detail === 0 || pointerType !== 'mouse')) tap(button);
    });
    document.addEventListener('keydown', event => { if (event.key === 'Escape' && !dialog.open) { clear(); message(t("Selection cleared.")); } });
    window.addEventListener('blur', () => { if (dragging) clear(); }); grid.addEventListener('pointercancel', clear);
    dialog.addEventListener('cancel', event => {
        if (saving) event.preventDefault();
        else message(t("Select free time to create. Click an appointment to edit or delete."));
    });
    deleteDialog.addEventListener('cancel', event => { if (saving) event.preventDefault(); });
    dialog.addEventListener('close', () => {
        clear();
        if (focusSlot?.isConnected) focusSlot.focus({ preventScroll: true });
    });
    root.querySelectorAll('[data-close-dialog]').forEach(button => button.addEventListener('click', () => {
        if (!saving) { message(t("Select free time to create. Click an appointment to edit or delete.")); dialog.close(); }
    }));
    ['edit-employee', 'edit-date', 'edit-start', 'edit-end', 'edit-next-day'].forEach(id => find(id).addEventListener('input', () => { find('duration').value = ''; summary(); }));
    find('duration').addEventListener('change', () => {
        const dates = inputDates(), hours = Number(find('duration').value); if (!dates || !hours) return;
        const end = new Date(dates.startsAt.getTime() + hours * 3600000); find('edit-end').value = clock(end);
        find('edit-next-day').checked = dateKey(end) !== dateKey(dates.startsAt); summary();
    });
    function setSaving(value) { saving = value; root.querySelectorAll('dialog button, dialog input, dialog select').forEach(control => { control.disabled = value; }); }
    async function post(url, data) {
        const body = new URLSearchParams(data); body.set('__RequestVerificationToken', form.querySelector('[name="__RequestVerificationToken"]').value);
        return readResponse(await fetch(url, { method: 'POST', body, headers: { Accept: 'application/json' } }));
    }
    form.addEventListener('submit', async event => {
        event.preventDefault(); if (saving || !form.reportValidity()) return;
        const dates = inputDates();
        if (!dates || dates.endsAt - dates.startsAt < 3600000) { find('form-error').textContent = t("Appointments must last at least one hour."); return; }
        if (isPast(dates.startsAt)) { find('form-error').textContent = t("Appointments cannot be scheduled in the past."); return; }
        const selectedEmployee = find('edit-employee').value, isEdit = !!editingId; setSaving(true); find('form-error').textContent = '';
        try {
            await post(isEdit ? root.dataset.updateUrl : root.dataset.createUrl, { id: editingId || '', employeeId: selectedEmployee, startsAt: utcTime(dates.startsAt), endsAt: utcTime(dates.endsAt), customerName: find('edit-customer-name').value.trim(), customerPhone: find('edit-customer-phone').value.trim() });
            dialog.close(); if (employee.value) employee.value = selectedEmployee;
            if (dates.startsAt < week || dates.startsAt >= dayDate(7)) week = startOfDay(dates.startsAt);
            await load(isEdit ? t("Appointment updated.") : t("Appointment created."));
        } catch (error) {
            find('form-error').textContent = error.message;
            find('form-error').tabIndex = -1;
            find('form-error').focus();
        } finally { setSaving(false); }
    });
    find('delete').addEventListener('click', () => {
        const item = appointments.find(value => value.id === editingId);
        find('delete-summary').textContent = `${item.employeeName}${item.customerName ? ' · ' + item.customerName : ''} · ${dateFormat.format(salonDate(item.startsAt))} · ${clock(salonDate(item.startsAt))} – ${clock(salonDate(item.endsAt))} (UTC+4)`;
        find('delete-error').textContent = ''; deleteDialog.showModal();
    });
    find('delete-cancel').addEventListener('click', () => { if (!saving) deleteDialog.close(); });
    find('delete-save').addEventListener('click', async () => {
        if (saving) return; setSaving(true); find('delete-error').textContent = '';
        try { await post(root.dataset.deleteUrl, { id: editingId }); deleteDialog.close(); dialog.close(); await load(t("Appointment deleted.")); }
        catch (error) { find('delete-error').textContent = error.message; } finally { setSaving(false); }
    });
    employee.addEventListener('change', () => load());
    function navigate(days) {
        week.setUTCDate(week.getUTCDate() + days);
        if (week < today()) week = today();
        load();
    }
    find('prev').addEventListener('click', () => navigate(-7)); find('next').addEventListener('click', () => navigate(7));
    find('today').addEventListener('click', () => { week = today(); load(); });
    const mobile = matchMedia('(max-width: 600px)');
    mobile.addEventListener('change', () => render());
    find('time-zone').textContent = t("Abu Dhabi · UTC+4"); load(); root.querySelector('.appointment-scroll').scrollTop = 8 * 2 * slotHeight();
})();
