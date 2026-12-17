document.addEventListener("DOMContentLoaded", function () {
    const aiSection = document.getElementById("ai-asistan");
    if (!aiSection) {
        return;
    }

    const isAuthenticated = aiSection.dataset.auth === "true";
    const loginUrl = aiSection.dataset.loginUrl;
    const randevuUrl = aiSection.dataset.randevuUrl;
    const randevuLoginUrl = aiSection.dataset.randevuLoginUrl;

    const messagesBox = document.getElementById("pv-mcp-messages");
    const form = document.getElementById("pv-mcp-form");
    const input = document.getElementById("pv-mcp-input");

    function sonrakiHaftaIciIso() {
        const d = new Date();
        d.setDate(d.getDate() + 1);
        while (d.getDay() === 0 || d.getDay() === 6) {
            d.setDate(d.getDate() + 1);
        }
        return d.toISOString().split("T")[0];
    }

    function tarihFormatla(isoStr) {
        if (!isoStr) return "-";
        const d = new Date(isoStr);
        if (isNaN(d.getTime())) return isoStr;
        return d.toLocaleDateString("tr-TR", { day: "2-digit", month: "long", year: "numeric" });
    }

    function kullaniciBalonuEkle(metin) {
        const div = document.createElement("div");
        div.className = "pv-chat-user";
        div.textContent = metin;
        messagesBox.appendChild(div);
        messagesBox.scrollTop = messagesBox.scrollHeight;
    }

    function botBalonuOlustur() {
        const div = document.createElement("div");
        div.className = "pv-chat-bot";
        messagesBox.appendChild(div);
        messagesBox.scrollTop = messagesBox.scrollHeight;
        return div;
    }

    function girisUyarisiGoster(balon) {
        const p = document.createElement("p");
        p.className = "small mb-2";
        p.style.color = "var(--foreground)";
        p.textContent = "Kişisel evcil hayvan, aşı takvimi ve randevu bilgilerinize güvenlik gereği yalnızca oturum açtıktan sonra erişebilirsiniz.";
        balon.appendChild(p);

        const a = document.createElement("a");
        a.href = loginUrl;
        a.className = "d-inline-flex align-items-center gap-2 rounded-pill px-3 py-1.5 text-decoration-none small fw-semibold";
        a.style.backgroundColor = "var(--primary-soft)";
        a.style.color = "var(--primary)";
        a.textContent = "Giriş Yap ve Devam Et →";
        balon.appendChild(a);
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

        const data = await res.json();
        if (data.error) {
            throw new Error(data.error.message || "MCP sunucu hatası oluştu.");
        }

        const rawText = data.result && data.result.content && data.result.content[0] && data.result.content[0].text;
        if (rawText) {
            try { return JSON.parse(rawText); } catch { return { mesaj: rawText }; }
        }
        return data.result || {};
    }

    async function soruyuIsle(metin) {
        const temiz = metin.trim();
        if (!temiz) return;

        kullaniciBalonuEkle(temiz);
        const balon = botBalonuOlustur();
        balon.textContent = "Klinik kayıtları sorgulanıyor...";

        const q = temiz.toLocaleLowerCase("tr-TR");
        const asiRegex = /(^|[^a-zçğıöşü])(aşı|asi|aşısı|aşısını|aşım|aşılar|aşıları|takvim|takvimi|takvimim|karma|kuduz)($|[^a-zçğıöşü])/;
        const dostRegex = /(^|[^a-zçğıöşü])(dost|dostlar|dostlarım|hayvan|hayvanlar|hayvanlarım|kedi|kedim|köpek|kopek|köpeğim)($|[^a-zçğıöşü])/;
        const randevuRegex = /(^|[^a-zçğıöşü])(randevu|randevum|randevular|randevularım)($|[^a-zçğıöşü])/;
        const hizmetRegex = /(^|[^a-zçğıöşü])(hizmet|hizmetler|hizmetleri|ücret|ucret|ücretler|fiyat|fiyatlar)($|[^a-zçğıöşü])/;

        try {
            if (asiRegex.test(q)) {
                if (!isAuthenticated) {
                    balon.textContent = "";
                    girisUyarisiGoster(balon);
                    return;
                }
                const sonuc = await mcpAracCagir("asi_takvimimi_getir", {});
                balon.textContent = "";
                const kayitlar = sonuc.kayitlar || [];
                if (!kayitlar.length) {
                    balon.textContent = "Kayıtlı bir aşı takvimi bulunamadı.";
                    return;
                }
                const baslik = document.createElement("p");
                baslik.className = "small fw-semibold mb-2";
                baslik.style.color = "var(--foreground)";
                baslik.textContent = "Kayıtlı aşı takviminiz:";
                balon.appendChild(baslik);

                kayitlar.slice(0, 4).forEach(function (k) {
                    const kart = document.createElement("div");
                    kart.className = "rounded-3 border bg-white p-2 px-3 mb-2 small";
                    const ust = document.createElement("div");
                    ust.className = "fw-bold";
                    ust.style.color = "var(--foreground)";
                    ust.textContent = (k.evcilHayvanAdi || "Dostunuz") + " • " + (k.asiAdi || "Aşı");
                    const alt = document.createElement("div");
                    alt.className = "text-muted";
                    alt.style.fontSize = "0.75rem";
                    alt.textContent = "Sonraki Doz: " + tarihFormatla(k.sonrakiDozTarihi) + " (" + (k.durum || "Planlandı") + ")";
                    kart.appendChild(ust);
                    kart.appendChild(alt);
                    balon.appendChild(kart);
                });

                const link = document.createElement("a");
                link.href = randevuUrl;
                link.className = "d-inline-flex align-items-center gap-1 rounded-pill px-3 py-1 mt-1 text-decoration-none small fw-semibold";
                link.style.backgroundColor = "var(--primary-soft)";
                link.style.color = "var(--primary)";
                link.textContent = "Bu tarihe randevu oluştur →";
                balon.appendChild(link);
            }
            else if (dostRegex.test(q)) {
                if (!isAuthenticated) {
                    balon.textContent = "";
                    girisUyarisiGoster(balon);
                    return;
                }
                const sonuc = await mcpAracCagir("dostlarimi_listele", {});
                balon.textContent = "";
                const liste = sonuc.kayitlar || sonuc.evcilHayvanlar || [];
                if (!liste.length) {
                    balon.textContent = "Henüz kayıtlı bir evcil hayvanınız bulunmuyor.";
                    return;
                }
                liste.forEach(function (h) {
                    const kart = document.createElement("div");
                    kart.className = "rounded-3 border bg-white p-2 px-3 mb-2 small";
                    kart.textContent = "🐾 " + h.ad + " (" + h.tur + (h.irk ? " / " + h.irk : "") + ")";
                    balon.appendChild(kart);
                });
            }
            else if (randevuRegex.test(q)) {
                if (!isAuthenticated) {
                    balon.textContent = "";
                    girisUyarisiGoster(balon);
                    return;
                }
                const sonuc = await mcpAracCagir("randevularimi_listele", {});
                balon.textContent = "";
                const liste = sonuc.kayitlar || sonuc.randevular || [];
                if (!liste.length) {
                    balon.textContent = "Aktif veya geçmiş randevunuz bulunmuyor.";
                    return;
                }
                liste.slice(0, 4).forEach(function (r) {
                    const kart = document.createElement("div");
                    kart.className = "rounded-3 border bg-white p-2 px-3 mb-2 small";
                    kart.textContent = "📅 " + (r.evcilHayvanAdi || "") + " • " + (r.hizmetAdi || "") + " — " + tarihFormatla(r.baslangicZamani) + " [" + (r.durum || "") + "]";
                    balon.appendChild(kart);
                });
            }
            else if (hizmetRegex.test(q)) {
                const sonuc = await mcpAracCagir("hizmetleri_listele", {});
                balon.textContent = "";
                const liste = sonuc.kayitlar || sonuc.hizmetler || [];
                if (!liste.length) {
                    balon.textContent = "Hizmet listesi şu an görüntülenemiyor.";
                    return;
                }
                liste.slice(0, 5).forEach(function (h) {
                    const satir = document.createElement("div");
                    satir.className = "rounded-3 border bg-white p-2 px-3 mb-1 small";
                    satir.textContent = "• " + h.ad + " (" + h.sureDakika + " dk — ₺" + h.ucret + ")";
                    balon.appendChild(satir);
                });
            }
            else {
                const tarih = sonrakiHaftaIciIso();
                const sonuc = await mcpAracCagir("belirtiye_gore_uzman_oner", { belirtiler: temiz, tarih: tarih });
                balon.textContent = "";

                const baslik = document.createElement("p");
                baslik.className = "small fw-semibold mb-2";
                baslik.style.color = "var(--foreground)";
                baslik.textContent = (sonuc.onerilenUzmanlik || "Genel Muayene") + " ön değerlendirmesi (" + tarihFormatla(tarih) + "):";
                balon.appendChild(baslik);

                const hekimler = sonuc.uygunHekimler || sonuc.hekimler || [];
                if (hekimler.length) {
                    const h = hekimler[0];
                    const kart = document.createElement("div");
                    kart.className = "rounded-3 border bg-white p-2 px-3 mb-2 small";
                    const saatler = (h.musaitSaatler || h.MusaitSaatler || []).slice(0, 4).join(", ");
                    kart.textContent = "🩺 " + (h.adSoyad || h.veterinerAdi || "Uzman Hekim") + (saatler ? " • Uygun saatler: " + saatler : "");
                    balon.appendChild(kart);
                } else if (sonuc.aciklama || sonuc.mesaj) {
                    const p = document.createElement("p");
                    p.className = "small mb-2";
                    p.textContent = sonuc.aciklama || sonuc.mesaj;
                    balon.appendChild(p);
                }

                const link = document.createElement("a");
                link.href = isAuthenticated ? randevuUrl : randevuLoginUrl;
                link.className = "d-inline-flex align-items-center gap-1 rounded-pill px-3 py-1 text-decoration-none small fw-semibold";
                link.style.backgroundColor = "var(--primary-soft)";
                link.style.color = "var(--primary)";
                link.textContent = isAuthenticated ? "Hemen Randevu Al →" : "Randevu İçin Giriş Yap →";
                balon.appendChild(link);
            }
        } catch (err) {
            balon.textContent = "İşlem sırasında bir uyarı oluştu: " + err.message;
        }
        messagesBox.scrollTop = messagesBox.scrollHeight;
    }

    form.addEventListener("submit", function (e) {
        e.preventDefault();
        const deger = input.value;
        input.value = "";
        soruyuIsle(deger);
    });

    document.querySelectorAll(".pv-mcp-quick").forEach(function (btn) {
        btn.addEventListener("click", function () {
            soruyuIsle(btn.getAttribute("data-query") || "");
        });
    });
});
