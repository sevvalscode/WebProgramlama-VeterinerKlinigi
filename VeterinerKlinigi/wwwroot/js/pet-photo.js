document.getElementById('petPhotoInput')?.addEventListener('change', function (e) {
    const file = e.target.files?.[0];
    const wrap = document.getElementById('photoPreviewWrap');
    const err = document.getElementById('photoClientError');
    err.classList.add('d-none');
    wrap.classList.add('d-none');

    if (!file) return;

    const allowed = ['image/jpeg', 'image/png', 'image/webp'];
    if (!allowed.includes(file.type)) {
        err.textContent = 'Yalnızca JPG, PNG veya WEBP görseller seçilebilir.';
        err.classList.remove('d-none');
        e.target.value = '';
        return;
    }
    if (file.size > 5 * 1024 * 1024) {
        err.textContent = 'Dosya boyutu 5 MB sınırını aşıyor.';
        err.classList.remove('d-none');
        e.target.value = '';
        return;
    }

    document.getElementById('photoPreviewImg').src = URL.createObjectURL(file);
    document.getElementById('photoMetaText').textContent = `${file.name} (${(file.size / 1024 / 1024).toFixed(2)} MB)`;
    wrap.classList.remove('d-none');
});

document.getElementById('petPhotoEditInput')?.addEventListener('change', function (e) {
    const file = e.target.files?.[0];
    const img = document.getElementById('currentPetPhoto');
    if (file && img) {
        img.src = URL.createObjectURL(file);
    }
});
