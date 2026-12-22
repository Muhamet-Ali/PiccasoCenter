// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(() => {
    const translations = document.getElementById('picasso-translations');
    const messages = translations ? JSON.parse(translations.textContent) : {};
    window.picassoText = (key, ...args) => (messages[key] || key).replace(/\{(\d+)\}/g, (match, index) => args[Number(index)] ?? match);
    document.querySelectorAll('input, select').forEach(input => {
        const validate = () => {
            input.setCustomValidity('');
            if (input.validity.valueMissing) input.setCustomValidity(window.picassoText('A value is required.'));
            else if (input.validity.badInput) input.setCustomValidity(window.picassoText('Please enter a valid number.'));
        };
        input.addEventListener('invalid', validate);
        input.addEventListener('input', () => input.setCustomValidity(''));
        input.addEventListener('change', () => input.setCustomValidity(''));
    });
    if (window.jQuery?.validator) {
        jQuery.extend(jQuery.validator.messages, {
            required: window.picassoText('A value is required.'),
            number: window.picassoText('Please enter a valid number.')
        });
    }
})();
