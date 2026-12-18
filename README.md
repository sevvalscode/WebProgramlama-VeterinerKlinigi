# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci No:** B241200032
* **Adı Soyadı:** Şevval Koca
* **Ders Grubu:** 1. Öğretim A Bilişim Sistemleri Müh.
* **GitHub Bağlantısı:** https://github.com/sevvalscode/WebProgramlama-VeterinerKlinigi


---

## Proje Hakkında

**PatiVet**, Sakarya’nın Serdivan ilçesi için geliştirilmiş; **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core (Code First)**, **SQL Server**, **REST API** ve **JSON-RPC 2.0 tabanlı MCP (Model Context Protocol)** sunucusunu tek bir ortak servis katmanı üzerinde birleştiren veteriner kliniği randevu ve hasta takip sistemidir.

Hayvan sahipleri evcil hayvanlarını ve aşı takvimlerini yönetebilir, belirtiye göre uzman hekim önerisi alabilir ve müsait saatlere randevu oluşturabilir. Veteriner hekimler ve yöneticiler randevuları onaylar/reddeder, muayene notu girer ve klinik tanımlarını yönetir. Harici yapay zekâ asistanları ise 24 saat geçerli `X-Mcp-Token` ile `/api/mcp` ucuna bağlanarak aynı servis katmanı üzerinden sorgulama ve randevu oluşturma yapabilir.

---

## Temel Özellikler

- **Klinik ve Hizmet Yönetimi:** Çalışma saatleri ile muayene, aşı, diş temizliği, dermatoloji ve egzotik hayvan danışmanlığı gibi hizmetlerin süre ve ücret bilgileri tanımlanabilir.
- **Veteriner Hekim Yönetimi:** Hekimlerin uzmanlık alanları, verebildiği hizmetler ve çalışma saatleri yönetilir.
- **Hayvan Sahibi ve Evcil Hayvan Takibi:** Üyeler birden fazla evcil hayvan (tür, ırk, doğum tarihi, kilo, fotoğraf) ve her hayvan için aşı kayıtları (aşı adı, yapıldığı tarih, sonraki doz tarihi) tutabilir.
- **Akıllı Randevu ve Çakışma Kontrolü:**
  - Hizmet süresi ve klinik/hekim müsaitliği hesaba katılır; **dolu saatler** (örneğin `10:30` randevusu varken o saat) seçim listesinde **otomatik olarak gizlenir**.
  - Arayüz dışı/eş zamanlı isteklerde (REST API veya MCP `randevu_olustur`) sunucu çakışmayı yakalar, randevuyu engeller ve nedenini açıklar.
  - Randevular **"Bekliyor"** durumunda oluşur; **Admin** veya ilgili **Veteriner** onaylar/reddeder ve tamamlanan randevulara **muayene notu** girer.
- **Yetkilendirme ve Doğrulama:** ASP.NET Core Identity ile `Admin`, `Veteriner` ve `Uye` rolleri tanımlıdır. Her üye yalnızca kendi hayvanlarını ve randevularını görebilir (URL’de ID değiştirerek başkasının kaydına erişim engellenir). Hem istemci hem sunucu tarafında doğrulama uygulanır.
- **Raporlama ve REST API:** Entity yerine DTO döndüren, LINQ ile filtreleme ve `GroupBy` ciro raporu sunan, doğru HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanan API uçları bulunur.
- **MCP Sunucusu (`POST /api/mcp`):** Harici yapay zekâ asistanlarının ve MCP Inspector gibi istemcilerin çağırabileceği, token korumalı **6 araç** (veri yazan `randevu_olustur` dâhil) sunar. Ana sayfadaki **Canlı MCP** paneli ise bir LLM değildir; aynı `/api/mcp` ucunu kural tabanlı ve tıklamalı adımlarla tarayıcıdan denemeyi sağlar.

---

## Kullanılan Teknolojiler

| Katman | Teknoloji / Araç |
| :--- | :--- |
| **Framework & Dil** | .NET 10, ASP.NET Core MVC, C# |
| **Veritabanı & ORM** | Microsoft SQL Server (`VeterinerKlinigiDb`), EF Core (Code First, Migration), LINQ |
| **Kimlik Doğrulama** | ASP.NET Core Identity (çerez tabanlı) + `X-Mcp-Token` (24 saatlik token) |
| **API & Protokol** | REST API (DTO + LINQ), JSON-RPC 2.0 MCP Sunucusu (`POST /api/mcp`) |
| **Ön Yüz** | Razor Views, HTML5, CSS3, JavaScript, jQuery, Bootstrap 5, Bootstrap Icons 1.11.3 |
| **Yapılandırma Güvenliği** | .NET User Secrets (`appsettings.json` içinde parola/anahtar tutulmaz) |

---

## Veritabanı Modeli (ER Diyagramı)

Uygulama, Microsoft SQL Server üzerindeki **`VeterinerKlinigiDb`** veritabanını **EF Core Code First** ve migration yapısıyla yönetir. Kimlik doğrulama ve klinik iş akışları aşağıdaki ilişkisel tablolar üzerinden yürütülür:

![VeterinerKlinigiDb ER Diyagramı](VeterinerKlinigi/docs/image.png)


- **Kimlik ve Yetkilendirme (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`):** Kullanıcılar ve roller (`Admin`, `Veteriner`, `Uye`) çoka-çok (N–N) ilişkiyle tutulur; rol bazlı erişim ASP.NET Core Identity ile sağlanır.
- **Evcil Hayvanlar ve Aşılar (`EvcilHayvanlar`, `AsiKayitlari`):** Bir hayvan sahibi birden fazla evcil hayvan kaydedebilir (1–N) ve her evcil hayvanın birden fazla geçmiş/yaklaşan aşı kaydı tutulur (1–N).
- **Veterinerler ve Hizmetler (`Veterinerler`, `Hizmetler`, `VeterinerHizmetler`):** Veteriner hekim kayıtları ilgili kullanıcı hesabına (`AspNetUsers`) bağlanır; hangi hekimin hangi hizmeti verebildiği `VeterinerHizmetler` ara tablosuyla çoka-çok (N–N) olarak tanımlanır.
- **Randevular (`Randevular`):** `EvcilHayvanlar`, `Veterinerler` ve `Hizmetler` tablolarıyla bire-çok (1–N) ilişki kurarak randevu tarih/saatini, onay durumunu ve muayene notunu birleştirir.



---

## Ekran Görüntüleri

![Ana Sayfa](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28721%29.png)
*Ana sayfa.*

![Erken Belirti Rehberi](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28722%29.png)
*Erken belirti rehberi kartları.*

![Hizmetlerimiz](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28723%29.png)
*Süre ve ücret bilgisiyle hizmet listesi.*

![Canlı MCP Paneli](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28724%29.png)
*Tıklamalı, kural tabanlı Canlı MCP istemci paneli.*

![İletişim ve Alt Bilgi](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28725%29.png)
*Ana sayfa alt bölümü ve iletişim bilgileri.*

![Giriş Ekranı](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28726%29.png)
*Kullanıcı giriş ekranı.*

![Üye Kayıt Ekranı](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28750%29.png
)
*Yeni üye kayıt ekranı.*


![Profil ve MCP Erişim Anahtarı](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28736%29.png)
*Üye profili, şifre güncelleme ve 24 saat geçerli `X-Mcp-Token` üretim ekranı.*


![Dostlarım](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28727%29.png)
*Hayvan sahibine kayıtlı evcil hayvanlar.*

![Aşı Takvimim](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28728%29.png)
*Geçmiş ve yaklaşan aşı takvimi.*

![Randevularım](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28729%29.png)
*Üyenin randevu listesi ve durum takibi.*

![Randevu Oluşturma](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28730%29.png)
*Yeni randevu oluşturma formu.*

![Müsait Saatler](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28731%29.png)
*Seçilen günde uygun saatler (dolu 10:30 saati çakışmayı önlemek için gizlenir).*

![Hekim Paneli](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28732%29.png)
*Randevu onay/red ve muayene notu ekranı.*

![Yönetim Paneli](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28733%29.png)
*Admin yönetim ve kayıt listeleme ekranı.*

### Yetkilendirme ve Erişim Kontrolü (IDOR Testi)

Giriş yapmış bir üye kendi evcil hayvanının sağlık karnesine (`id=4`) erişebilirken, adres çubuğundaki `id` değerini başka bir kullanıcıya ait kayıtla (`id=1`) değiştirdiğinde erişim engellenir ve `AccessDenied` sayfasına yönlendirilir.

![Kendi Evcil Hayvan Detayı](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28751%29.png)
*Üyenin kendisine ait `id=4` numaralı evcil hayvan detay sayfası.*

![Yetkisiz Erişim Engeli](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28752%29.png)
*Farklı bir kullanıcıya ait `id=1` numaralı kayda erişim denemesi sonucu `AccessDenied` sayfası (`ReturnUrl=/EvcilHayvan/Details/1`).*

## REST API Uçları ve Örnek İstek / Cevap

Tüm REST API uçları `VeterinerKlinigi/Controllers/Api/KlinikApiController.cs` altında tanımlıdır ve ortak servis katmanı (`IKlinikServisi`) üzerinden DTO döndürür.

| Metot | Uç Nokta | Açıklama | Yetki |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/hizmetler` | Tüm klinik hizmetlerini DTO olarak listeler | Herkese açık |
| `GET` | `/api/klinik/hekimler` | Veteriner hekimleri uzmanlık bilgileriyle listeler | Herkese açık |
| `GET` | `/api/klinik/musait-saatler?hizmetId=&tarih=` | Seçilen hizmet ve tarihe göre uygun hekim ve boş saatleri getirir | Herkese açık |
| `GET` | `/api/klinik/uzman-oner` | Belirtiye göre ön triyaj ve uzman hekim önerisi sunar | Herkese açık |
| `GET` | `/api/hasta/dostlarim` | Giriş yapan üyenin evcil hayvanlarını listeler | `[Authorize]` |
| `GET` | `/api/hasta/asi-takvimi` | Üyenin geçmiş ve yaklaşan aşı kayıtlarını getirir | `[Authorize]` |
| `GET` | `/api/randevularim` | Giriş yapan üyenin randevularını listeler | `[Authorize]` |
| `POST` | `/api/randevular` | Yeni randevu oluşturur (hizmet süreli çakışma kontrollü) | `[Authorize]` |
| `GET` | `/api/raporlar/hizmet-ciro` | LINQ `GroupBy` ile hizmet bazlı randevu sayısı ve ciro raporu | `Admin` |

### Örnek 1 — `200 OK` (Müsait Saatler)

**İstek:**

```http
GET /api/klinik/musait-saatler?hizmetId=3&tarih=2026-12-21 HTTP/1.1
Host: localhost:5207
```

**Cevap (`200 OK`):** *(Aynı gün `10:30` saatinde kayıtlı randevu olduğu için çakışma kontrolü gereği listede yer almaz.)*

```json
{
  "basarili": true,
  "tarih": "2026-12-21",
  "hekimler": [
    {
      "veterinerId": 2,
      "veterinerAdSoyad": "Zeynep Kaya",
      "uzmanlikAlani": "Dermatoloji \u0026 Küçük Hayvan",
      "musaitSaatler": [
        "09:00",
        "09:30",
        "10:00",
        "11:00",
        "11:30",
        "12:00",
        "12:30",
        "13:00",
        "13:30",
        "14:00",
        "14:30",
        "15:00",
        "15:30",
        "16:00",
        "16:30",
        "17:00",
        "17:30"
      ]
    }
  ]
}
```

### Örnek 2 — `404 Not Found` (Kayıtlı Olmayan Hizmet)

**İstek:**

```http
GET /api/klinik/musait-saatler?hizmetId=9999&tarih=2026-12-21 HTTP/1.1
Host: localhost:5207
```

**Cevap (`404 Not Found`):**

```json
{
  "basarili": false,
  "mesaj": "Belirtilen hizmet bulunamadı."
}
```
---

## MCP Sunucusu (`POST /api/mcp`)

Uygulama, JSON-RPC 2.0 protokolüyle çalışan yerleşik bir MCP sunucusu içerir (`VeterinerKlinigi/Controllers/Api/McpController.cs` → `Services/McpSunucuServisi.cs`). Tüm araçlar MVC sayfaları ve REST API ile aynı ortak servis katmanını (`IKlinikServisi`) kullanır.

- **Yetkilendirme:** Harici MCP istemcileri (MCP Inspector, Claude Desktop, VS Code vb.) Profil sayfasından alınan **24 saat geçerli `X-Mcp-Token`** başlığıyla bağlanır. Her kullanıcı yalnızca kendi verilerine erişebilir.
- **Canlı MCP Paneli:** Ana sayfadaki tıklamalı panel bir LLM değildir; giriş yapmış oturum çereziyle aynı `/api/mcp` ucunu tarayıcı üzerinden test etmeyi sağlar.

### Sunulan Araçlar (`tools/list`)

| Araç | Parametreler | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `hizmetleri_listele` | — | Genel | Tüm hizmetleri ID, süre (dk) ve ücret bilgileriyle listeler |
| `belirtiye_gore_uzman_oner` | `belirtiler` (string), `tarih` (`YYYY-AA-GG`) | Genel | Ön triyaj yaparak uzmanlık alanı, hekim, hizmet ve boş saatleri döndürür |
| `dostlarimi_listele` | — | Token / Oturum | Oturum açmış üyenin evcil hayvanlarını (ID, ad, tür, ırk, kilo) listeler |
| `asi_takvimimi_getir` | `hayvanAdi` (opsiyonel string) | Token / Oturum | Üyenin evcil hayvanlarına ait geçmiş ve yaklaşan aşı kayıtlarını getirir |
| `randevularimi_listele` | — | Token / Oturum | Üyenin mevcut, onay bekleyen ve geçmiş randevularını listeler |
| `randevu_olustur` | `evcilHayvanId` (int), `veterinerId` (int), `hizmetId` (int), `baslangicZamani` (ISO 8601) | Token / Oturum | `"Bekliyor"` durumunda randevu oluşturur; çakışma veya mesai dışı seçim varsa nedenini açıklar |

### MCP Inspector Bağlantısı ve Test Çıktıları

Harici istemci testi **MCP Inspector** (`npx @modelcontextprotocol/inspector`) ile `Streamable HTTP` üzerinden `http://localhost:5207/api/mcp` ucuna **`X-Mcp-Token`** başlığı eklenerek gerçekleştirilmiştir.

![MCP randevu_olustur](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28741%29.png)
*`randevu_olustur` aracı ile yeni randevu oluşturma (`randevuId: 10`, `"Bekliyor"`).*

![MCP randevularimi_listele](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28742%29.png)
*`randevularimi_listele` aracı — oluşturulan `id: 10` kaydının listede görünmesi.*

![MCP hizmetleri_listele](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28743%29.png)
*`hizmetleri_listele` aracı çıktısı.*

![MCP dostlarimi_listele](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28744%29.png)
*`dostlarimi_listele` aracı çıktısı.*

![MCP asi_takvimimi_getir](VeterinerKlinigi/docs/Ekran%20G%C3%B6r%C3%BCnt%C3%BCs%C3%BC%20%28745%29.png)
*`asi_takvimimi_getir` aracı çıktısı.*

---