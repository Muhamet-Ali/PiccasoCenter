(() => {
    'use strict';
    const text = window.picassoText || ((key, ...args) => key.replace(/\{(\d+)\}/g, (match, index) => args[Number(index)] ?? match));
    const locale = document.documentElement.lang === 'ar' ? 'ar-AE' : 'en-GB';
    const number = value => new Intl.NumberFormat(locale).format(value);
    const app = document.getElementById('mobile-session');
    if (!app) return;
    const $ = id => document.getElementById(id);
    let session = JSON.parse($('session-state').textContent);
    let busy = false, uncertain = false, completing = false, lastChange = 0;
    let paymentView = false, previousFocus, noticeTimer;
    let category = '', catalogPage = 0, searchPage = 0, searchVersion = 0, catalogVersion = 0;
    let searchTimer, searchController, catalogController, searchDismissed = false;
    const money = value => Number(value).toLocaleString(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const items = () => new Map((session?.items || []).map(item => [item.id, item]));
    const token = () => app.querySelector('input[name="__RequestVerificationToken"]').value;
    const sheet = $('bill-sheet');
    const sheetBody = sheet.querySelector('.ms-sheet-body');
    const cancelDialog = $('cancel-session-dialog');

    function notice(message, error = false) {
        clearTimeout(noticeTimer);
        $('session-notice').textContent = text(message);
        $('session-notice').hidden = false;
        $('bill-error').textContent = error ? text(message) : '';
        $('bill-error').hidden = !error;
        if (!error) noticeTimer = setTimeout(() => { $('session-notice').hidden = true; }, 2600);
    }
    async function jsonRequest(url, options = {}) {
        const response = await fetch(url, { credentials: 'same-origin', ...options });
        if (response.redirected || !response.headers.get('Content-Type')?.includes('application/json'))
            throw new Error(text('Your session could not be verified. Refresh the page before continuing.'));
        const result = await response.json();
        if (!response.ok) throw new Error(result.error || text('The request could not be completed.'));
        return result;
    }
    function setControls() {
        const selected = items();
        app.querySelectorAll('[data-add]').forEach(button => {
            button.disabled = busy || uncertain || !session || !!session.vatWarning || (selected.get(button.dataset.add)?.quantity || 0) >= 999;
        });
        app.querySelectorAll('[data-step]').forEach(button => {
            const quantity = selected.get(button.dataset.id)?.quantity || 0;
            button.disabled = busy || uncertain || !session || !!session.vatWarning || (button.dataset.step === '-1' ? quantity <= 1 : quantity >= 999);
        });
        app.querySelectorAll('[data-remove], [data-quantity]').forEach(button => { button.disabled = busy || uncertain || !session || !!session.vatWarning; });
        const empty = !session?.items.length || !!session?.vatWarning;
        $('proceed-payment').disabled = busy || uncertain || empty;
        $('complete-payment').disabled = busy || uncertain || completing || empty;
        app.querySelectorAll('[data-cancel-session]').forEach(button => { button.disabled = busy || completing || !session; });
        if (cancelDialog) {
            $('keep-session').disabled = busy;
            $('confirm-cancel-session').disabled = busy || completing || !session;
        }
        app.setAttribute('aria-busy', String(busy));
    }
    function updateBill() {
        const count = (session?.items || []).reduce((sum, item) => sum + item.quantity, 0);
        $('session-item-count').textContent = text(count === 1 ? '{0} service' : '{0} services', number(count));
        $('session-total').textContent = money(session?.totalAmount || 0);
        $('bill-after-allocation').textContent = money(session?.amountAfterAllocation || 0);
        $('bill-allocation').textContent = money(session?.allocatedAmount || 0);
        $('bill-total').textContent = money(session?.totalAmount || 0);
        const selected = items();
        app.querySelectorAll('[data-selected]').forEach(badge => {
            const quantity = selected.get(badge.dataset.selected)?.quantity || 0;
            badge.textContent = quantity ? text('Added ×{0}', number(quantity)) : '';
        });
        renderItems();
        setControls();
        if (session?.vatWarning) {
            $('bill-error').textContent = text(session.vatWarning);
            $('bill-error').hidden = false;
        }
    }
    function renderItems() {
        const scroll = sheetBody.scrollTop;
        const fragment = document.createDocumentFragment();
        (session?.items || []).forEach(item => {
            const card = document.createElement('article');
            card.className = 'ms-bill-item';
            card.innerHTML = '<div class="ms-item-name"><h3></h3><small></small></div><div class="ms-stepper"><button type="button" data-step="-1">\u2212</button><input type="number" min="1" max="999" step="1" inputmode="numeric" /><button type="button" data-step="1">+</button></div><button type="button" class="ms-icon ms-remove">\u00d7</button>';
            card.querySelector('h3').textContent = item.name;
            card.querySelector('small').textContent = item.priceIncludingVat == null ? text('Unavailable') : money(item.priceIncludingVat);
            const quantityInput = card.querySelector('.ms-stepper input');
            quantityInput.value = item.quantity;
            quantityInput.dataset.quantity = item.id;
            quantityInput.setAttribute('aria-label', text('Quantity'));
            card.querySelectorAll('[data-step]').forEach(button => {
                button.dataset.id = item.id;
                button.setAttribute('aria-label', text(button.dataset.step === '1' ? 'Increase {0}' : 'Decrease {0}', item.name));
            });
            const remove = card.querySelector('.ms-remove');
            remove.dataset.remove = item.id;
            remove.setAttribute('aria-label', text('Remove {0}', item.name));
            fragment.append(card);
        });
        $('bill-items').replaceChildren(fragment);
        $('bill-empty').hidden = !!session?.items.length;
        sheetBody.scrollTop = scroll;
    }
    function serviceCard(service) {
        const card = document.createElement('article');
        card.className = 'ms-service';
        card.dataset.serviceId = service.id;
        card.innerHTML = '<div class="ms-service-info"><h3></h3><p><span class="ms-category-name"></span><span class="ms-price"></span></p><span class="ms-selected"></span></div><button type="button" class="ms-add">+</button>';
        card.querySelector('h3').textContent = service.name;
        card.querySelector('.ms-category-name').textContent = service.categoryName;
        card.querySelector('.ms-price').textContent = money(service.amount);
        const badge = card.querySelector('.ms-selected');
        badge.dataset.selected = service.id;
        const quantity = items().get(service.id)?.quantity || 0;
        badge.textContent = quantity ? text('Added ×{0}', number(quantity)) : '';
        const button = card.querySelector('.ms-add');
        button.dataset.add = service.id;
        button.setAttribute('aria-label', text('Add {0}', service.name));
        return card;
    }
    function renderServices(target, services, append) {
        const fragment = document.createDocumentFragment();
        services.forEach(service => fragment.append(serviceCard(service)));
        if (append) target.append(fragment); else target.replaceChildren(fragment);
        setControls();
    }
    function catalogUrl(query, categoryId, page) {
        const url = new URL(app.dataset.catalogUrl, location.origin);
        if (query) url.searchParams.set('query', query);
        if (categoryId) url.searchParams.set('categoryId', categoryId);
        url.searchParams.set('page', page);
        return url;
    }
    async function loadCatalog(append = false) {
        catalogController?.abort();
        catalogController = new AbortController();
        const version = ++catalogVersion;
        const page = append ? catalogPage + 1 : 0;
        $('catalog-load-more').disabled = true;
        $('catalog-status').textContent = text('Loading...');
        try {
            const result = await jsonRequest(catalogUrl('', category, page), { signal: catalogController.signal });
            if (version !== catalogVersion) return;
            renderServices($('session-service-list'), result.services, append);
            catalogPage = result.page;
            $('catalog-empty').hidden = $('session-service-list').childElementCount > 0;
            $('catalog-load-more').hidden = !result.hasMore;
            $('catalog-status').textContent = '';
        } catch (error) {
            if (error.name !== 'AbortError' && version === catalogVersion) $('catalog-status').textContent = text('Could not load services. Try again.');
        } finally {
            if (version === catalogVersion) $('catalog-load-more').disabled = false;
        }
    }
    function hideSearch() {
        searchDismissed = true;
        searchVersion++;
        clearTimeout(searchTimer);
        searchController?.abort();
        $('session-search-results').hidden = true;
        $('session-search').setAttribute('aria-expanded', 'false');
    }
    async function search(append = false) {
        const query = $('session-search').value.trim();
        if (!query || searchDismissed) return;
        searchController?.abort();
        searchController = new AbortController();
        const version = ++searchVersion;
        const page = append ? searchPage + 1 : 0;
        $('session-search-results').hidden = false;
        $('session-search').setAttribute('aria-expanded', 'true');
        $('session-search-status').textContent = text('Searching...');
        $('search-load-more').disabled = true;
        if (!append) $('session-search-list').replaceChildren();
        try {
            const result = await jsonRequest(catalogUrl(query, '', page), { signal: searchController.signal });
            if (version !== searchVersion || searchDismissed || query !== $('session-search').value.trim()) return;
            renderServices($('session-search-list'), result.services, append);
            searchPage = result.page;
            $('search-load-more').hidden = !result.hasMore;
            $('session-search-status').textContent = result.services.length ? text('Matching services and categories') : text('No services found.');
        } catch (error) {
            if (error.name !== 'AbortError' && version === searchVersion) $('session-search-status').textContent = text('Search failed. Please try again.');
        } finally {
            if (version === searchVersion) $('search-load-more').disabled = false;
        }
    }
    function scheduleSearch() {
        hideSearch();
        searchDismissed = false;
        $('session-search-clear').hidden = !$('session-search').value;
        if ($('session-search').value.trim()) searchTimer = setTimeout(() => search(), 500);
    }
    function setPaymentView(payment) {
        paymentView = payment;
        $('bill-edit').hidden = payment;
        $('session-payment').hidden = !payment;
        $('proceed-payment').hidden = payment;
        $('complete-payment').hidden = !payment;
        $('bill-sheet-title').textContent = payment ? text('Payment') : text('Current bill');
        $('close-bill').setAttribute('aria-label', payment ? text('Back to bill') : text('Close bill'));
        sheetBody.scrollTop = 0;
    }
    function openBill() {
        hideSearch();
        previousFocus = document.activeElement;
        setPaymentView(false);
        sheet.hidden = false;
        $('bill-overlay').hidden = false;
        $('session-background').inert = true;
        $('session-bottom-bar').inert = true;
        document.querySelectorAll('.admin-header, .admin-sidebar').forEach(element => { element.inert = true; });
        document.body.classList.add('ms-dialog-open');
        $('close-bill').focus({ preventScroll: true });
    }
    function closeBill() {
        if (completing) return;
        sheet.hidden = true;
        $('bill-overlay').hidden = true;
        $('session-background').inert = false;
        $('session-bottom-bar').inert = false;
        document.querySelectorAll('.admin-header, .admin-sidebar').forEach(element => { element.inert = false; });
        document.body.classList.remove('ms-dialog-open');
        previousFocus?.focus({ preventScroll: true });
    }
    async function changeQuantity(serviceId, next, button) {
        const now = Date.now();
        if (busy || uncertain || !session || session.vatWarning || (!button.matches('[data-quantity]') && now - lastChange < 400)) return;
        lastChange = now;
        busy = true;
        const scrollX = window.scrollX, scrollY = window.scrollY;
        const sheetScroll = sheetBody.scrollTop;
        const step = button.dataset.step;
        const isAdd = !!button.dataset.add;
        const expected = items().get(serviceId)?.quantity || 0;
        setControls();
        $('bill-error').hidden = true;
        notice('Updating bill...');
        const data = new FormData();
        data.set('__RequestVerificationToken', token());
        data.set('sessionId', session.id);
        data.set('serviceId', serviceId);
        data.set('expectedQuantity', expected);
        data.set('quantity', next);
        try {
            const result = await jsonRequest(app.dataset.changeUrl, { method: 'POST', body: data });
            session = result.session;
            updateBill();
            notice(session ? 'Bill updated.' : 'This session is no longer open. Refresh the page.');
            if (!session) uncertain = true;
        } catch (error) {
            notice(error.message || 'Could not confirm the update. Refresh before continuing.', true);
            uncertain = true;
            try {
                const state = await jsonRequest(app.dataset.stateUrl);
                session = state.session;
                uncertain = !session;
                updateBill();
            } catch { notice('Could not verify your bill. Refresh the page before continuing.', true); }
        } finally {
            busy = false;
            setControls();
            sheetBody.scrollTop = sheetScroll;
            window.scrollTo({ left: scrollX, top: scrollY, behavior: 'instant' });
            if (!sheet.hidden && !isAdd) {
                const replacement = button.matches('[data-quantity]')
                    ? Array.from(app.querySelectorAll('[data-quantity]')).find(element => element.dataset.quantity === serviceId)
                    : Array.from(app.querySelectorAll('[data-step]')).find(element => element.dataset.id === serviceId && element.dataset.step === step && !element.disabled);
                (replacement || $('close-bill')).focus({ preventScroll: true });
            } else if (button.isConnected && !button.disabled) button.focus({ preventScroll: true });
        }
    }

    app.addEventListener('click', event => {
        if (event.detail > 1) return;
        const add = event.target.closest('[data-add]');
        if (add) { changeQuantity(add.dataset.add, (items().get(add.dataset.add)?.quantity || 0) + 1, add); return; }
        const step = event.target.closest('[data-step]');
        if (step) { changeQuantity(step.dataset.id, (items().get(step.dataset.id)?.quantity || 0) + Number(step.dataset.step), step); return; }
        const remove = event.target.closest('[data-remove]');
        if (remove) changeQuantity(remove.dataset.remove, 0, remove);
    });
    app.addEventListener('change', event => {
        const input = event.target.closest('[data-quantity]');
        if (!input) return;
        if (!input.reportValidity() || !Number.isInteger(input.valueAsNumber)) {
            input.value = items().get(input.dataset.quantity)?.quantity || 1;
            input.setCustomValidity('');
            return;
        }
        changeQuantity(input.dataset.quantity, input.valueAsNumber, input);
    });
    app.addEventListener('keydown', event => {
        if (event.key === 'Enter' && event.target.matches('[data-quantity]')) {
            event.preventDefault();
            event.target.dispatchEvent(new Event('change', { bubbles: true }));
        }
    });
    $('session-categories').addEventListener('click', event => {
        const button = event.target.closest('[data-category]');
        if (!button) return;
        category = button.dataset.category;
        $('session-categories').querySelectorAll('button').forEach(chip => chip.setAttribute('aria-pressed', String(chip === button)));
        $('catalog-title').textContent = category ? text('Services: {0}', button.textContent) : text('Services');
        $('session-search').value = '';
        $('session-search-clear').hidden = true;
        hideSearch();
        loadCatalog();
    });
    $('session-search').addEventListener('input', scheduleSearch);
    $('session-search').addEventListener('focus', () => {
        searchDismissed = false;
        if ($('session-search').value.trim()) { clearTimeout(searchTimer); searchTimer = setTimeout(() => search(), 500); }
    });
    $('session-search').addEventListener('keydown', event => {
        if (event.key === 'Escape') { hideSearch(); event.stopPropagation(); }
        if (event.key === 'ArrowDown' && !$('session-search-results').hidden) {
            event.preventDefault(); $('session-search-list').querySelector('button')?.focus();
        }
    });
    $('session-search-clear').addEventListener('click', () => {
        $('session-search').value = ''; hideSearch(); $('session-search-clear').hidden = true; $('session-search').focus();
    });
    document.addEventListener('pointerdown', event => {
        if (!$('session-search-wrap').contains(event.target)) hideSearch();
    });
    document.addEventListener('focusin', event => {
        if (!$('session-search-wrap').contains(event.target)) hideSearch();
    });
    $('catalog-load-more').addEventListener('click', () => loadCatalog(true));
    $('search-load-more').addEventListener('click', () => search(true));
    app.querySelectorAll('[data-cancel-session]').forEach(button => button.addEventListener('click', () => {
        if (busy || completing || !session) return;
        $('cancel-session-error').hidden = true;
        cancelDialog.showModal();
    }));
    $('keep-session')?.addEventListener('click', () => { if (!busy) cancelDialog.close(); });
    cancelDialog?.addEventListener('cancel', event => { if (busy) event.preventDefault(); });
    $('cancel-session-form')?.addEventListener('submit', async event => {
        event.preventDefault();
        if (busy || completing || !session || !cancelDialog.open) return;
        busy = true;
        setControls();
        $('cancel-session-error').hidden = true;
        $('confirm-cancel-session').textContent = text('Cancelling...');
        let cancelled = false;
        try {
            const result = await jsonRequest(app.dataset.cancelUrl, { method: 'POST', body: new FormData(event.currentTarget) });
            cancelled = true;
            location.assign(result.redirectUrl);
        } catch (error) {
            $('cancel-session-error').textContent = error.message;
            $('cancel-session-error').hidden = false;
            try {
                const state = await jsonRequest(app.dataset.stateUrl);
                if (!state.session || state.session.id !== session.id) { location.reload(); return; }
                session = state.session;
                updateBill();
            } catch { /* İlk hatanın mesajı korunur; kullanıcı tekrar deneyebilir. */ }
        } finally {
            if (!cancelled) {
                busy = false;
                $('confirm-cancel-session').textContent = text('Yes, delete everything');
                setControls();
            }
        }
    });
    $('view-bill').addEventListener('click', openBill);
    $('close-bill').addEventListener('click', () => { if (paymentView) setPaymentView(false); else closeBill(); });
    $('bill-overlay').addEventListener('click', closeBill);
    $('proceed-payment').addEventListener('click', () => {
        if (busy || uncertain || !session?.items.length || session.vatWarning) return;
        setPaymentView(true);
        $('session-payment').querySelector('input[type=radio]').focus({ preventScroll: true });
    });
    $('session-payment').addEventListener('submit', event => {
        if (busy || uncertain || completing || !session?.items.length || session.vatWarning) { event.preventDefault(); return; }
        completing = true;
        $('complete-payment').textContent = text('Completing...');
        setControls();
    });
    document.addEventListener('keydown', event => {
        if (cancelDialog?.open) return;
        if (event.key === 'Escape' && !$('session-search-results').hidden) {
            $('session-search').focus({ preventScroll: true });
            hideSearch();
            return;
        }
        if (sheet.hidden) return;
        if (event.key === 'Escape') { event.preventDefault(); closeBill(); }
        if (event.key !== 'Tab') return;
        const focusable = Array.from(sheet.querySelectorAll('button:not(:disabled), input:not(:disabled), [tabindex="0"]')).filter(element => element.getClientRects().length);
        const first = focusable[0], last = focusable.at(-1);
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
    });
    updateBill();
    const errors = document.querySelector('.ms-page-errors.validation-summary-errors');
    if (errors) { openBill(); notice(errors.textContent.trim(), true); }
})();
