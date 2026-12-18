document.addEventListener("DOMContentLoaded", function () {
    const aiSection = document.getElementById("ai-asistan");
    if (!aiSection) return;

    const isAuthenticated = aiSection.dataset.auth === "true";
    const loginUrl = aiSection.dataset.loginUrl || "/Account/Login";
    const randevuUrl = aiSection.dataset.randevuUrl || "/Randevu/Create";
    const randevularUrl = aiSection.dataset.randevularUrl || "/Randevu";
    const hayvanEkleUrl = aiSection.dataset.hayvanEkleUrl || "/EvcilHayvan/Create";

    const messagesBox = document.getElementById("pv-mcp-messages");
    const actionDock = document.getElementById("pv-mcp-actions");
    if (!messagesBox || !actionDock) return;

    const BELIRTI_SECENEKLERI = [
        { etiket: "Kaşıntı ve tüy dökülmesi", sorgu: "kaşıntı ve tüy dökülmesi" },
        { etiket: "Kusma ve halsizlik", sorgu: "kusma ve halsizlik" },
        { etiket: "İştahsızlık ve durgunluk", sorgu: "iştahsızlık ve halsizlik" },
        { etiket: "Diş taşı / ağız kokusu", sorgu: "diş taşı ve ağız kokusu" },
        { etiket: "Aşı ve genel kontrol", sorgu: "aşı ve periyodik kontrol" },
        { etiket: "Kuş / egzotik hayvan bakımı", sorgu: "egzotik hayvan ve kuş bakımı" }
    ];

    let isBusy = false;

    function asagiKaydir() {
        messagesBox.scrollTop = messagesBox.scrollHeight;
    }

    function dockDurumuAyarla(mesgul) {
        isBusy = mesgul;
        actionDock.querySelectorAll("button").forEach(function (btn) {
            btn.disabled = mesgul;
        });
    }

    function yerelIsoTarih(d) {
        const yil = d.getFullYear();
        const ay = String(d.getMonth() + 1).padStart(2, "0");
        const gun = String(d.getDate()).padStart(2, "0");
        return yil + "-" + ay + "-" + gun;
    }

    function sonrakiHaftaIciGunleri(adet) {
        const gunler = [];
        const d = new Date();
        d.setHours(12, 0, 0, 0);
        while (gunler.length < adet) {
            d.setDate(d.getDate() + 1);
            const h = d.getDay();
            if (h === 0 || h === 6) continue;
            gunler.push({
                iso: yerelIsoTarih(d),
                etiket: d.toLocaleDateString("tr-TR", {
                    day: "2-digit",
                    month: "short",
                    weekday: "short"
                })
            });
        }
        return gunler;
    }

    function tarihFormatla(isoStr, saatDahil) {
        if (!isoStr) return "-";
        const yalinTarih = /^(\d{4})-(\d{2})-(\d{2})$/.exec(isoStr);
        let d;
        if (yalinTarih) {
            d = new Date(Number(yalinTarih[1]), Number(yalinTarih[2]) - 1, Number(yalinTarih[3]), 12, 0, 0);
        } else {
            d = new Date(isoStr);
        }
        if (isNaN(d.getTime())) return isoStr;

        const secenekler = { day: "2-digit", month: "long", year: "numeric" };
        if (saatDahil && !yalinTarih) {
            secenekler.hour = "2-digit";
            secenekler.minute = "2-digit";
            return d.toLocaleString("tr-TR", secenekler);
        }
        return d.toLocaleDateString("tr-TR", secenekler);
    }

    function paraFormatla(deger) {
        const sayi = Number(deger);
        if (isNaN(sayi)) return String(deger ?? "-");
        const kesirVar = Math.abs(sayi - Math.round(sayi)) > 0.001;
        return "₺" + sayi.toLocaleString("tr-TR", {
            minimumFractionDigits: kesirVar ? 2 : 0,
            maximumFractionDigits: kesirVar ? 2 : 0
        });
    }

    function durumRozetSinifi(durumMetni) {
        const d = String(durumMetni || "").toLocaleLowerCase("tr-TR");
        if (d.includes("gecik") || d.includes("iptal") || d.includes("red")) return "pv-mcp-pill-danger";
        if (d.includes("bekli") || d.includes("yaklaş") || d.includes("yaklas")) return "pv-mcp-pill-warn";
        if (d.includes("onay") || d.includes("tamam") || d.includes("yapıld") || d.includes("yapild")) return "pv-mcp-pill-ok";
        return "pv-mcp-pill-neutral";
    }

    function mesajCikar(payload, varsayilan) {
        if (!payload) return varsayilan;
        if (typeof payload === "string") return payload;
        if (payload.hata) return String(payload.hata);
        if (payload.mesaj) return String(payload.mesaj);
        if (payload.error) return String(payload.error);
        if (payload.kayitlar && typeof payload.kayitlar === "object" && !Array.isArray(payload.kayitlar)) {
            if (payload.kayitlar.hata) return String(payload.kayitlar.hata);
            if (payload.kayitlar.mesaj) return String(payload.kayitlar.mesaj);
        }
        if (payload.aciklama) return String(payload.aciklama);
        return varsayilan;
    }

    function kullaniciBalonuEkle(metin) {
        const div = document.createElement("div");
        div.className = "pv-chat-user";
        div.textContent = metin;
        messagesBox.appendChild(div);
        asagiKaydir();
    }

    function botBalonuOlustur(ilkMetin) {
        const div = document.createElement("div");
        div.className = "pv-chat-bot";
        if (ilkMetin) div.textContent = ilkMetin;
        messagesBox.appendChild(div);
        asagiKaydir();
        return div;
    }

    function linkButonuOlustur(href, metin) {
        const a = document.createElement("a");
        a.href = href;
        a.className = "pv-mcp-link-pill mt-2";
        a.textContent = metin;
        return a;
    }

    function baslikEkle(balon, metin) {
        const p = document.createElement("p");
        p.className = "small fw-semibold mb-2 pv-mcp-heading";
        p.textContent = metin;
        balon.appendChild(p);
    }

    function hataKutusuGoster(balon, metin) {
        balon.textContent = "";
        const kutu = document.createElement("div");
        kutu.className = "pv-mcp-error-box";
        kutu.textContent = metin;
        balon.appendChild(kutu);
        asagiKaydir();
    }

    function girisUyarisiGoster(balon) {
        balon.textContent = "";
        const p = document.createElement("p");
        p.className = "small mb-2 pv-mcp-heading";
        p.textContent = "Bu işlem kişisel verilerinizi kullanır. Güvenlik gereği yalnızca oturum açtıktan sonra çalıştırılabilir.";
        balon.appendChild(p);
        balon.appendChild(linkButonuOlustur(loginUrl, "Giriş Yap ve Devam Et →"));
        asagiKaydir();
    }

    function grubuKilitle(grupEl, secilenBtn) {
        grupEl.querySelectorAll("button").forEach(function (b) {
            b.disabled = true;
            if (b === secilenBtn) b.classList.add("is-selected");
        });
    }

    function secenekGrubuEkle(balon, secenekler, onSecim, sinifAdi) {
        const grup = document.createElement("div");
        grup.className = "d-flex flex-wrap gap-2 mt-2";
        secenekler.forEach(function (item) {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = sinifAdi || "pv-mcp-choice-btn";
            btn.textContent = item.etiket;
            btn.addEventListener("click", function () {
                if (isBusy) return;
                grubuKilitle(grup, btn);
                onSecim(item);
            });
            grup.appendChild(btn);
        });
        balon.appendChild(grup);
        asagiKaydir();
        return grup;
    }

    async function mcpAracCagir(toolName, args) {
        const res = await fetch("/api/mcp", {
            method: "POST",
            credentials: "same-origin",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                jsonrpc: "2.0",
                id: Date.now(),
                method: "tools/call",
                params: { name: toolName, arguments: args || {} }
            })
        });

        let data;
        try {
            data = await res.json();
        } catch {
            throw new Error("Sunucudan okunabilir bir yanıt alınamadı (HTTP " + res.status + ").");
        }

        if (!res.ok && !data.error) {
            throw new Error("MCP isteği başarısız oldu (HTTP " + res.status + ").");
        }

        if (data.error) {
            throw new Error(data.error.message || "MCP sunucu hatası oluştu.");
        }

        const result = data.result || {};
        const rawText = result.content && result.content[0] && result.content[0].text;
        let payload = result;
        if (rawText) {
            try {
                payload = JSON.parse(rawText);
            } catch {
                payload = { mesaj: rawText };
            }
        }

        if (result.isError) {
            throw new Error(mesajCikar(payload, "Araç işlemi tamamlanamadı."));
        }

        return payload;
    }

    async function islemCalistir(fn) {
        if (isBusy) return;
        dockDurumuAyarla(true);
        try {
            await fn();
        } finally {
            dockDurumuAyarla(false);
            asagiKaydir();
        }
    }

    // --- 1. Hizmetler & Ücretler ---
    async function hizmetleriGoster() {
        kullaniciBalonuEkle("Hizmetler & Ücretler");
        const balon = botBalonuOlustur("Hizmet listesi getiriliyor...");
        try {
            const sonuc = await mcpAracCagir("hizmetleri_listele", {});
            balon.textContent = "";
            const liste = Array.isArray(sonuc.kayitlar) ? sonuc.kayitlar : (sonuc.hizmetler || []);
            if (!liste.length) {
                balon.textContent = "Şu an listelenecek hizmet bulunamadı.";
                return;
            }
            baslikEkle(balon, "Klinik hizmetleri ve ücretleri (hizmetleri_listele):");
            liste.forEach(function (h) {
                const kart = document.createElement("div");
                kart.className = "pv-mcp-item-card mb-2";
                const ust = document.createElement("div");
                ust.className = "d-flex justify-content-between align-items-center gap-2";
                const ad = document.createElement("span");
                ad.className = "fw-semibold pv-mcp-heading";
                ad.textContent = h.ad || "Hizmet";
                const ucret = document.createElement("span");
                ucret.className = "fw-bold";
                ucret.textContent = paraFormatla(h.ucret);
                ust.appendChild(ad);
                ust.appendChild(ucret);

                const alt = document.createElement("div");
                alt.className = "pv-mcp-subtext";
                alt.textContent = "Süre: " + (h.sureDakika || "-") + " dk";

                kart.appendChild(ust);
                kart.appendChild(alt);
                balon.appendChild(kart);
            });
        } catch (err) {
            hataKutusuGoster(balon, err.message);
        }
    }

    // --- 2. Dostlarım ---
    async function dostlariGoster() {
        kullaniciBalonuEkle("Dostlarım");
        const balon = botBalonuOlustur("Kayıtlarınız sorgulanıyor...");
        if (!isAuthenticated) {
            girisUyarisiGoster(balon);
            return;
        }
        try {
            const sonuc = await mcpAracCagir("dostlarimi_listele", {});
            balon.textContent = "";
            const liste = Array.isArray(sonuc.kayitlar) ? sonuc.kayitlar : (sonuc.evcilHayvanlar || []);
            if (!liste.length) {
                balon.textContent = "Henüz kayıtlı bir evcil hayvanınız bulunmuyor.";
                balon.appendChild(linkButonuOlustur(hayvanEkleUrl, "Evcil Hayvan Ekle →"));
                return;
            }
            baslikEkle(balon, "Kayıtlı dostlarınız (dostlarimi_listele):");
            liste.forEach(function (h) {
                const kart = document.createElement("div");
                kart.className = "pv-mcp-item-card mb-2";
                const ust = document.createElement("div");
                ust.className = "fw-semibold pv-mcp-heading";
                ust.textContent = "🐾 " + (h.ad || "Dostunuz");
                const alt = document.createElement("div");
                alt.className = "pv-mcp-subtext";
                const parcalar = [h.tur || "", h.irk || ""].filter(Boolean);
                let ozet = parcalar.join(" / ");
                if (h.kilo !== undefined && h.kilo !== null) {
                    ozet += (ozet ? " • " : "") + h.kilo + " kg";
                }
                alt.textContent = ozet || ("Kayıt #" + (h.id ?? "-"));
                kart.appendChild(ust);
                kart.appendChild(alt);
                balon.appendChild(kart);
            });
        } catch (err) {
            hataKutusuGoster(balon, err.message);
        }
    }

    // --- 3. Aşı Takvimim ---
    async function asiTakviminiGoster() {
        kullaniciBalonuEkle("Aşı Takvimim");
        const balon = botBalonuOlustur("Aşı takviminiz getiriliyor...");
        if (!isAuthenticated) {
            girisUyarisiGoster(balon);
            return;
        }
        try {
            const sonuc = await mcpAracCagir("asi_takvimimi_getir", {});
            balon.textContent = "";
            const kayitlar = Array.isArray(sonuc.kayitlar) ? sonuc.kayitlar : (sonuc.asiKayitlari || []);
            if (!kayitlar.length) {
                balon.textContent = "Kayıtlı bir aşı takvimi bulunamadı.";
                return;
            }
            baslikEkle(balon, "Aşı takviminiz (asi_takvimimi_getir):");
            kayitlar.slice(0, 10).forEach(function (k) {
                const kart = document.createElement("div");
                kart.className = "pv-mcp-item-card mb-2";
                const ust = document.createElement("div");
                ust.className = "d-flex justify-content-between align-items-center gap-2";
                const ad = document.createElement("span");
                ad.className = "fw-semibold pv-mcp-heading";
                ad.textContent = (k.evcilHayvanAdi || "Dostunuz") + " • " + (k.asiAdi || "Aşı");
                const rozet = document.createElement("span");
                const durumMetni = k.durum || "Planlandı";
                rozet.className = "pv-mcp-status-pill " + durumRozetSinifi(durumMetni);
                rozet.textContent = durumMetni;
                ust.appendChild(ad);
                ust.appendChild(rozet);

                const alt = document.createElement("div");
                alt.className = "pv-mcp-subtext mt-1";
                alt.textContent = "Sonraki Doz: " + tarihFormatla(k.sonrakiDozTarihi, false);

                kart.appendChild(ust);
                kart.appendChild(alt);
                balon.appendChild(kart);
            });
            balon.appendChild(linkButonuOlustur(randevuUrl, "Randevu Sayfasına Git →"));
        } catch (err) {
            hataKutusuGoster(balon, err.message);
        }
    }

    // --- 4. Randevularım ---
    async function randevulariGoster() {
        kullaniciBalonuEkle("Randevularım");
        const balon = botBalonuOlustur("Randevularınız getiriliyor...");
        if (!isAuthenticated) {
            girisUyarisiGoster(balon);
            return;
        }
        try {
            const sonuc = await mcpAracCagir("randevularimi_listele", {});
            balon.textContent = "";
            const liste = Array.isArray(sonuc.kayitlar) ? sonuc.kayitlar : (sonuc.randevular || []);
            if (!liste.length) {
                balon.textContent = "Aktif veya geçmiş randevunuz bulunmuyor.";
                return;
            }
            baslikEkle(balon, "Randevularınız (randevularimi_listele):");
            liste.slice(0, 8).forEach(function (r) {
                const kart = document.createElement("div");
                kart.className = "pv-mcp-item-card mb-2";
                const ust = document.createElement("div");
                ust.className = "d-flex justify-content-between align-items-center gap-2";
                const ad = document.createElement("span");
                ad.className = "fw-semibold pv-mcp-heading";
                ad.textContent = (r.evcilHayvanAdi || "Dostunuz") + " • " + (r.hizmetAdi || "Muayene");
                const rozet = document.createElement("span");
                const durumMetni = r.durum || "Kayıtlı";
                rozet.className = "pv-mcp-status-pill " + durumRozetSinifi(durumMetni);
                rozet.textContent = durumMetni;
                ust.appendChild(ad);
                ust.appendChild(rozet);

                const alt = document.createElement("div");
                alt.className = "pv-mcp-subtext mt-1";
                const hekim = r.veterinerAdSoyad || r.veterinerAdi || "";
                alt.textContent = tarihFormatla(r.baslangicZamani, true) + (hekim ? " • " + hekim : "");

                kart.appendChild(ust);
                kart.appendChild(alt);
                balon.appendChild(kart);
            });
            balon.appendChild(linkButonuOlustur(randevularUrl, "Tüm Randevularım →"));
        } catch (err) {
            hataKutusuGoster(balon, err.message);
        }
    }

    // --- 5. Belirti → Uzman Öner (Ortak Sorgu Yardımcıları) ---
    function uzmanVerisiniCikar(sonuc) {
        if (sonuc && sonuc.kayitlar && typeof sonuc.kayitlar === "object" && !Array.isArray(sonuc.kayitlar)) {
            return sonuc.kayitlar;
        }
        return sonuc || {};
    }

    function uzmanOneriKartiCiz(balon, veri, tarihIso) {
        const kategori = veri.onTaniKategorisi ? " • " + veri.onTaniKategorisi : "";
        baslikEkle(balon, (veri.onerilenUzmanlik || "Önerilen Uzmanlık") + " (" + tarihFormatla(tarihIso, false) + ")");

        if (veri.onerilenHizmetAdi) {
            const hizmetKart = document.createElement("div");
            hizmetKart.className = "pv-mcp-item-card mb-2";
            const ust = document.createElement("div");
            ust.className = "fw-semibold pv-mcp-heading";
            ust.textContent = veri.onerilenHizmetAdi + kategori;
            const alt = document.createElement("div");
            alt.className = "pv-mcp-subtext";
            alt.textContent = (veri.sureDakika || "-") + " dk • " + paraFormatla(veri.ucret);
            hizmetKart.appendChild(ust);
            hizmetKart.appendChild(alt);
            balon.appendChild(hizmetKart);
        }

        if (veri.mesaj) {
            const p = document.createElement("p");
            p.className = "pv-mcp-subtext mb-2";
            p.textContent = veri.mesaj;
            balon.appendChild(p);
        }

        if (veri.tibbiUyari) {
            const uyari = document.createElement("div");
            uyari.className = "pv-mcp-warning-note mb-2";
            uyari.textContent = veri.tibbiUyari;
            balon.appendChild(uyari);
        }
    }

    function uzmanAkisiniBaslat() {
        kullaniciBalonuEkle("Belirti → Uzman Öner");
        const balon = botBalonuOlustur();
        baslikEkle(balon, "1/2 • Gözlemlenen belirti veya konu seçin:");
        secenekGrubuEkle(balon, BELIRTI_SECENEKLERI, function (belirti) {
            kullaniciBalonuEkle(belirti.etiket);
            uzmanTarihAdimi(belirti);
        });
    }

    function uzmanTarihAdimi(belirti) {
        const balon = botBalonuOlustur();
        baslikEkle(balon, "2/2 • Hangi iş günü için boş saatlere bakalım?");
        secenekGrubuEkle(balon, sonrakiHaftaIciGunleri(5), function (gun) {
            kullaniciBalonuEkle(gun.etiket);
            islemCalistir(function () {
                return uzmanSonucunuGetir(belirti, gun);
            });
        });
    }

    async function uzmanSonucunuGetir(belirti, gun) {
        const balon = botBalonuOlustur("Uygun hekim ve saatler sorgulanıyor...");
        try {
            const sonuc = await mcpAracCagir("belirtiye_gore_uzman_oner", {
                belirtiler: belirti.sorgu,
                tarih: gun.iso
            });
            balon.textContent = "";
            const veri = uzmanVerisiniCikar(sonuc);
            if (veri.basarili === false) {
                hataKutusuGoster(balon, veri.mesaj || "Bu tarih için öneri oluşturulamadı.");
                uzmanTarihAdimi(belirti);
                return;
            }

            uzmanOneriKartiCiz(balon, veri, gun.iso);
            const hekimler = Array.isArray(veri.uygunHekimler) ? veri.uygunHekimler : [];
            if (!hekimler.length) {
                const bilgi = document.createElement("p");
                bilgi.className = "small mb-2";
                bilgi.textContent = "Seçilen tarihte uygun hekim bulunamadı.";
                balon.appendChild(bilgi);
                return;
            }

            let herhangiSaatVar = false;
            hekimler.forEach(function (h) {
                const saatler = Array.isArray(h.musaitSaatler) ? h.musaitSaatler : [];
                if (saatler.length) herhangiSaatVar = true;
                const kart = document.createElement("div");
                kart.className = "pv-mcp-item-card mb-2";
                const ad = document.createElement("div");
                ad.className = "fw-semibold pv-mcp-heading";
                ad.textContent = "🩺 " + (h.veterinerAdSoyad || "Uzman Hekim");
                const alt = document.createElement("div");
                alt.className = "pv-mcp-subtext mt-1";
                alt.textContent = saatler.length
                    ? "Müsait saatler: " + saatler.slice(0, 6).join(", ") + (saatler.length > 6 ? " ..." : "")
                    : "Bu tarihte boş saat kalmamış.";
                kart.appendChild(ad);
                kart.appendChild(alt);
                balon.appendChild(kart);
            });

            if (isAuthenticated && herhangiSaatVar && Number.isInteger(Number(veri.onerilenHizmetId))) {
                secenekGrubuEkle(balon, [{ etiket: "Bu Öneriyle Randevu Oluştur →" }], function () {
                    kullaniciBalonuEkle("Bu öneriyle randevu oluştur");
                    islemCalistir(function () {
                        return randevuOlusturmaBaslat({
                            belirti: belirti,
                            gun: gun,
                            hazirVeri: veri
                        });
                    });
                });
            } else {
                balon.appendChild(linkButonuOlustur(
                    isAuthenticated ? randevuUrl : loginUrl,
                    isAuthenticated ? "Randevu Sayfasına Git →" : "Randevu İçin Giriş Yap →"
                ));
            }
        } catch (err) {
            hataKutusuGoster(balon, err.message);
        }
    }

    // --- 6. Adım Adım Randevu Oluşturma (randevu_olustur) ---
    async function randevuOlusturmaBaslat(onSecim) {
        if (!onSecim) kullaniciBalonuEkle("Randevu Oluştur");
        const balon = botBalonuOlustur("Kayıtlı dostlarınız getiriliyor...");
        if (!isAuthenticated) {
            girisUyarisiGoster(balon);
            return;
        }
        try {
            const sonuc = await mcpAracCagir("dostlarimi_listele", {});
            balon.textContent = "";
            const liste = Array.isArray(sonuc.kayitlar) ? sonuc.kayitlar : (sonuc.evcilHayvanlar || []);
            if (!liste.length) {
                balon.textContent = "Randevu oluşturmak için önce bir evcil hayvan kaydı eklemelisiniz.";
                balon.appendChild(linkButonuOlustur(hayvanEkleUrl, "Evcil Hayvan Ekle →"));
                return;
            }

            const state = {
                hayvan: null,
                belirti: onSecim ? onSecim.belirti : null,
                gun: onSecim ? onSecim.gun : null,
                veri: onSecim ? onSecim.hazirVeri : null,
                hekim: null,
                saat: null
            };

            baslikEkle(balon, "1. Hangi dostunuz için randevu oluşturalım?");
            const secenekler = liste.map(function (h) {
                return { etiket: "🐾 " + h.ad + (h.tur ? " (" + h.tur + ")" : ""), veri: h };
            });
            secenekGrubuEkle(balon, secenekler, function (secim) {
                state.hayvan = secim.veri;
                kullaniciBalonuEkle(state.hayvan.ad);
                if (state.veri && state.gun) {
                    randevuSaatSecimAdimi(state);
                } else {
                    randevuBelirtiAdimi(state);
                }
            });
        } catch (err) {
            hataKutusuGoster(balon, err.message);
        }
    }

    function randevuBelirtiAdimi(state) {
        const balon = botBalonuOlustur();
        baslikEkle(balon, "2. Muayene konusu veya belirti seçin:");
        secenekGrubuEkle(balon, BELIRTI_SECENEKLERI, function (belirti) {
            state.belirti = belirti;
            kullaniciBalonuEkle(belirti.etiket);
            randevuTarihAdimi(state);
        });
    }

    function randevuTarihAdimi(state) {
        const balon = botBalonuOlustur();
        baslikEkle(balon, "3. Hafta içi bir tarih seçin:");
        secenekGrubuEkle(balon, sonrakiHaftaIciGunleri(5), function (gun) {
            state.gun = gun;
            kullaniciBalonuEkle(gun.etiket);
            islemCalistir(function () {
                return randevuMusaitSaatleriGetir(state);
            });
        });
    }

    async function randevuMusaitSaatleriGetir(state) {
        const balon = botBalonuOlustur("Müsait saatler getiriliyor...");
        try {
            const sonuc = await mcpAracCagir("belirtiye_gore_uzman_oner", {
                belirtiler: state.belirti.sorgu,
                tarih: state.gun.iso
            });
            balon.textContent = "";
            const veri = uzmanVerisiniCikar(sonuc);
            if (veri.basarili === false) {
                hataKutusuGoster(balon, veri.mesaj || "Bu tarih için müsaitlik getirilemedi.");
                randevuTarihAdimi(state);
                return;
            }
            state.veri = veri;
            randevuSaatSecimAdimi(state, balon);
        } catch (err) {
            hataKutusuGoster(balon, err.message);
        }
    }

    function randevuSaatSecimAdimi(state, mevcutBalon) {
        const balon = mevcutBalon || botBalonuOlustur();
        uzmanOneriKartiCiz(balon, state.veri, state.gun.iso);

        const hizmetId = Number(state.veri.onerilenHizmetId);
        const hekimler = Array.isArray(state.veri.uygunHekimler) ? state.veri.uygunHekimler : [];
        const musaitHekimler = hekimler.filter(function (h) {
            return Array.isArray(h.musaitSaatler) && h.musaitSaatler.length > 0 && Number.isInteger(Number(h.veterinerId));
        });

        if (!Number.isInteger(hizmetId) || !musaitHekimler.length) {
            const p = document.createElement("p");
            p.className = "small mb-2";
            p.textContent = "Bu tarihte uygun hekim veya boş saat bulunamadı.";
            balon.appendChild(p);
            secenekGrubuEkle(balon, [{ etiket: "Farklı Tarih Seç" }], function () {
                randevuTarihAdimi(state);
            });
            return;
        }

        baslikEkle(balon, "4. Hekim ve saat seçin:");
        const tumButonGruplari = [];
        musaitHekimler.forEach(function (hekim) {
            const kart = document.createElement("div");
            kart.className = "pv-mcp-item-card mb-2";
            const ad = document.createElement("div");
            ad.className = "fw-semibold pv-mcp-heading";
            ad.textContent = "🩺 " + (hekim.veterinerAdSoyad || "Uzman Hekim");
            kart.appendChild(ad);

            const saatSecenekleri = hekim.musaitSaatler.map(function (s) {
                return { etiket: String(s).slice(0, 5), deger: String(s).slice(0, 5) };
            });
            const grup = secenekGrubuEkle(kart, saatSecenekleri, function (secim) {
                tumButonGruplari.forEach(function (diger) {
                    if (diger !== grup) {
                        diger.querySelectorAll("button").forEach(function (b) { b.disabled = true; });
                    }
                });
                state.hekim = hekim;
                state.saat = secim.deger;
                kullaniciBalonuEkle((hekim.veterinerAdSoyad || "Hekim") + " • " + secim.deger);
                randevuOnayAdimi(state);
            }, "pv-mcp-slot-btn");
            tumButonGruplari.push(grup);
            balon.appendChild(kart);
        });

        secenekGrubuEkle(balon, [{ etiket: "Farklı Tarih Seç" }], function () {
            tumButonGruplari.forEach(function (g) {
                g.querySelectorAll("button").forEach(function (b) { b.disabled = true; });
            });
            randevuTarihAdimi(state);
        });
    }

    function randevuOnayAdimi(state) {
        const balon = botBalonuOlustur();
        baslikEkle(balon, "5. Randevu özeti — onaylıyor musunuz?");

        const ozet = document.createElement("div");
        ozet.className = "pv-mcp-item-card mb-2";
        const satirlar = [
            "Dost: " + state.hayvan.ad,
            "Hizmet: " + (state.veri.onerilenHizmetAdi || "-") + " (" + paraFormatla(state.veri.ucret) + ")",
            "Hekim: " + (state.hekim.veterinerAdSoyad || "-"),
            "Tarih & Saat: " + tarihFormatla(state.gun.iso, false) + " • " + state.saat
        ];
        satirlar.forEach(function (metin) {
            const d = document.createElement("div");
            d.className = "small";
            d.textContent = metin;
            ozet.appendChild(d);
        });
        balon.appendChild(ozet);

        secenekGrubuEkle(balon, [
            { etiket: "Onayla ve Randevu Oluştur", id: "onay" },
            { etiket: "Vazgeç", id: "iptal" }
        ], function (secim) {
            if (secim.id === "iptal") {
                kullaniciBalonuEkle("Vazgeç");
                botBalonuOlustur("Randevu oluşturma iptal edildi. Dilediğiniz zaman yeniden başlatabilirsiniz.");
                return;
            }
            kullaniciBalonuEkle("Onayla ve Randevu Oluştur");
            islemCalistir(function () {
                return randevuyuGonder(state);
            });
        });
    }

    async function randevuyuGonder(state) {
        const balon = botBalonuOlustur("randevu_olustur çağrılıyor...");
        try {
            const sonuc = await mcpAracCagir("randevu_olustur", {
                evcilHayvanId: Number(state.hayvan.id),
                veterinerId: Number(state.hekim.veterinerId),
                hizmetId: Number(state.veri.onerilenHizmetId),
                baslangicZamani: state.gun.iso + "T" + state.saat + ":00"
            });

            balon.textContent = "";
            const kutu = document.createElement("div");
            kutu.className = "pv-mcp-success-box";
            const baslik = document.createElement("div");
            baslik.className = "fw-bold mb-1";
            baslik.textContent = "Randevu oluşturuldu (MCP • randevu_olustur)";
            const aciklama = document.createElement("div");
            aciklama.textContent = mesajCikar(
                sonuc,
                state.hayvan.ad + " için " + tarihFormatla(state.gun.iso, false) + " " + state.saat + " randevusu 'Bekliyor' durumunda kaydedildi."
            );
            kutu.appendChild(baslik);
            kutu.appendChild(aciklama);
            balon.appendChild(kutu);
            balon.appendChild(linkButonuOlustur(randevularUrl, "Randevularım Sayfasına Git →"));
        } catch (err) {
            hataKutusuGoster(balon, err.message);
            secenekGrubuEkle(balon, [{ etiket: "Başka Saat Seç" }], function () {
                islemCalistir(function () {
                    return randevuMusaitSaatleriGetir(state);
                });
            });
        }
    }

    function ekraniTemizle() {
        messagesBox.textContent = "";
        const hosgeldin = botBalonuOlustur();
        const p = document.createElement("p");
        p.className = "small mb-0 pv-mcp-heading";
        p.textContent = isAuthenticated
            ? "Aşağıdaki hazır işlemlerden birini seçerek MCP araçlarını doğrudan oturumunuzla çalıştırabilirsiniz. Kişisel kayıtlarınız yalnızca hesabınıza açıktır."
            : "Aşağıdan hizmetleri inceleyebilir veya belirti seçerek uzman hekim ve boş saat önerisi alabilirsiniz. Kişisel kayıt ve randevu için giriş yapmanız gerekir.";
        hosgeldin.appendChild(p);
    }

    actionDock.querySelectorAll("[data-mcp-action]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            const eylem = btn.getAttribute("data-mcp-action");
            if (eylem === "temizle") {
                if (!isBusy) ekraniTemizle();
                return;
            }
            if (eylem === "hizmetler") {
                islemCalistir(hizmetleriGoster);
            } else if (eylem === "dostlar") {
                islemCalistir(dostlariGoster);
            } else if (eylem === "asi") {
                islemCalistir(asiTakviminiGoster);
            } else if (eylem === "randevular") {
                islemCalistir(randevulariGoster);
            } else if (eylem === "uzman") {
                if (!isBusy) uzmanAkisiniBaslat();
            } else if (eylem === "randevu-olustur") {
                islemCalistir(function () { return randevuOlusturmaBaslat(null); });
            }
        });
    });
});