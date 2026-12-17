using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Services
{
    public class VeterinerServisi : IVeterinerServisi
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerServisi(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<List<Veteriner>> GetVeterinerlerAsync()
        {
            return await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .ToListAsync();
        }

        public async Task<List<Hizmet>> GetHizmetSecenekleriAsync()
        {
            return await _context.Hizmetler.AsNoTracking().ToListAsync();
        }

        public async Task<VeterinerFormViewModel?> GetFormAsync(int id)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return null;

            return new VeterinerFormViewModel
            {
                Id = veteriner.Id,
                AdSoyad = veteriner.User?.AdSoyad ?? "",
                Email = veteriner.User?.Email ?? "",
                UzmanlikAlani = veteriner.UzmanlikAlani,
                MusaitlikBaslangic = veteriner.MusaitlikBaslangic,
                MusaitlikBitis = veteriner.MusaitlikBitis,
                SecilenHizmetIdler = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList()
            };
        }

        public async Task<Veteriner?> GetByUserIdAsync(string userId)
        {
            return await _context.Veterinerler
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.User != null && v.User.Id == userId);
        }

        public async Task<IslemSonucu> OlusturAsync(VeterinerFormViewModel model)
        {
            var hatalar = Dogrula(model, sifreZorunlu: true);
            if (hatalar.Any())
                return new IslemSonucu { Basarili = false, AlanHatalari = hatalar };

            IDbContextTransaction? transaction = null;
            if (_context.Database.CurrentTransaction == null)
                transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var yeniUser = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    AdSoyad = model.AdSoyad,
                    EmailConfirmed = true
                };

                var userSonuc = await _userManager.CreateAsync(yeniUser, model.Sifre!);
                if (!userSonuc.Succeeded)
                {
                    return HataSonucu(userSonuc.Errors);
                }

                var rolSonuc = await _userManager.AddToRoleAsync(yeniUser, KlinikSabitleri.RolVeteriner);
                if (!rolSonuc.Succeeded)
                {
                    return HataSonucu(rolSonuc.Errors);
                }

                var veteriner = new Veteriner
                {
                    UserId = yeniUser.Id,
                    UzmanlikAlani = model.UzmanlikAlani,
                    MusaitlikBaslangic = model.MusaitlikBaslangic,
                    MusaitlikBitis = model.MusaitlikBitis
                };

                foreach (var hizmetId in model.SecilenHizmetIdler)
                    veteriner.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hizmetId });

                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();

                if (transaction != null)
                    await transaction.CommitAsync();

                return IslemSonucu.BasariliSonuc($"Dr. {model.AdSoyad} sisteme başarıyla eklendi.");
            }
            finally
            {
                if (transaction != null)
                    await transaction.DisposeAsync();
            }
        }

        public async Task<IslemSonucu> GuncelleAsync(int id, VeterinerFormViewModel model)
        {
            var hatalar = Dogrula(model, sifreZorunlu: false);
            if (hatalar.Any())
                return new IslemSonucu { Basarili = false, AlanHatalari = hatalar };

            var veteriner = await _context.Veterinerler
                .Include(v => v.User)
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return new IslemSonucu { Basarili = false, Bulunamadi = true };

            // E-posta değişiyorsa başka bir hesapta kullanılmadığını doğrula
            var ayniEposta = await _userManager.FindByEmailAsync(model.Email);
            var ayniKullaniciAdi = await _userManager.FindByNameAsync(model.Email);
            if ((ayniEposta != null && ayniEposta.Id != veteriner.UserId) ||
                (ayniKullaniciAdi != null && ayniKullaniciAdi.Id != veteriner.UserId))
            {
                return new IslemSonucu
                {
                    Basarili = false,
                    AlanHatalari = new List<AlanHatasi>
                    {
                        new() { Alan = "Email", Mesaj = "Bu e-posta adresi başka bir hesap tarafından kullanılıyor." }
                    }
                };
            }

            IDbContextTransaction? transaction = null;
            if (_context.Database.CurrentTransaction == null)
                transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                veteriner.UzmanlikAlani = model.UzmanlikAlani;
                veteriner.MusaitlikBaslangic = model.MusaitlikBaslangic;
                veteriner.MusaitlikBitis = model.MusaitlikBitis;

                if (veteriner.User != null)
                {
                    veteriner.User.AdSoyad = model.AdSoyad;
                    veteriner.User.Email = model.Email;
                    veteriner.User.UserName = model.Email;
                    var updateSonuc = await _userManager.UpdateAsync(veteriner.User);
                    if (!updateSonuc.Succeeded)
                    {
                        return HataSonucu(updateSonuc.Errors);
                    }
                }

                veteriner.VeterinerHizmetler.Clear();
                foreach (var hizmetId in model.SecilenHizmetIdler)
                {
                    veteriner.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = veteriner.Id,
                        HizmetId = hizmetId
                    });
                }

                await _context.SaveChangesAsync();

                if (transaction != null)
                    await transaction.CommitAsync();

                return IslemSonucu.BasariliSonuc("Veteriner hekim bilgileri güncellendi.");
            }
            finally
            {
                if (transaction != null)
                    await transaction.DisposeAsync();
            }
        }

        public async Task<IslemSonucu> SilAsync(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Randevular)
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return new IslemSonucu { Basarili = false, Bulunamadi = true };

            if (veteriner.Randevular.Any())
            {
                return new IslemSonucu
                {
                    Basarili = false,
                    Mesaj = "Üzerinde randevu kaydı bulunan veteriner hekim silinemez."
                };
            }

            IDbContextTransaction? transaction = null;
            if (_context.Database.CurrentTransaction == null)
                transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var user = veteriner.User;
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();

                if (user != null)
                {
                    var deleteSonuc = await _userManager.DeleteAsync(user);
                    if (!deleteSonuc.Succeeded)
                    {
                        return HataSonucu(deleteSonuc.Errors);
                    }
                }

                if (transaction != null)
                    await transaction.CommitAsync();

                return IslemSonucu.BasariliSonuc("Veteriner hekim kaydı silindi.");
            }
            finally
            {
                if (transaction != null)
                    await transaction.DisposeAsync();
            }
        }

        private static List<AlanHatasi> Dogrula(VeterinerFormViewModel model, bool sifreZorunlu)
        {
            var hatalar = new List<AlanHatasi>();

            if (sifreZorunlu && string.IsNullOrWhiteSpace(model.Sifre))
            {
                hatalar.Add(new AlanHatasi
                {
                    Alan = "Sifre",
                    Mesaj = "Yeni veteriner hesabı için şifre zorunludur."
                });
            }

            if (model.MusaitlikBitis <= model.MusaitlikBaslangic)
            {
                hatalar.Add(new AlanHatasi
                {
                    Alan = "MusaitlikBitis",
                    Mesaj = "Bitiş saati başlangıç saatinden sonra olmalıdır."
                });
            }

            return hatalar;
        }

        private static IslemSonucu HataSonucu(IEnumerable<IdentityError> errors)
        {
            return new IslemSonucu
            {
                Basarili = false,
                AlanHatalari = errors
                    .Select(e => new AlanHatasi { Alan = string.Empty, Mesaj = e.Description })
                    .ToList()
            };
        }
    }
}
