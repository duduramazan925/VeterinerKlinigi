using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    // REST API: sayfa yerine JSON veri döner. Adresi: /api/randevular
    // [ApiController]: model doğrulaması (DTO'daki kurallar) bozuksa otomatik 400 döner.
    // MVC denetleyicisiyle aynı RandevuServisi'ni kullanır, kurallar aynıdır.
    [ApiController]
    [Route("api/randevular")]
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu + "," + IdentityTohumu.UyeRolu)]
    public class RandevularApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RandevuServisi _servis;

        public RandevularApiController(ApplicationDbContext context,
            UserManager<IdentityUser> userManager, RandevuServisi servis)
        {
            _context = context;
            _userManager = userManager;
            _servis = servis;
        }

        // Rol bazlı filtre (id değiştirerek başkasının verisini görmeyi engeller)
        private IQueryable<Randevu> RandevuSorgusu()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var sorgu = _context.Randevular
                .Include(r => r.Hayvan).ThenInclude(h => h.HayvanSahibi)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (User.IsInRole(IdentityTohumu.AdminRolu)) return sorgu;
            if (User.IsInRole(IdentityTohumu.VeterinerRolu))
                return sorgu.Where(r => r.Veteriner.KullaniciId == kullaniciId);
            return sorgu.Where(r => r.Hayvan.HayvanSahibi.KullaniciId == kullaniciId);
        }

        // Randevu varlığını (Randevu) dışarıya verilecek DTO'ya çevirir
        private static RandevuDto DtoYap(Randevu r) => new RandevuDto
        {
            Id = r.Id,
            HayvanId = r.HayvanId,
            HayvanAdi = r.Hayvan.Ad,
            VeterinerId = r.VeterinerId,
            VeterinerAdi = r.Veteriner.AdSoyad,
            HizmetId = r.HizmetId,
            HizmetAdi = r.Hizmet.Ad,
            BaslangicZamani = r.BaslangicZamani,
            BitisZamani = r.BitisZamani,
            Durum = r.Durum.ToString(),
            Sikayet = r.Sikayet,
            VeterinerNotu = r.VeterinerNotu
        };

        // GET /api/randevular?durum=Bekliyor&veterinerId=1&hayvanId=2&baslangic=2026-12-01&bitis=2026-12-31
        // Tüm filtreler isteğe bağlı. Sonuç: 200 OK + RandevuDto listesi.
        [HttpGet]
        public async Task<ActionResult<List<RandevuDto>>> Listele(
            RandevuDurumu? durum, int? veterinerId, int? hayvanId,
            DateTime? baslangic, DateTime? bitis)
        {
            var sorgu = RandevuSorgusu();

            // LINQ filtreleri: parametre geldiyse Where ekle
            if (durum != null) sorgu = sorgu.Where(r => r.Durum == durum);
            if (veterinerId != null) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId);
            if (hayvanId != null) sorgu = sorgu.Where(r => r.HayvanId == hayvanId);
            if (baslangic != null) sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic);
            if (bitis != null) sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value.Date.AddDays(1));

            var liste = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
            return Ok(liste.Select(DtoYap).ToList());
        }

        // GET /api/randevular/5  -> 200 OK veya 404 Not Found
        [HttpGet("{id:int}")]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            var randevu = await RandevuSorgusu().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();
            return Ok(DtoYap(randevu));
        }

        // POST /api/randevular  -> 201 Created, kural ihlalinde 400, hayvan bulunamazsa 404
        [HttpPost]
        [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.UyeRolu)]
        public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
        {
            // Üye başkasının hayvanına randevu alamaz
            var kullaniciId = _userManager.GetUserId(User);
            var hayvanSorgusu = _context.Hayvanlar.AsQueryable();
            if (!User.IsInRole(IdentityTohumu.AdminRolu))
                hayvanSorgusu = hayvanSorgusu.Where(h => h.HayvanSahibi.KullaniciId == kullaniciId);
            if (!await hayvanSorgusu.AnyAsync(h => h.Id == dto.HayvanId))
                return NotFound(new { hata = "Hayvan bulunamadı." });

            var sonuc = await _servis.OlusturAsync(dto.HayvanId, dto.VeterinerId, dto.HizmetId,
                dto.BaslangicZamani, dto.Sikayet);
            if (!sonuc.Basarili)
                return BadRequest(new { hata = sonuc.Hata });

            var olusan = await RandevuSorgusu().FirstAsync(r => r.Id == sonuc.Randevu!.Id);
            // 201 Created + Location başlığı (yeni kaynağın adresi)
            return CreatedAtAction(nameof(Getir), new { id = olusan.Id }, DtoYap(olusan));
        }

        // PUT /api/randevular/5/durum -> Admin/Veteriner onaylar, reddeder, tamamlar
        [HttpPut("{id:int}/durum")]
        [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
        public async Task<ActionResult<RandevuDto>> DurumDegistir(int id, RandevuDurumDto dto)
        {
            var randevu = await RandevuSorgusu().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            bool gecerli =
                (randevu.Durum == RandevuDurumu.Bekliyor &&
                    (dto.Durum == RandevuDurumu.Onaylandi || dto.Durum == RandevuDurumu.Reddedildi)) ||
                (randevu.Durum == RandevuDurumu.Onaylandi && dto.Durum == RandevuDurumu.Tamamlandi);
            if (!gecerli)
                return BadRequest(new { hata = "Bu randevunun durumu bu şekilde değiştirilemez." });

            randevu.Durum = dto.Durum;
            if (!string.IsNullOrWhiteSpace(dto.VeterinerNotu))
                randevu.VeterinerNotu = dto.VeterinerNotu.Trim();
            await _context.SaveChangesAsync();
            return Ok(DtoYap(randevu));
        }

        // DELETE /api/randevular/5 -> sadece Admin, başarılıysa 204 No Content
        [HttpDelete("{id:int}")]
        [Authorize(Roles = IdentityTohumu.AdminRolu)]
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();
            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}