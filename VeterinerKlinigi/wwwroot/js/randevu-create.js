const randevuForm = document.getElementById('randevuForm');
const hizmetSelect = document.getElementById('hizmetSelect');
const veterinerSelect = document.getElementById('veterinerSelect');
const tarihInput = document.getElementById('tarihInput');
const slotContainer = document.getElementById('slotContainer');
const secilenSaatInput = document.getElementById('secilenSaatInput');

const yeniHastaSwitch = document.getElementById('yeniHastaSwitch');
const yeniHastaAlanlari = document.getElementById('yeniHastaAlanlari');
const mevcutHayvanAlani = document.getElementById('mevcutHayvanAlani');
const yeniSahipSwitch = document.getElementById('yeniSahipSwitch');
const mevcutSahipAlani = document.getElementById('mevcutSahipAlani');
const yeniSahipAlanlari = document.getElementById('yeniSahipAlanlari');

if (yeniHastaSwitch) {
    yeniHastaSwitch.addEventListener('change', () => {
        const aktif = yeniHastaSwitch.checked;
        if (yeniHastaAlanlari) yeniHastaAlanlari.classList.toggle('d-none', !aktif);
        if (mevcutHayvanAlani) mevcutHayvanAlani.classList.toggle('d-none', aktif);
    });
}

if (yeniSahipSwitch) {
    yeniSahipSwitch.addEventListener('change', () => {
        const yeniSahip = yeniSahipSwitch.checked;
        if (mevcutSahipAlani) mevcutSahipAlani.classList.toggle('d-none', yeniSahip);
        if (yeniSahipAlanlari) yeniSahipAlanlari.classList.toggle('d-none', !yeniSahip);
    });
}

let guncelHekimVerileri = [];

async function verileriYukle(korunanVetId = 0, korunanSaat = '') {
    const hizmetId = hizmetSelect.value;
    const tarih = tarihInput.value;

    if (!hizmetId || hizmetId === '0' || !tarih) {
        veterinerSelect.innerHTML = '<option value="0">Önce hizmet ve tarih seçiniz...</option>';
        slotContainer.innerHTML = '<span class="small text-muted">Uygun saatleri görmek için hizmet, tarih ve hekim seçiniz.</span>';
        secilenSaatInput.value = '';
        return;
    }

    veterinerSelect.innerHTML = '<option value="0">Uygun hekimler yükleniyor...</option>';
    slotContainer.innerHTML = '<span class="small text-muted">Müsait saatler kontrol ediliyor...</span>';

    const musaitUrl = randevuForm.dataset.musaitUrl;
    const res = await fetch(`${musaitUrl}?hizmetId=${encodeURIComponent(hizmetId)}&tarih=${encodeURIComponent(tarih)}`);
    const data = await res.json();

    if (!data.basarili) {
        guncelHekimVerileri = [];
        veterinerSelect.innerHTML = '<option value="0">Uygun hekim bulunamadı</option>';
        slotContainer.innerHTML = `<span class="small text-danger fw-semibold">${data.mesaj}</span>`;
        secilenSaatInput.value = '';
        return;
    }

    guncelHekimVerileri = data.hekimler || [];
    if (!guncelHekimVerileri.length) {
        veterinerSelect.innerHTML = '<option value="0">Bu hizmet için tanımlı hekim bulunamadı</option>';
        slotContainer.innerHTML = '<span class="small text-danger fw-semibold">Seçilen hizmet için atanmış veteriner hekim bulunmuyor.</span>';
        secilenSaatInput.value = '';
        return;
    }

    veterinerSelect.innerHTML = '<option value="0">Hekim seçiniz...</option>';
    guncelHekimVerileri.forEach(h => {
        const opt = document.createElement('option');
        opt.value = h.veterinerId;
        opt.textContent = `Dr. ${h.veterinerAdSoyad} (${h.uzmanlikAlani}) — ${h.musaitSaatler.length} boş saat`;
        if (korunanVetId && Number(korunanVetId) === h.veterinerId) opt.selected = true;
        veterinerSelect.appendChild(opt);
    });

    slotlariGoster(korunanSaat);
}

function slotlariGoster(korunanSaat = '') {
    const seciliVetId = Number(veterinerSelect.value);
    if (!seciliVetId) {
        secilenSaatInput.value = '';
        slotContainer.innerHTML = '<span class="small text-muted">Saat dilimlerini görmek için yukarıdan veteriner hekim seçiniz.</span>';
        return;
    }

    const hekim = guncelHekimVerileri.find(h => h.veterinerId === seciliVetId);
    if (!hekim || !hekim.musaitSaatler || !hekim.musaitSaatler.length) {
        secilenSaatInput.value = '';
        slotContainer.innerHTML = '<span class="small text-danger fw-semibold">Seçilen tarihte bu hekim için uygun boş saat kalmamıştır.</span>';
        return;
    }

    slotContainer.innerHTML = '';
    const grid = document.createElement('div');
    grid.className = 'd-flex flex-wrap gap-2';

    hekim.musaitSaatler.forEach(saat => {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.textContent = saat;
        const aktif = korunanSaat === saat;
        btn.className = aktif ? 'btn btn-vet-primary btn-sm px-3' : 'btn btn-vet-outline btn-sm px-3';

        btn.addEventListener('click', () => {
            grid.querySelectorAll('button').forEach(b => b.className = 'btn btn-vet-outline btn-sm px-3');
            btn.className = 'btn btn-vet-primary btn-sm px-3';
            secilenSaatInput.value = saat;
        });

        grid.appendChild(btn);
    });

    slotContainer.appendChild(grid);
}

hizmetSelect.addEventListener('change', () => { secilenSaatInput.value = ''; verileriYukle(); });
tarihInput.addEventListener('change', () => { secilenSaatInput.value = ''; verileriYukle(); });
veterinerSelect.addEventListener('change', () => { secilenSaatInput.value = ''; slotlariGoster(); });

document.addEventListener('DOMContentLoaded', () => {
    if (hizmetSelect.value && hizmetSelect.value !== '0') {
        verileriYukle(randevuForm.dataset.vetId, randevuForm.dataset.secilenSaat);
    }
});
