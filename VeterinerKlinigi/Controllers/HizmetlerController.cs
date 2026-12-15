using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

// Hizmetler (muayene, aşı, ameliyat gibi) için CRUD sayfalarını yönetir.
// [Authorize(Roles = "Admin")]: sadece Admin rolü girebilir.
[Authorize(Roles = IdentityTohumu.AdminRolu)]
public class HizmetlerController : Controller
{
    // _context: veritabanıyla konuşan nesne, ASP.NET bunu bize verir (dependency injection).
    private readonly ApplicationDbContext _context;

    public HizmetlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Yardımcı: formdaki "Klinik" açılır listesini doldurur.
    // new SelectList(liste, değerAlanı, görünenAlan): listede klinik adı görünür,
    // seçilince arka planda KlinikId (sayı) gönderilir.
    // seciliId: Edit sayfasında mevcut kliniğin önceden seçili gelmesini sağlar.
    private void KlinikListesiniHazirla(int? seciliId = null)
    {
        ViewData["KlinikId"] = new SelectList(_context.Klinikler, "Id", "Ad", seciliId);
    }

    // GET: /Hizmetler -> hizmet listesi
    public async Task<IActionResult> Index()
    {
        // Include: Hizmetin bağlı olduğu Klinik bilgisini de getir (listede klinik adı için).
        return View(await _context.Hizmetler.Include(h => h.Klinik).ToListAsync());
    }

    // GET: /Hizmetler/Details/5 -> tek hizmetin detayı
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound(); // id yoksa 404
        }

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (hizmet == null)
        {
            return NotFound(); // böyle hizmet yoksa 404
        }

        return View(hizmet);
    }

    // GET: /Hizmetler/Create -> boş form (klinik listesiyle birlikte)
    public IActionResult Create()
    {
        KlinikListesiniHazirla();
        return View();
    }

    // POST: /Hizmetler/Create -> "Create" düğmesine basılınca çalışır.
    // [Bind]: formdan sadece bu alanları al (overposting koruması).
    // [ValidateAntiForgeryToken]: formun bizim siteden geldiğini doğrular (CSRF koruması).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Ad,Aciklama,SureDakika,Fiyat,KlinikId")] Hizmet hizmet)
    {
        // ModelState.IsValid: modeldeki [Required], [Range] kuralları sağlandı mı (sunucu doğrulaması).
        if (ModelState.IsValid)
        {
            _context.Add(hizmet);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        // Hata varsa formu tekrar göster; listeyi yine doldurmak gerekir.
        KlinikListesiniHazirla(hizmet.KlinikId);
        return View(hizmet);
    }

    // GET: /Hizmetler/Edit/5 -> dolu düzenleme formu
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }
        KlinikListesiniHazirla(hizmet.KlinikId);
        return View(hizmet);
    }

    // POST: /Hizmetler/Edit/5 -> değişiklikleri kaydeder
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Fiyat,KlinikId")] Hizmet hizmet)
    {
        // Adres çubuğundaki id ile formdaki id uyuşmazsa reddet.
        if (id != hizmet.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Biz düzenlerken kayıt silindiyse 404, başka hataysa fırlat.
                if (!HizmetVarMi(hizmet.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        KlinikListesiniHazirla(hizmet.KlinikId);
        return View(hizmet);
    }

    // GET: /Hizmetler/Delete/5 -> "silmek istediğine emin misin?" sayfası
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // POST: /Hizmetler/Delete/5 -> onaylanınca gerçekten siler
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet != null)
        {
            _context.Hizmetler.Remove(hizmet);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // Yardımcı: bu id'li hizmet veritabanında var mı?
    private bool HizmetVarMi(int id)
    {
        return _context.Hizmetler.Any(e => e.Id == id);
    }
}