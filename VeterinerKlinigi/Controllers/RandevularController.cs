using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    // Giriş yapmış herkes (Admin, Veteriner, Üye) randevu sayfalarına girebilir,
    // ama herkes SADECE kendi görmesi gereken randevuları görür (RandevuSorgusu).
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu + "," + IdentityTohumu.UyeRolu)]
    public class RandevularController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RandevuServisi _servis; // çakışma/müsaitlik kuralları burada

        public RandevularController(ApplicationDbContext context,
            UserManager<IdentityUser> userManager, RandevuServisi servis)
        {
            _context = context;
            _userManager = userManager;
            _servis = servis;
        }

        // Rol bazlı filtre: id değiştirerek başkasının randevusunu görmeyi engeller.
        // Admin: hepsi. Veteriner: kendi randevuları. Üye: kendi hayvanlarının randevuları.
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

        // Randevu alırken seçilebilecek hayvanlar: Üye sadece kendi hayvanlarını seçer.
        private IQueryable<Hayvan> HayvanSorgusu()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var sorgu = _context.Hayvanlar.AsQueryable();
            if (User.IsInRole(IdentityTohumu.AdminRolu)) return sorgu;
            return sorgu.Where(h => h.HayvanSahibi.KullaniciId == kullaniciId);
        }

        // Create sayfasındaki açılır listeleri (dropdown) doldurur.
        private async Task ListeleriHazirla(int? hayvanId = null, int? veterinerId = null, int? hizmetId = null)
        {
            var hayvanlar = await HayvanSorgusu().OrderBy(h => h.Ad).ToListAsync();
            var veterinerler = await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
            var hizmetler = (await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync())
                .Select(h => new { h.Id, Etiket = h.Ad + " (" + h.SureDakika + " dk)" });

            ViewData["HayvanId"] = new SelectList(hayvanlar, "Id", "Ad", hayvanId);
            ViewData["VeterinerId"] = new SelectList(veterinerler, "Id", "AdSoyad", veterinerId);
            ViewData["HizmetId"] = new SelectList(hizmetler, "Id", "Etiket", hizmetId);
        }

        // GET: /Randevular  -> kişinin görebildiği randevuların listesi
        public async Task<IActionResult> Index()
        {
            var liste = await RandevuSorgusu().OrderByDescending(r => r.BaslangicZamani).ToListAsync();
            return View(liste);
        }

        // GET: /Randevular/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var randevu = await RandevuSorgusu().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound(); // başkasının randevusu da 404 verir
            return View(randevu);
        }

        // GET: randevu alma formu (sadece Üye ve Admin)
        [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.UyeRolu)]
        public async Task<IActionResult> Create()
        {
            await ListeleriHazirla();
            return View();
        }

        // POST: randevu oluşturur. Kurallar RandevuServisi'nde kontrol edilir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.UyeRolu)]
        public async Task<IActionResult> Create(int hayvanId, int veterinerId, int hizmetId,
            DateTime tarih, string? saat, string? sikayet)
        {
            // Üye başkasının hayvanı için randevu alamaz
            if (!await HayvanSorgusu().AnyAsync(h => h.Id == hayvanId))
                return NotFound();

            string? hata = null;
            DateTime baslangic = default;
            if (tarih == default)
                hata = "Lütfen bir tarih seçin.";
            else if (string.IsNullOrEmpty(saat) || !TimeOnly.TryParse(saat, out var s))
                hata = "Lütfen listeden bir saat seçin.";
            else
            {
                baslangic = tarih.Date + s.ToTimeSpan();
                var sonuc = await _servis.OlusturAsync(hayvanId, veterinerId, hizmetId, baslangic, sikayet);
                if (sonuc.Basarili)
                {
                    TempData["Basari"] = "Randevu talebiniz alındı. Onay bekleniyor.";
                    return RedirectToAction(nameof(Index));
                }
                hata = sonuc.Hata;
            }

            // Hata varsa formu seçili değerlerle geri göster
            ModelState.AddModelError("", hata ?? "Randevu oluşturulamadı.");
            await ListeleriHazirla(hayvanId, veterinerId, hizmetId);
            ViewData["Tarih"] = tarih == default ? "" : tarih.ToString("yyyy-MM-dd");
            ViewData["Sikayet"] = sikayet;
            return View();
        }

        // GET: seçilen veteriner/hizmet/tarih için boş saatler (formdaki JavaScript çağırır)
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int veterinerId, int hizmetId, DateTime tarih)
        {
            var saatler = await _servis.UygunSaatleriGetirAsync(veterinerId, hizmetId, DateOnly.FromDateTime(tarih));
            return Json(saatler.Select(s => s.ToString("HH:mm")));
        }

        // POST: Admin/Veteriner onaylar, reddeder veya tamamlar ve muayene notunu yazar
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
        public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu durum, string? veterinerNotu)
        {
            var randevu = await RandevuSorgusu().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            // İzin verilen geçişler: Bekliyor -> Onaylandı/Reddedildi, Onaylandı -> Tamamlandı
            bool gecerli =
                (randevu.Durum == RandevuDurumu.Bekliyor &&
                    (durum == RandevuDurumu.Onaylandi || durum == RandevuDurumu.Reddedildi)) ||
                (randevu.Durum == RandevuDurumu.Onaylandi && durum == RandevuDurumu.Tamamlandi);
            if (!gecerli)
            {
                TempData["Hata"] = "Bu randevunun durumu bu şekilde değiştirilemez.";
                return RedirectToAction(nameof(Details), new { id });
            }

            randevu.Durum = durum;
            if (!string.IsNullOrWhiteSpace(veterinerNotu))
                randevu.VeterinerNotu = veterinerNotu.Trim();
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Randevu durumu güncellendi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Üye kendi randevusunu iptal eder (Admin de iptal edebilir)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.UyeRolu)]
        public async Task<IActionResult> Iptal(int id)
        {
            var randevu = await RandevuSorgusu().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if ((randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                || randevu.BaslangicZamani <= DateTime.Now)
            {
                TempData["Hata"] = "Bu randevu iptal edilemez.";
                return RedirectToAction(nameof(Details), new { id });
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: silme onay sayfası (sadece Admin)
        [Authorize(Roles = IdentityTohumu.AdminRolu)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var randevu = await RandevuSorgusu().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();
            return View(randevu);
        }

        // POST: silme (sadece Admin)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = IdentityTohumu.AdminRolu)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu != null)
            {
                _context.Randevular.Remove(randevu);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}