(() => {
    const body = document.body;
    const sidebar = document.getElementById('admin-sidebar');
    const menuButton = document.getElementById('admin-menu-toggle');
    const backdrop = document.getElementById('admin-menu-backdrop');
    const mobile = window.matchMedia('(max-width: 900px)');

    function setMenu(open, restoreFocus = false) {
        open = mobile.matches && open;
        body.classList.toggle('admin-menu-open', open);
        menuButton.setAttribute('aria-expanded', String(open));
        backdrop.hidden = !open;
        sidebar.inert = mobile.matches && !open;
        if (open) sidebar.querySelector('a[href]')?.focus();
        else if (restoreFocus) menuButton.focus();
    }

    menuButton.addEventListener('click', () => setMenu(menuButton.getAttribute('aria-expanded') !== 'true', true));
    backdrop.addEventListener('click', () => setMenu(false, true));
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && body.classList.contains('admin-menu-open')) {
            setMenu(false, true);
        }
        if (event.key === 'Tab' && body.classList.contains('admin-menu-open')) {
            const controls = [menuButton, ...sidebar.querySelectorAll('a[href]')];
            const current = controls.indexOf(document.activeElement);
            const next = event.shiftKey ? current - 1 : current + 1;
            if (current < 0 || next < 0 || next >= controls.length) {
                event.preventDefault();
                controls[event.shiftKey ? controls.length - 1 : 0].focus();
            }
        }
    });
    sidebar.addEventListener('click', event => {
        if (event.target.closest('a[href]')) setMenu(false);
    });
    mobile.addEventListener('change', () => setMenu(false));
    setMenu(false);

})();
