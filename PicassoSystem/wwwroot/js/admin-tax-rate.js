(() => {
    const dialog = document.getElementById('tax-rate-dialog');
    if (!dialog) return;
    const open = () => {
        dialog.showModal();
        dialog.querySelector('input[type="number"]').focus();
    };
    document.getElementById('tax-rate-update').addEventListener('click', open);
    document.getElementById('tax-rate-cancel').addEventListener('click', () => dialog.close());
    if (dialog.dataset.open === 'true') open();
})();
