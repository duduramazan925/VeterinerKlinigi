using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    // Bilgi amaçlı REST uçları: veteriner listesi, uygun saatler, aşı takvimi.
    // Giriş yapmış herkes erişebilir; aşı takvimi için ek olarak sahiplik kontrolü vardır.
    [ApiController]
    [Route("api")]
    [Authorize]
    public class BilgiApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RandevuServisi _servis;

        public BilgiApiController(ApplicationDbContext context,
            UserManager<IdentityUser> userManager, RandevuServisi servis)
        {
            _context = context;
            _userManager = userManager;
            _servis = servis;
        }

        // GET /api/veterinerler?uzmanlik=cerrahi&klinikId=1
        // Filtreler isteğe bağlı. Sonuç: 200 OK + VeterinerDto listesi.
        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> Veterinerler(string? uzmanlik, int? klinikId)
        {
            var sorgu = _context.Veterinerler.Include(v => v.Klinik).AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
                sorgu = sorgu.Where(v => v.Uzmanlik.Contains(uzmanlik));
            if (klinikId != null)
                sorgu = sorgu.Where(v => v.KlinikId == klinikId);

            // Select: veritabanı sınıfını DTO'ya çevirir (sadece gereken alanlar)
            var liste = await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    Uzmanlik = v.Uzmanlik,
                    KlinikAdi = v.Klinik.Ad
                })
                .ToListAsync();
            return Ok(liste);
        }

        // GET /api/veterinerler/1/uygun-saatler?hizmetId=1&tarih=2026-12-22
        // O gün veterinerin boş başlangıç saatleri. Veteriner/hizmet yoksa 404.
        [HttpGet("veterinerler/{id:int}/uygun-saatler")]
        public async Task<ActionResult<UygunSaatDto>> UygunSaatler(int id, int hizmetId, DateTime tarih)
        {
            if (!await _context.Veterinerler.AnyAsync(v => v.Id == id))
                return NotFound(new { hata = "Veteriner bulunamadı." });
            if (!await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId))
                return NotFound(new { hata = "Hizmet bulunamadı." });

            var saatler = await _servis.UygunSaatleriGetirAsync(id, hizmetId, DateOnly.FromDateTime(tarih));
            return Ok(new UygunSaatDto
            {
                VeterinerId = id,
                HizmetId = hizmetId,
                Tarih = tarih.ToString("yyyy-MM-dd"),
                Saatler = saatler.Select(s => s.ToString("HH:mm")).ToList()
            });
        }

        // GET /api/hayvanlar/1/asi-takvimi -> yaklaşan aşı tarihleri
        // Üye sadece kendi hayvanının takvimini görür, başkasınınki 404 verir.
        [HttpGet("hayvanlar/{id:int}/asi-takvimi")]
        public async Task<ActionResult<List<AsiTakvimiDto>>> AsiTakvimi(int id)
        {
            var hayvanSorgusu = _context.Hayvanlar.AsQueryable();
            if (User.IsInRole(IdentityTohumu.UyeRolu))
            {
                var kullaniciId = _userManager.GetUserId(User);
                hayvanSorgusu = hayvanSorgusu.Where(h => h.HayvanSahibi.KullaniciId == kullaniciId);
            }
            if (!await hayvanSorgusu.AnyAsync(h => h.Id == id))
                return NotFound(new { hata = "Hayvan bulunamadı." });

            var kayitlar = await _servis.AsiTakvimiAsync(id);
            return Ok(kayitlar.Select(a => new AsiTakvimiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                UygulamaTarihi = a.UygulamaTarihi,
                SonrakiAsiTarihi = a.SonrakiAsiTarihi
            }).ToList());
        }
    }
}