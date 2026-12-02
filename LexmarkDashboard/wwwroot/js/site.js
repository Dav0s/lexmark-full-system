// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Selector de tema claro / oscuro
(function () {
    const button = document.getElementById('themeToggle');
    if (!button) return;
    const root = document.documentElement;
    const label = () => button.textContent = root.dataset.theme === 'dark' ? '☀️ Modo claro' : '🌙 Modo oscuro';

    button.addEventListener('click', () => {
        root.dataset.theme = root.dataset.theme === 'dark' ? 'light' : 'dark';
        localStorage.setItem('theme', root.dataset.theme);
        label();
    });
    label();
})();
