using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

// Veteriner müsaitlik saatleri. Admin hepsini yönetir; Veteriner sadece KENDİSİNİNKİNİ.
[Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.VeterinerRolu)]
public class VeterinerMusaitlikleriController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerMusaitlikleriController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private bool AdminMi => User.IsInRole(IdentityTohumu.AdminRolu);

    // YETKİ FİLTRESİ: Admin tüm kayıtları, Veteriner sadece kendi kayıtlarını görür.
    private IQueryable<VeterinerMusaitlik> MusaitlikSorgusu()
    {
        var sorgu = _context.VeterinerMusaitlikleri.Include(m => m.Veteriner).AsQueryable();
        if (!AdminMi)
        {
            var kullaniciId = _userManager.GetUserId(User);
            sorgu = sorgu.Where(m => m.Veteriner!.KullaniciId == kullaniciId);
        }
        return sorgu;
    }

    private async Task<int?> GirisYapanVeterinerIdAsync()
    {
        var kullaniciId = _userManager.GetUserId(User);
        return await _context.Veterinerler
            .Where(v => v.KullaniciId == kullaniciId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
    }

    // Açılır listeler: Veteriner (sadece Admin için) ve Gün (Türkçe isimlerle)
    private void ListeleriHazirla(int? veterinerId = null, DayOfWeek? gun = null)
    {
        ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "AdSoyad", veterinerId);

        var tr = new CultureInfo("tr-TR");
        var gunler = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        }.Select(g => new { Deger = (int)g, Ad = tr.DateTimeFormat.GetDayName(g) });
        ViewData["Gun"] = new SelectList(gunler, "Deger", "Ad", gun.HasValue ? (int)gun.Value : null);
    }

    // Aynı veterinerin aynı günündeki başka bir aralıkla çakışıyor mu? (sunucu tarafı kontrol)
    // İki aralık çakışır eğer: yeniBaşlangıç < eskiBitiş VE yeniBitiş > eskiBaşlangıç
    private async Task CakismaKontrolEtAsync(VeterinerMusaitlik m)
    {
        bool cakisiyor = await _context.VeterinerMusaitlikleri.AnyAsync(x =>
            x.Id != m.Id &&
            x.VeterinerId == m.VeterinerId &&
            x.Gun == m.Gun &&
            m.BaslangicSaati < x.BitisSaati &&
            m.BitisSaati > x.BaslangicSaati);

        if (cakisiyor)
        {
            ModelState.AddModelError("", "Bu veterinerin aynı günde çakışan bir müsaitlik aralığı zaten var.");
        }
    }

    // GET: /VeterinerMusaitlikleri
    public async Task<IActionResult> Index()
    {
        var liste = await MusaitlikSorgusu()
            .OrderBy(m => m.VeterinerId).ThenBy(m => m.Gun).ThenBy(m => m.BaslangicSaati)
            .ToListAsync();
        return View(liste);
    }

    // GET: /VeterinerMusaitlikleri/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var musaitlik = await MusaitlikSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (musaitlik == null)
        {
            return NotFound();
        }

        return View(musaitlik);
    }

    // GET: /VeterinerMusaitlikleri/Create
    public IActionResult Create()
    {
        ListeleriHazirla();
        return View();
    }

    // POST: /VeterinerMusaitlikleri/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
    {
        // Veteriner ise kendi Id'si atanır (formdan alınmaz)
        if (!AdminMi)
        {
            var vetId = await GirisYapanVeterinerIdAsync();
            if (vetId == null)
            {
                ModelState.AddModelError("", "Veteriner kaydınız bulunamadı.");
            }
            else
            {
                musaitlik.VeterinerId = vetId.Value;
                ModelState.Remove(nameof(VeterinerMusaitlik.VeterinerId));
            }
        }

        if (ModelState.IsValid)
        {
            await CakismaKontrolEtAsync(musaitlik);
        }

        if (ModelState.IsValid)
        {
            _context.Add(musaitlik);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ListeleriHazirla(musaitlik.VeterinerId, musaitlik.Gun);
        return View(musaitlik);
    }

    // GET: /VeterinerMusaitlikleri/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var musaitlik = await MusaitlikSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (musaitlik == null)
        {
            return NotFound();
        }
        ListeleriHazirla(musaitlik.VeterinerId, musaitlik.Gun);
        return View(musaitlik);
    }

    // POST: /VeterinerMusaitlikleri/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
    {
        if (id != musaitlik.Id)
        {
            return NotFound();
        }

        var mevcut = await MusaitlikSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (mevcut == null)
        {
            return NotFound();
        }

        // Veteriner için sahip değişmez; mevcut veteriner korunur
        if (!AdminMi)
        {
            musaitlik.VeterinerId = mevcut.VeterinerId;
            ModelState.Remove(nameof(VeterinerMusaitlik.VeterinerId));
        }

        if (ModelState.IsValid)
        {
            await CakismaKontrolEtAsync(musaitlik);
        }

        if (ModelState.IsValid)
        {
            mevcut.VeterinerId = musaitlik.VeterinerId;
            mevcut.Gun = musaitlik.Gun;
            mevcut.BaslangicSaati = musaitlik.BaslangicSaati;
            mevcut.BitisSaati = musaitlik.BitisSaati;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ListeleriHazirla(musaitlik.VeterinerId, musaitlik.Gun);
        return View(musaitlik);
    }

    // GET: /VeterinerMusaitlikleri/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var musaitlik = await MusaitlikSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (musaitlik == null)
        {
            return NotFound();
        }

        return View(musaitlik);
    }

    // POST: /VeterinerMusaitlikleri/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var musaitlik = await MusaitlikSorgusu().FirstOrDefaultAsync(m => m.Id == id);
        if (musaitlik != null)
        {
            _context.VeterinerMusaitlikleri.Remove(musaitlik);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}