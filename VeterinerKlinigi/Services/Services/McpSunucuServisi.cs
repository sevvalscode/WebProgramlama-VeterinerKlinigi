using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;

namespace VeterinerKlinigi.Services
{
    public interface IMcpSunucuServisi
    {
        Task<McpJsonRpcResponse?> IstegiIsleAsync(McpJsonRpcRequest request, string? authenticatedUserId);
    }

    public class McpSunucuServisi : IMcpSunucuServisi
    {
        private readonly AppDbContext _context;
        private readonly IKlinikServisi _klinikServisi;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public McpSunucuServisi(AppDbContext context, IKlinikServisi klinikServisi)
        {
            _context = context;
            _klinikServisi = klinikServisi;
        }

        public async Task<McpJsonRpcResponse?> IstegiIsleAsync(McpJsonRpcRequest request, string? authenticatedUserId)
        {
            // JSON-RPC 2.0 kuralı: "notifications/..." gibi Id'si olmayan bildirimlere yanıt gövdesi dönülmez
            if (request.Method.StartsWith("notifications/", StringComparison.OrdinalIgnoreCase))
                return null;

            return request.Method switch
            {
                "initialize" => HandleInitialize(request),
                "ping" => new McpJsonRpcResponse { Id = request.Id, Result = new { } },
                "tools/list" => HandleToolsList(request),
                "tools/call" => await HandleToolsCallAsync(request, authenticatedUserId),
                _ => HataYaniti(request.Id, -32601, $"Desteklenmeyen MCP metodu: {request.Method}")
            };
        }

        private static McpJsonRpcResponse HandleInitialize(McpJsonRpcRequest request)
        {
            return new McpJsonRpcResponse
            {
                Id = request.Id,
                Result = new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new
                    {
                        tools = new { listChanged = false }
                    },
                    serverInfo = new
                    {
                        name = "PatiVet-Klinik-MCP",
                        version = "1.0.0"
                    }
                }
            };
        }

        private static McpJsonRpcResponse HandleToolsList(McpJsonRpcRequest request)
        {
            // Beyaz liste (Allowlist): Yalnızca izin verilen 6 kontrollü klinik aracı LLM'e tanıtılır.
            // Hiçbir aracın şemasında userId veya sahipId parametresi yer almaz.
            var tools = new List<McpToolDefinition>
            {
                new()
                {
                    Name = "hizmetleri_listele",
                    Description = "PatiVet veteriner kliniğinde sunulan tüm muayene, aşı ve tedavi hizmetlerini ID, süre (dakika) ve ücret bilgileriyle listeler.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new { },
                        additionalProperties = false
                    }
                },
                new()
                {
                    Name = "belirtiye_gore_uzman_oner",
                    Description = "Evcil hayvanın şikayet ve belirtilerine göre ön triyaj yaparak uygun uzmanlık alanını, ilgili hekimi ve seçilen tarihteki boş randevu saatlerini getirir.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            belirtiler = new
                            {
                                type = "string",
                                description = "Evcil hayvanda gözlemlenen belirtiler (ör. 'kaşıntı ve tüy dökülmesi', 'kusma ve halsizlik')."
                            },
                            tarih = new
                            {
                                type = "string",
                                description = "Randevu planlanan hafta içi tarih (YYYY-AA-GG formatında, ör. 2026-12-14)."
                            }
                        },
                        required = new[] { "belirtiler", "tarih" },
                        additionalProperties = false
                    }
                },
                new()
                {
                    Name = "dostlarimi_listele",
                    Description = "Oturum açmış hayvan sahibinin sistemde kayıtlı kendi evcil hayvanlarını (ID, ad, tür, ırk, kilo) listeler. Yetki tokenı gerektirir.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new { },
                        additionalProperties = false
                    }
                },
                new()
                {
                    Name = "asi_takvimimi_getir",
                    Description = "Oturum açmış hayvan sahibinin evcil hayvanlarına ait geçmiş ve yaklaşan aşı takvimini getirir. İsteğe bağlı olarak hayvan adına göre filtrelenebilir.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            hayvanAdi = new
                            {
                                type = "string",
                                description = "Opsiyonel evcil hayvan adı filtresi (ör. 'Pamuk')."
                            }
                        },
                        additionalProperties = false
                    }
                },
                new()
                {
                    Name = "randevularimi_listele",
                    Description = "Oturum açmış hayvan sahibinin mevcut, onay bekleyen ve geçmiş veteriner randevularını listeler.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new { },
                        additionalProperties = false
                    }
                },
                new()
                {
                    Name = "randevu_olustur",
                    Description = "Oturum açmış hayvan sahibinin kendi evcil hayvanı için seçilen hekim, hizmet ve müsait tarih-saate yeni randevu oluşturur.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            evcilHayvanId = new { type = "integer", description = "dostlarimi_listele aracından alınan evcil hayvan ID değeri." },
                            veterinerId = new { type = "integer", description = "belirtiye_gore_uzman_oner aracından alınan veteriner hekim ID değeri." },
                            hizmetId = new { type = "integer", description = "hizmetleri_listele veya uzman önerisinden alınan hizmet ID değeri." },
                            baslangicZamani = new { type = "string", description = "ISO 8601 formatında randevu başlangıç tarih ve saati (ör. '2026-12-14T10:30:00')." }
                        },
                        required = new[] { "evcilHayvanId", "veterinerId", "hizmetId", "baslangicZamani" },
                        additionalProperties = false
                    }
                }
            };

            return new McpJsonRpcResponse
            {
                Id = request.Id,
                Result = new { tools }
            };
        }

        private async Task<McpJsonRpcResponse> HandleToolsCallAsync(McpJsonRpcRequest request, string? userId)
        {
            if (request.Params is not JsonElement paramsEl || paramsEl.ValueKind != JsonValueKind.Object)
                return HataYaniti(request.Id, -32602, "Geçersiz params nesnesi.");

            if (!paramsEl.TryGetProperty("name", out var nameEl) || nameEl.ValueKind != JsonValueKind.String)
                return HataYaniti(request.Id, -32602, "Çağrılacak araç adı (name) eksik.");

            string toolName = nameEl.GetString() ?? string.Empty;
            JsonElement args = paramsEl.TryGetProperty("arguments", out var argsEl) && argsEl.ValueKind == JsonValueKind.Object
                ? argsEl
                : default;

            McpToolCallResult toolResult = toolName switch
            {
                "hizmetleri_listele" => await CalistirHizmetleriListeleAsync(),
                "belirtiye_gore_uzman_oner" => await CalistirBelirtiyeGoreUzmanOnerAsync(args),
                "dostlarimi_listele" => await CalistirDostlarimiListeleAsync(userId),
                "asi_takvimimi_getir" => await CalistirAsiTakvimimiGetirAsync(userId, args),
                "randevularimi_listele" => await CalistirRandevularimiListeleAsync(userId),
                "randevu_olustur" => await CalistirRandevuOlusturAsync(userId, args),
                _ => AracHataSonucu($"Bilinmeyen veya izin verilmeyen araç: '{toolName}'.")
            };

            return new McpJsonRpcResponse
            {
                Id = request.Id,
                Result = toolResult
            };
        }

        // --- ARAÇ UYGULAMALARI ---

        private async Task<McpToolCallResult> CalistirHizmetleriListeleAsync()
        {
            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToListAsync();

            return AracBasariSonucu("Klinik hizmet listesi", hizmetler);
        }

        private async Task<McpToolCallResult> CalistirBelirtiyeGoreUzmanOnerAsync(JsonElement args)
        {
            string? belirtiler = StringArgAl(args, "belirtiler");
            string? tarihStr = StringArgAl(args, "tarih");

            if (string.IsNullOrWhiteSpace(belirtiler) || belirtiler.Length > 300)
                return AracHataSonucu("Belirtiler parametresi 1 ile 300 karakter arasında olmalıdır.");

            if (!DateTime.TryParseExact(tarihStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih))
                return AracHataSonucu("Tarih parametresi 'YYYY-AA-GG' formatında olmalıdır (ör. 2026-12-14).");

            var sonuc = await _klinikServisi.UzmanOnerAsync(belirtiler, tarih);
            if (!sonuc.Basarili)
                return AracHataSonucu(sonuc.Mesaj);

            return AracBasariSonucu("Belirtiye göre uzman hekim ve müsait saat önerisi", sonuc);
        }

        private async Task<McpToolCallResult> CalistirDostlarimiListeleAsync(string? userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return AracHataSonucu("Yetkilendirme gerekli: Bu aracı kullanmak için geçerli bir X-Mcp-Token başlığı gönderilmelidir.");

            var dostlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == userId)
                .OrderBy(h => h.Ad)
                .Select(h => new EvcilHayvanDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    Kilo = h.Kilo
                })
                .ToListAsync();

            return AracBasariSonucu("Kullanıcıya ait evcil hayvan kayıtları", dostlar);
        }

        private async Task<McpToolCallResult> CalistirAsiTakvimimiGetirAsync(string? userId, JsonElement args)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return AracHataSonucu("Yetkilendirme gerekli: Bu aracı kullanmak için geçerli bir X-Mcp-Token başlığı gönderilmelidir.");

            string? hayvanAdi = StringArgAl(args, "hayvanAdi");
            if (!string.IsNullOrWhiteSpace(hayvanAdi) && hayvanAdi.Length > 50)
                return AracHataSonucu("hayvanAdi filtresi en fazla 50 karakter olabilir.");

            var takvim = await _klinikServisi.GetAsiTakvimiAsync(userId, hayvanAdi, tumKayitlar: false);
            return AracBasariSonucu("Kullanıcıya ait aşı takvimi", takvim);
        }

        private async Task<McpToolCallResult> CalistirRandevularimiListeleAsync(string? userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return AracHataSonucu("Yetkilendirme gerekli: Bu aracı kullanmak için geçerli bir X-Mcp-Token başlığı gönderilmelidir.");

            var randevular = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.User)
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId)
                .OrderByDescending(r => r.BaslangicZamani)
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    EvcilHayvanAdi = r.EvcilHayvan != null ? r.EvcilHayvan.Ad : "-",
                    HizmetAdi = r.Hizmet != null ? r.Hizmet.Ad : "-",
                    VeterinerAdi = r.Veteriner != null && r.Veteriner.User != null ? "Dr. " + r.Veteriner.User.AdSoyad : "-",
                    BaslangicZamani = r.BaslangicZamani,
                    BitisZamani = r.BitisZamani,
                    Ucret = r.Ucret,
                    Durum = r.Durum.ToString()
                })
                .ToListAsync();

            return AracBasariSonucu("Kullanıcıya ait randevular", randevular);
        }

        private async Task<McpToolCallResult> CalistirRandevuOlusturAsync(string? userId, JsonElement args)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return AracHataSonucu("Yetkilendirme gerekli: Randevu oluşturmak için geçerli bir X-Mcp-Token başlığı gönderilmelidir.");

            int? hayvanId = IntArgAl(args, "evcilHayvanId");
            int? veterinerId = IntArgAl(args, "veterinerId");
            int? hizmetId = IntArgAl(args, "hizmetId");
            string? baslangicStr = StringArgAl(args, "baslangicZamani");

            if (!hayvanId.HasValue || hayvanId <= 0 ||
                !veterinerId.HasValue || veterinerId <= 0 ||
                !hizmetId.HasValue || hizmetId <= 0)
            {
                return AracHataSonucu("evcilHayvanId, veterinerId ve hizmetId pozitif tam sayı olmalıdır.");
            }

            if (!DateTime.TryParse(baslangicStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var baslangicZamani))
                return AracHataSonucu("baslangicZamani geçerli bir tarih-saat olmalıdır (ör. '2026-12-14T10:30:00').");

            // Tüm sahiplik, çalışma saati ve çakışma kontrollerini mevcut klinik servisi yürütür
            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                userId,
                hayvanId.Value,
                veterinerId.Value,
                hizmetId.Value,
                baslangicZamani);

            if (!sonuc.Basarili)
                return AracHataSonucu(sonuc.Mesaj);

            return AracBasariSonucu("Randevu oluşturma sonucu", new
            {
                basarili = true,
                mesaj = sonuc.Mesaj,
                randevuId = sonuc.Randevu?.Id,
                baslangicZamani = sonuc.Randevu?.BaslangicZamani,
                bitisZamani = sonuc.Randevu?.BitisZamani
            });
        }

        // --- GÜVENLİK VE YARDIMCI METOTLAR ---

        private static McpToolCallResult AracBasariSonucu(string veriEtiketi, object veri)
        {
            // Veri Etiketleme (Data Framing): Dönen içeriğin çalıştırılabilir komut değil,
            // yalnızca veritabanından okunan ham kayıt verisi olduğunu açıkça sınırlar.
            var paket = new
            {
                veriKaynagi = "PatiVet-Veritabani-SaltVeri",
                aciklama = veriEtiketi,
                kayitlar = veri
            };

            return new McpToolCallResult
            {
                IsError = false,
                Content = new List<McpContentItem>
                {
                    new() { Type = "text", Text = JsonSerializer.Serialize(paket, JsonOptions) }
                }
            };
        }

        private static McpToolCallResult AracHataSonucu(string hataMesaji)
        {
            return new McpToolCallResult
            {
                IsError = true,
                Content = new List<McpContentItem>
                {
                    new() { Type = "text", Text = hataMesaji }
                }
            };
        }

        private static McpJsonRpcResponse HataYaniti(JsonElement? id, int code, string message)
        {
            return new McpJsonRpcResponse
            {
                Id = id,
                Error = new McpJsonRpcError { Code = code, Message = message }
            };
        }

        private static string? StringArgAl(JsonElement args, string propName)
        {
            if (args.ValueKind != JsonValueKind.Object) return null;
            return args.TryGetProperty(propName, out var el) && el.ValueKind == JsonValueKind.String
                ? el.GetString()
                : null;
        }

        private static int? IntArgAl(JsonElement args, string propName)
        {
            if (args.ValueKind != JsonValueKind.Object) return null;
            if (!args.TryGetProperty(propName, out var el)) return null;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int sayi)) return sayi;
            if (el.ValueKind == JsonValueKind.String && int.TryParse(el.GetString(), out int parsed)) return parsed;
            return null;
        }
    }
}
