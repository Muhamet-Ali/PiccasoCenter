(() => {
    'use strict';
    const text = window.picassoText || ((key, ...args) => key.replace(/\{(\d+)\}/g, (match, index) => args[Number(index)] ?? match));
    const locale = document.documentElement.lang === 'ar' ? 'ar-AE' : 'en-GB';
    const number = value => new Intl.NumberFormat(locale).format(value);
    const navigation = document.querySelector('[data-appointment-count-url]');
    if (!navigation) return;
    const badge = navigation.querySelector('[data-barber-appointment-count]');
    const badges = document.querySelectorAll('[data-barber-appointment-count]');
    const indicator = document.querySelector('[data-barber-appointment-indicator]');
    const page = document.getElementById('barber-appointments');
    const list = document.getElementById('barber-appointment-list');
    let timer, refreshing = false, deleting = false, lastRefresh = 0;
    const dateFormat = new Intl.DateTimeFormat(locale, { timeZone: 'Asia/Dubai', weekday: 'long', day: '2-digit', month: 'short', year: 'numeric' });
    const timeFormat = new Intl.DateTimeFormat(locale, { timeZone: 'Asia/Dubai', hour: '2-digit', minute: '2-digit', hour12: false });
    const dayFormat = new Intl.DateTimeFormat(locale, { timeZone: 'Asia/Dubai', day: '2-digit' });
    const monthFormat = new Intl.DateTimeFormat(locale, { timeZone: 'Asia/Dubai', month: 'short' });

    function setCount(value) {
        const count = Math.max(0, Math.trunc(Number(value) || 0));
        const formatted = number(count);
        const label = text('{0} upcoming appointments', formatted);
        badges.forEach(element => {
            if (element.textContent.trim() !== formatted) element.textContent = formatted;
            element.classList.toggle('has-upcoming', count > 0);
            if (element.getAttribute('aria-label') !== label) element.setAttribute('aria-label', label);
        });
        if (indicator) {
            if (indicator.textContent.trim() !== formatted) indicator.textContent = formatted;
            indicator.hidden = count === 0;
        }
        if (page) {
            document.getElementById('appointments-summary').textContent = text(count === 1 ? '{0} upcoming appointment' : '{0} upcoming appointments', formatted);
            document.getElementById('appointments-empty').hidden = count > 0;
        }
    }
    function message(text, error = false) {
        if (!page) return;
        const element = document.getElementById('appointments-message');
        element.textContent = window.picassoText ? window.picassoText(text) : text;
        element.hidden = !text;
        element.classList.toggle('is-error', error);
    }
    async function request(url, options = {}) {
        const response = await fetch(url, { credentials: 'same-origin', cache: 'no-store', ...options });
        if (response.redirected || !response.headers.get('Content-Type')?.includes('application/json'))
            throw new Error(text('Could not verify the request. Refresh the page before trying again.'));
        const body = await response.json();
        if (!response.ok) {
            const error = new Error(body.message || text('Could not update your appointments.'));
            error.status = response.status;
            throw error;
        }
        return body;
    }
    function schedule() {
        clearTimeout(timer);
        let delay = 30000;
        if (list) {
            list.querySelectorAll('[data-starts-at]').forEach(card => {
                const remaining = Date.parse(card.dataset.startsAt) - Date.now();
                if (remaining > 0) delay = Math.min(delay, Math.max(250, remaining + 100));
            });
        }
        timer = setTimeout(refresh, delay);
    }
    function render(appointments) {
        const activeId = document.activeElement?.closest('[data-appointment-id]')?.dataset.appointmentId;
        const scrollY = window.scrollY;
        const fragment = document.createDocumentFragment();
        appointments.forEach(appointment => {
            const start = new Date(appointment.startsAt);
            const end = new Date(appointment.endsAt);
            const card = document.createElement('article');
            card.className = 'ba-card';
            card.dataset.appointmentId = appointment.id;
            card.dataset.startsAt = appointment.startsAt;
            card.innerHTML = '<div class="ba-date" aria-hidden="true"><strong></strong><span></span></div><div class="ba-details"><h2><time></time></h2><p class="ba-time"></p><p class="ba-customer"><span class="ba-customer-name"></span><span class="ba-customer-separator"></span><a class="ba-customer-phone" dir="ltr"></a></p></div><form method="post" class="ba-delete-form"><input type="hidden" name="id"><input type="hidden" name="__RequestVerificationToken"><button type="submit" class="ba-delete"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 6h18M9 6V3h6v3M6 6l1 15h10l1-15M10 10v7M14 10v7"/></svg> Delete</button></form>';
            card.querySelector('.ba-date strong').textContent = dayFormat.format(start);
            card.querySelector('.ba-date span').textContent = monthFormat.format(start);
            const time = card.querySelector('time');
            time.dateTime = appointment.startsAt;
            time.textContent = dateFormat.format(start);
            card.querySelector('.ba-time').textContent = timeFormat.format(start) + ' \u2013 ' + timeFormat.format(end);
            card.querySelector('.ba-customer-name').textContent = appointment.customerName || '';
            card.querySelector('.ba-customer-separator').textContent = appointment.customerName && appointment.customerPhone ? ' · ' : '';
            const phone = card.querySelector('.ba-customer-phone');
            phone.textContent = appointment.customerPhone || '';
            if (appointment.customerPhone) phone.href = 'tel:' + appointment.customerPhone;
            card.querySelector('.ba-customer').hidden = !appointment.customerName && !appointment.customerPhone;
            card.querySelector('button').lastChild.textContent = ' ' + text('Delete');
            const form = card.querySelector('form');
            form.action = page.dataset.deleteUrl;
            form.querySelector('[name=id]').value = appointment.id;
            form.querySelector('[name=__RequestVerificationToken]').value = document.getElementById('appointment-request-token').querySelector('input').value;
            form.querySelector('button').setAttribute('aria-label', text('Delete appointment on {0}', dateFormat.format(start) + ' ' + timeFormat.format(start)));
            fragment.append(card);
        });
        list.replaceChildren(fragment);
        setCount(appointments.length);
        if (activeId) {
            const replacement = Array.from(list.querySelectorAll('[data-appointment-id]')).find(card => card.dataset.appointmentId === activeId);
            replacement?.querySelector('button').focus({ preventScroll: true });
        }
        window.scrollTo({ top: scrollY, behavior: 'instant' });
    }
    async function refresh() {
        if (refreshing || deleting || document.visibilityState === 'hidden') { schedule(); return; }
        refreshing = true;
        lastRefresh = Date.now();
        try {
            if (page) render(await request(page.dataset.listUrl));
            else setCount((await request(navigation.dataset.appointmentCountUrl)).count);
        } catch {
            if (page) message('Could not refresh appointments. Please refresh the page before making changes.', true);
        } finally { refreshing = false; schedule(); }
    }
    page?.addEventListener('submit', async event => {
        const form = event.target.closest('.ba-delete-form');
        if (!form || !window.fetch) return;
        event.preventDefault();
        if (deleting || refreshing) return;
        const card = form.closest('[data-appointment-id]');
        const date = card.querySelector('time').textContent;
        const time = card.querySelector('.ba-time').textContent;
        if (!window.confirm(text('Delete your appointment on {0} at {1}?', date, time))) return;
        deleting = true;
        clearTimeout(timer);
        list.querySelectorAll('button').forEach(button => { button.disabled = true; });
        try {
            const result = await request(page.dataset.deleteUrl, {
                method: 'POST', body: new FormData(form), headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            card.remove();
            setCount(result.count);
            message('Appointment deleted.');
            const next = list.querySelector('button');
            if (next) next.focus({ preventScroll: true });
        } catch (error) {
            message(error.message, true);
        } finally {
            deleting = false;
            list.querySelectorAll('button').forEach(button => { button.disabled = false; });
            await refresh();
        }
    });
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible' && Date.now() - lastRefresh > 1000) refresh();
    });
    window.addEventListener('focus', () => { if (Date.now() - lastRefresh > 1000) refresh(); });
    setCount(navigation.dataset.appointmentTotal || badge.textContent.trim());
    schedule();
})();
