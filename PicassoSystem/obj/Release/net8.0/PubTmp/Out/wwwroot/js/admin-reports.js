(() => {
    const selector = document.getElementById('report-metric');
    const chart = document.getElementById('report-chart');
    if (!selector || !chart) return;

    function updateChart() {
        const metric = selector.value;
        const columns = [...chart.querySelectorAll('.report-chart-column')];
        const values = columns.map(column => Number(column.dataset[metric]));
        const maximum = Math.max(0, ...values);
        const formatter = new Intl.NumberFormat(document.documentElement.lang === 'ar' ? 'ar-AE' : 'en', {
            minimumFractionDigits: metric === 'invoices' ? 0 : 2,
            maximumFractionDigits: metric === 'invoices' ? 0 : 2
        });
        const metricLabel = selector.options[selector.selectedIndex].text;
        columns.forEach((column, index) => {
            const bar = column.querySelector('.report-chart-bar');
            bar.style.height = `${maximum > 0 ? values[index] / maximum * 100 : 0}%`;
            const label = `${column.dataset.label}: ${metricLabel} ${formatter.format(values[index])}`;
            bar.title = label;
            bar.setAttribute('aria-label', label);
        });
        document.getElementById('report-chart-description').textContent =
            `${metricLabel}. ${window.picassoText('Exact values are available in the table below. Hover or focus a bar for its value.')}`;
    }
    selector.addEventListener('change', updateChart);
    updateChart();
})();
