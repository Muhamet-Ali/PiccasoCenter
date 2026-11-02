const passwordInput = document.getElementById('Password');
const revealButton = document.getElementById('reveal-password');

revealButton.addEventListener('click', () => {
    const show = passwordInput.type === 'password';
    passwordInput.type = show ? 'text' : 'password';
    revealButton.setAttribute('aria-pressed', String(show));
    revealButton.setAttribute('aria-label', window.picassoText(show ? 'Hide password' : 'Show password'));
});
