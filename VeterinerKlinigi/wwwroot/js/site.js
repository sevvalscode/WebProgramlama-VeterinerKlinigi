// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Sticky navbar: sayfa kaydırıldığında belirgin alt gölge ekler.
(function () {
    const navbar = document.querySelector('.vet-navbar');
    if (!navbar) {
        return;
    }

    const updateNavbar = function () {
        navbar.classList.toggle('vet-navbar-scrolled', window.scrollY > 8);
    };

    updateNavbar();
    window.addEventListener('scroll', updateNavbar, { passive: true });
})();
