(() => {
    const text = (key, ...args) => (window.picassoText ? window.picassoText(key, ...args) : key);
    const isArabic = document.documentElement.lang === 'ar';
    // Sunucudaki biçimle aynı: Latin rakamları, binlik ayırıcı ve dile göre para birimi.
    const locale = isArabic ? 'ar-AE-u-nu-latn' : 'en-US';
    const currency = isArabic ? 'د.إ' : 'AED';
    const moneyFormat = new Intl.NumberFormat(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const countFormat = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 });
    const money = value => `${moneyFormat.format(value)} ${currency}`;

    function renderCharts() {
        const holders = document.querySelectorAll('.ui-chart[data-chart]');
        if (!holders.length) return;
        if (!window.Chart) {
            holders.forEach(holder => {
                holder.innerHTML = '';
                const empty = document.createElement('div');
                empty.className = 'ui-empty';
                empty.textContent = text('The chart could not be loaded. Check the internet connection.');
                holder.appendChild(empty);
            });
            return;
        }
        const styles = getComputedStyle(document.body);
        const green = styles.getPropertyValue('--green').trim() || '#3d5446';
        const muted = styles.getPropertyValue('--muted').trim() || '#77796e';
        const line = styles.getPropertyValue('--line').trim() || '#e4dfd3';
        const palette = [green, '#b78b49', '#7d9a83', '#c9b48e', '#5f7a66', '#d9c9a6', '#8c6a3a', '#a8bba9'];
        Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
        Chart.defaults.color = muted;

        holders.forEach(holder => {
            const config = JSON.parse(holder.dataset.chart);
            const canvas = holder.querySelector('canvas');
            const format = value => (config.money ? money(value) : countFormat.format(value));
            const isDoughnut = config.type === 'doughnut';
            const horizontal = !!config.horizontal;
            const dataset = {
                label: config.label,
                data: config.values,
                borderColor: isDoughnut ? '#fffdf9' : green,
                backgroundColor: isDoughnut ? palette : config.type === 'line' ? 'rgba(61, 84, 70, .12)' : green,
                borderWidth: config.type === 'line' ? 2.5 : isDoughnut ? 2 : 0,
                borderRadius: config.type === 'bar' ? 6 : 0,
                maxBarThickness: 38,
                fill: config.type === 'line',
                tension: .35,
                pointRadius: config.type === 'line' ? 2.5 : 0,
                pointHoverRadius: 5,
                pointBackgroundColor: green
            };
            const valueAxis = {
                beginAtZero: true,
                grid: { color: line },
                border: { display: false },
                ticks: { callback: value => countFormat.format(value), precision: 0 }
            };
            const labelAxis = { grid: { display: false }, border: { display: false }, ticks: { maxRotation: 0, autoSkip: true, autoSkipPadding: 12 } };
            new Chart(canvas, {
                type: config.type,
                data: { labels: config.labels, datasets: [dataset] },
                options: {
                    maintainAspectRatio: false,
                    responsive: true,
                    indexAxis: horizontal ? 'y' : 'x',
                    locale,
                    cutout: isDoughnut ? '62%' : undefined,
                    plugins: {
                        legend: { display: isDoughnut, position: 'bottom', rtl: isArabic, labels: { boxWidth: 10, boxHeight: 10, usePointStyle: true, padding: 14 } },
                        tooltip: {
                            rtl: isArabic,
                            backgroundColor: '#282d27',
                            padding: 10,
                            cornerRadius: 8,
                            callbacks: { label: context => ` ${format(isDoughnut ? context.parsed : horizontal ? context.parsed.x : context.parsed.y)}` }
                        }
                    },
                    scales: isDoughnut ? {} : horizontal
                        ? { x: valueAxis, y: { ...labelAxis, reverse: false, position: isArabic ? 'right' : 'left' } }
                        : { x: { ...labelAxis, reverse: isArabic }, y: { ...valueAxis, position: isArabic ? 'right' : 'left' } }
                }
            });
        });
    }

    // Fatura listesi: istemci tarafında arama, tarih/berber filtresi ve 20'şerli sayfalama.
    function initTableFilters() {
        document.querySelectorAll('[data-table-filter]').forEach(root => {
            const rows = [...root.querySelectorAll('tbody tr[data-search]')];
            const noMatch = root.querySelector('.ui-no-match');
            const pager = root.querySelector('.ui-pager');
            const form = root.querySelector('.ui-filters');
            if (!rows.length || !pager) return;
            const size = Number(pager.dataset.pageSize) || 20;
            const field = name => root.querySelector(`[data-filter="${name}"]`);
            let page = 1;

            function apply() {
                const search = (field('search')?.value || '').trim().toLowerCase();
                const from = field('from')?.value || '';
                const to = field('to')?.value || '';
                const employee = field('employee')?.value || '';
                const matches = rows.filter(row =>
                    (!search || row.dataset.search.includes(search))
                    && (!from || row.dataset.date >= from)
                    && (!to || row.dataset.date <= to)
                    && (!employee || row.dataset.employee === employee));
                const pages = Math.max(1, Math.ceil(matches.length / size));
                page = Math.min(page, pages);
                const visible = new Set(matches.slice((page - 1) * size, page * size));
                rows.forEach(row => { row.hidden = !visible.has(row); });
                if (noMatch) noMatch.hidden = matches.length > 0;
                renderPager(matches.length, pages);
            }

            function button(label, target, options = {}) {
                const element = document.createElement('button');
                element.type = 'button';
                element.textContent = label;
                element.disabled = !!options.disabled;
                if (options.current) element.setAttribute('aria-current', 'page');
                if (options.ariaLabel) element.setAttribute('aria-label', options.ariaLabel);
                element.addEventListener('click', () => { page = target; apply(); root.querySelector('.ui-table-wrap')?.scrollTo({ top: 0 }); });
                return element;
            }

            function renderPager(total, pages) {
                pager.innerHTML = '';
                if (!total) return;
                const first = (page - 1) * size + 1;
                const last = Math.min(page * size, total);
                const info = document.createElement('span');
                info.textContent = text('Showing {0}–{1} of {2}', countFormat.format(first), countFormat.format(last), countFormat.format(total));
                pager.appendChild(info);
                if (pages <= 1) return;
                const buttons = document.createElement('div');
                buttons.className = 'ui-pager-buttons';
                buttons.appendChild(button(isArabic ? '›' : '‹', page - 1, { disabled: page === 1, ariaLabel: text('Previous page') }));
                for (let number = 1; number <= pages; number++) {
                    if (number === 1 || number === pages || Math.abs(number - page) <= 1) {
                        buttons.appendChild(button(countFormat.format(number), number, { current: number === page }));
                    } else if (Math.abs(number - page) === 2) {
                        const gap = document.createElement('span');
                        gap.textContent = '…';
                        buttons.appendChild(gap);
                    }
                }
                buttons.appendChild(button(isArabic ? '‹' : '›', page + 1, { disabled: page === pages, ariaLabel: text('Next page') }));
                pager.appendChild(buttons);
            }

            root.querySelectorAll('[data-filter]').forEach(input => input.addEventListener('input', () => { page = 1; apply(); }));
            form?.addEventListener('reset', () => setTimeout(() => { page = 1; apply(); }));
            apply();
        });
    }

    // Randevu takvimi: görüntülenen haftada randevu yoksa bilgi kutusu gösterilir; takvim kodu değişmez.
    function initWeekNotice() {
        const notice = document.getElementById('ui-week-empty');
        const grid = document.getElementById('appointment-grid');
        if (!notice || !grid) return;
        const update = () => {
            if (!grid.querySelector('.appointment-slot')) return;
            notice.hidden = !!grid.querySelector('.appointment-block');
        };
        new MutationObserver(update).observe(grid, { childList: true, subtree: true });
    }

    renderCharts();
    initTableFilters();
    initWeekNotice();
})();
