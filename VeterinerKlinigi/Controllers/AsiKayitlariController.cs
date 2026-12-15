using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

// Aşı kayıtları. Admin ve Veteriner yönetir; Üye sadece KENDİ hayvanlarının kayıtlarını görür.
[Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu + "," + IdentityTohumu.UyeRolu)]
public class AsiKayitlariController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AsiKayitlariController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private bool AdminMi => User.IsInRole(IdentityTohumu.AdminRolu);
    private bool YonetimMi => AdminMi || User.IsInRole(IdentityTohumu.VeterinerRolu);

    // YETKİ FİLTRESİ: Admin ve Veteriner tüm kayıtları, Üye sadece kendi hayvanlarının
    // kayıtlarını görür. Tüm sayfalar bu sorgudan geçtiği için başkasının kaydına
    // id yazarak ulaşılamaz (404 döner).
    private IQueryable<AsiKaydi> AsiSorgusu()
    {
        var sorgu = _context.AsiKayitlari
            .Include(a => a.Hayvan).ThenInclude(h => h!.HayvanSahibi)
            .Include(a => a.Veteriner)
            .AsQueryable();

        if (!YonetimMi)
        {
            var kullaniciId = _userManager.GetUserId(User);
            sorgu = sorgu.Where(a => a.Hayvan!.HayvanSahibi!.KullaniciId == kullaniciId);
        }
        return sorgu;
    }

    // Giriş yapan veterinerin Veteriner tablosundaki Id'si (Admin ise null)
    private async Task<int?> GirisYapanVeterinerIdAsync()
    {
        var kullaniciId = _userManager.GetUserId(User);
        return await _context.Veterinerler
            .Where(v => v.KullaniciId == kullaniciId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
    }

    // Formdaki açılır listeleri doldurur
    private void ListeleriHazirla(int? hayvanId = null, int? veterinerId = null)
    {
        // Hayvan listesinde "Pamuk (Ayşe Demir)" gibi sahibiyle birlikte gösteririz
        var hayvanlar = _context.Hayvanlar
            .Include(h => h.HayvanSahibi)
            .Select(h => new { h.Id, Etiket = h.Ad + " (" + h.HayvanSahibi!.AdSoyad + ")" })
            .ToList();
        ViewData["HayvanId"] = new SelectList(hayvanlar, "Id", "Etiket", hayvanId);
        ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "AdSoyad", veterinerId);
    }

    // Tarih kurallarını kontrol eder (sunucu tarafı doğrulama)
    private void TarihleriDogrula(AsiKaydi asi)
    {
        if (asi.UygulamaTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(AsiKaydi.UygulamaTarihi), "Uygulama tarihi gelecekte olamaz.");
        }
        if (asi.SonrakiAsiTarihi != null && asi.SonrakiAsiTarihi.Value.Date <= asi.UygulamaTarihi.Date)
        {
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiAsiTarihi), "Sonraki aşı tarihi uygulama tarihinden sonra olmalı.");
        }
    }

    // GET: /AsiKayitlari
    public async Task<IActionResult> Index()
    {
        return View(await AsiSorgusu().OrderByDescending(a => a.UygulamaTarihi).ToListAsync());
    }

    // GET: /AsiKayitlari/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asiKaydi = await AsiSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (asiKaydi == null)
        {
            return NotFound();
        }

        return View(asiKaydi);
    }

    // GET: /AsiKayitlari/Create  (sadece Admin ve Veteriner)
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
    public IActionResult Create()
    {
        ListeleriHazirla();
        return View();
    }

    // POST: /AsiKayitlari/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
    public async Task<IActionResult> Create(
        [Bind("Id,HayvanId,AsiAdi,UygulamaTarihi,SonrakiAsiTarihi,VeterinerId,Not")] AsiKaydi asiKaydi)
    {
        TarihleriDogrula(asiKaydi);

        // Veteriner ise "uygulayan veteriner" formdan alınmaz, giriş yapan veteriner atanır
        if (!AdminMi)
        {
            asiKaydi.VeterinerId = await GirisYapanVeterinerIdAsync();
        }

        if (ModelState.IsValid)
        {
            _context.Add(asiKaydi);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ListeleriHazirla(asiKaydi.HayvanId, asiKaydi.VeterinerId);
        return View(asiKaydi);
    }

    // GET: /AsiKayitlari/Edit/5
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asiKaydi = await AsiSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (asiKaydi == null)
        {
            return NotFound();
        }
        ListeleriHazirla(asiKaydi.HayvanId, asiKaydi.VeterinerId);
        return View(asiKaydi);
    }

    // POST: /AsiKayitlari/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,HayvanId,AsiAdi,UygulamaTarihi,SonrakiAsiTarihi,VeterinerId,Not")] AsiKaydi asiKaydi)
    {
        if (id != asiKaydi.Id)
        {
            return NotFound();
        }

        var mevcut = await AsiSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (mevcut == null)
        {
            return NotFound();
        }

        TarihleriDogrula(asiKaydi);

        if (ModelState.IsValid)
        {
            mevcut.HayvanId = asiKaydi.HayvanId;
            mevcut.AsiAdi = asiKaydi.AsiAdi;
            mevcut.UygulamaTarihi = asiKaydi.UygulamaTarihi;
            mevcut.SonrakiAsiTarihi = asiKaydi.SonrakiAsiTarihi;
            mevcut.Not = asiKaydi.Not;
            if (AdminMi)
            {
                mevcut.VeterinerId = asiKaydi.VeterinerId; // veterineri sadece Admin değiştirebilir
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ListeleriHazirla(asiKaydi.HayvanId, asiKaydi.VeterinerId);
        return View(asiKaydi);
    }

    // GET: /AsiKayitlari/Delete/5
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asiKaydi = await AsiSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (asiKaydi == null)
        {
            return NotFound();
        }

        return View(asiKaydi);
    }

    // POST: /AsiKayitlari/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asiKaydi = await AsiSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (asiKaydi != null)
        {
            _context.AsiKayitlari.Remove(asiKaydi);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}