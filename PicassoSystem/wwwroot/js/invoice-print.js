(() => {
    const logo = document.getElementById('salon-logo');
    const button = document.getElementById('print-button');
    const pdfButton = document.getElementById('download-pdf-button');
    const status = document.getElementById('invoice-pdf-status');
    const receipt = document.querySelector('.receipt');
    let busy = false;
    const fallback = () => { logo.hidden = true; document.getElementById('logo-fallback').hidden = false; };
    logo.addEventListener('error', fallback);
    if (logo.complete && logo.naturalWidth === 0) fallback();
    async function waitForAssets() {
        await document.fonts.load('11px Tahoma', '\u0627\u0644\u0639\u0631\u0628\u064a\u0629');
        await document.fonts.ready;
        const table = receipt.querySelector('table');
        const context = document.createElement('canvas').getContext('2d');
        const amounts = [...table.querySelectorAll('tbody td:last-child .numeric')];
        const width = Math.max(...amounts.map(element => {
            const style = getComputedStyle(element);
            context.font = `${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
            return context.measureText(element.textContent).width + 4;
        }), table.clientWidth * .32);
        table.style.setProperty('--price-width', `${Math.min(60, width / table.clientWidth * 100)}%`);
        if (!logo.complete) await new Promise(resolve => {
            logo.addEventListener('load', resolve, { once: true });
            logo.addEventListener('error', resolve, { once: true });
        });
        await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
    }
    function paperHeight() {
        return Math.max(10, Math.ceil(receipt.getBoundingClientRect().height * 25.4 / 96 * 10) / 10 + 5);
    }
    function preparePrintPage() {
        let style = document.getElementById('receipt-page-size');
        if (!style) {
            style = document.createElement('style');
            style.id = 'receipt-page-size';
            document.head.append(style);
        }
        const height = paperHeight();
        style.textContent = `@page { size: 80mm ${height}mm; margin: 0; } @media print { html, body { width: 80mm; min-height: ${height}mm; } .receipt { min-height: ${height}mm; } }`;
    }
    function setBusy(value) {
        busy = value;
        button.disabled = value;
        pdfButton.disabled = value;
    }
    async function printInvoice() {
        if (busy) return;
        setBusy(true);
        try {
            await waitForAssets();
            preparePrintPage();
            window.print();
        } finally { setBusy(false); }
    }
    async function downloadPdf() {
        if (busy) return;
        setBusy(true);
        status.hidden = true;
        const label = pdfButton.textContent;
        pdfButton.textContent = pdfButton.dataset.progress;
        try {
            await waitForAssets();
            if (typeof window.html2pdf !== 'function') throw new Error('PDF library unavailable.');
            document.body.classList.add('pdf-export');
            const pageHeight = paperHeight();
            const safeNumber = (document.body.dataset.invoiceNumber || 'invoice')
                .replace(/[<>:"/\\|?*\u0000-\u001f]/g, '-').replace(/[. ]+$/g, '').slice(0, 150);
            // Yalnız kayıtlı faturanın DOM'u dışa aktarılır; araç çubuğu PDF'e dahil edilmez.
            const worker = window.html2pdf().set({
                margin: 0,
                filename: `invoice-${safeNumber}.pdf`,
                image: { type: 'jpeg', quality: 0.98 },
                html2canvas: {
                    scale: 2, backgroundColor: '#ffffff', logging: false, scrollX: 0, scrollY: 0,
                    onclone: clonedDocument => clonedDocument.querySelectorAll('.receipt').forEach(element => { element.style.margin = '0'; })
                },
                jsPDF: { unit: 'mm', format: [80, pageHeight], orientation: pageHeight < 80 ? 'landscape' : 'portrait' },
                pagebreak: { mode: [] }
            }).from(receipt).toCanvas();
            const canvas = await worker.get('canvas');
            // Son görüntünün yüksekliği kullanılır; yuvarlama farkı boş ikinci sayfa üretmez.
            const renderedHeight = Math.ceil(canvas.height * 80 / canvas.width * 10) / 10 + 1;
            await worker.set({
                jsPDF: { unit: 'mm', format: [80, renderedHeight], orientation: renderedHeight < 80 ? 'landscape' : 'portrait' }
            }).toPdf().save();
        } catch {
            status.textContent = status.dataset.error;
            status.hidden = false;
        } finally {
            document.body.classList.remove('pdf-export');
            pdfButton.textContent = label;
            setBusy(false);
        }
    }
    button.addEventListener('click', printInvoice);
    pdfButton.addEventListener('click', downloadPdf);
    window.addEventListener('beforeprint', preparePrintPage);
    window.addEventListener('load', async () => {
        await waitForAssets();
        if (document.body.dataset.downloadPdf === 'true') downloadPdf();
        else if (document.body.dataset.autoPrint === 'true') printInvoice();
    }, { once: true });
})();
