document.getElementById('asiToggle')?.addEventListener('change', function (e) {
    const asiFields = document.getElementById('asiFields');
    if (asiFields) {
        asiFields.classList.toggle('d-none', !e.target.checked);
    }
});
