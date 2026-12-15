using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

// Hayvan sahipleri için CRUD (Admin ekranı). Sadece Admin girebilir.
// Normalde hayvan sahipleri Kayıt sayfasından kendileri üye olur,
// burada Admin onlar adına da kayıt açabilir. Hesap "Uye" rolüyle oluşur.
[Authorize(Roles = IdentityTohumu.AdminRolu)]
public class HayvanSahipleriController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public HayvanSahipleriController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /HayvanSahipleri -> liste
    public async Task<IActionResult> Index()
    {
        return View(await _context.HayvanSahipleri.ToListAsync());
    }

    // GET: /HayvanSahipleri/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hayvanSahibi = await _context.HayvanSahipleri
            .FirstOrDefaultAsync(m => m.Id == id);
        if (hayvanSahibi == null)
        {
            return NotFound();
        }

        return View(hayvanSahibi);
    }

    // GET: /HayvanSahipleri/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /HayvanSahipleri/Create
    // eposta ve sifre modelde yok; Identity hesabı için ayrı parametre olarak gelir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,AdSoyad,Telefon,Adres")] HayvanSahibi hayvanSahibi,
        string eposta, string sifre)
    {
        if (string.IsNullOrWhiteSpace(eposta))
        {
            ModelState.AddModelError("eposta", "E-posta zorunludur.");
        }
        if (string.IsNullOrWhiteSpace(sifre))
        {
            ModelState.AddModelError("sifre", "Şifre zorunludur.");
        }

        if (ModelState.IsValid)
        {
            // 1) Giriş hesabını oluştur
            var kullanici = new IdentityUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true
            };
            var sonuc = await _userManager.CreateAsync(kullanici, sifre);

            if (sonuc.Succeeded)
            {
                // 2) "Uye" rolüne ekle
                await _userManager.AddToRoleAsync(kullanici, IdentityTohumu.UyeRolu);

                // 3) Hayvan sahibini hesabına bağla
                hayvanSahibi.KullaniciId = kullanici.Id;
                _context.Add(hayvanSahibi);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("eposta", hata.Description);
            }
        }

        ViewData["Eposta"] = eposta;
        return View(hayvanSahibi);
    }

    // GET: /HayvanSahipleri/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hayvanSahibi = await _context.HayvanSahipleri.FindAsync(id);
        if (hayvanSahibi == null)
        {
            return NotFound();
        }
        return View(hayvanSahibi);
    }

    // POST: /HayvanSahipleri/Edit/5
    // KullaniciId formdan alınmaz (hesap bağını kimse değiştirememeli),
    // kaydı veritabanından çekip sadece izin verilen alanları güncelliyoruz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,Telefon,Adres")] HayvanSahibi hayvanSahibi)
    {
        if (id != hayvanSahibi.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var mevcut = await _context.HayvanSahipleri.FindAsync(id);
            if (mevcut == null)
            {
                return NotFound();
            }

            mevcut.AdSoyad = hayvanSahibi.AdSoyad;
            mevcut.Telefon = hayvanSahibi.Telefon;
            mevcut.Adres = hayvanSahibi.Adres;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(hayvanSahibi);
    }

    // GET: /HayvanSahipleri/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var hayvanSahibi = await _context.HayvanSahipleri
            .FirstOrDefaultAsync(m => m.Id == id);
        if (hayvanSahibi == null)
        {
            return NotFound();
        }

        return View(hayvanSahibi);
    }

    // POST: /HayvanSahipleri/Delete/5 -> sahibi ve giriş hesabını siler
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvanSahibi = await _context.HayvanSahipleri.FindAsync(id);
        if (hayvanSahibi != null)
        {
            try
            {
                _context.HayvanSahipleri.Remove(hayvanSahibi);
                await _context.SaveChangesAsync();

                if (!string.IsNullOrEmpty(hayvanSahibi.KullaniciId))
                {
                    var kullanici = await _userManager.FindByIdAsync(hayvanSahibi.KullaniciId);
                    if (kullanici != null)
                    {
                        await _userManager.DeleteAsync(kullanici);
                    }
                }
            }
            catch (DbUpdateException)
            {
                // Hayvanlarının randevuları varsa silinemez (DeleteBehavior.Restrict).
                TempData["Hata"] = "Bu hayvan sahibinin hayvanlarına ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }
        }
        return RedirectToAction(nameof(Index));
    }
}