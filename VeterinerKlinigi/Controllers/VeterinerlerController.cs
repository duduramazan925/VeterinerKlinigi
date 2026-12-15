using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

// Veterinerler için CRUD. Sadece Admin girebilir.
// Veteriner eklenirken aynı anda giriş hesabı (Identity kullanıcısı) da oluşturulur.
[Authorize(Roles = IdentityTohumu.AdminRolu)]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _context;

    // UserManager: Identity kullanıcılarını oluşturan/silen hazır sınıf.
    // ASP.NET bunu da bize otomatik verir (dependency injection).
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerlerController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Yardımcı: formdaki "Klinik" açılır listesini doldurur.
    private void KlinikListesiniHazirla(int? seciliId = null)
    {
        ViewData["KlinikId"] = new SelectList(_context.Klinikler, "Id", "Ad", seciliId);
    }

    // GET: /Veterinerler -> liste
    public async Task<IActionResult> Index()
    {
        return View(await _context.Veterinerler.Include(v => v.Klinik).ToListAsync());
    }

    // GET: /Veterinerler/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    // GET: /Veterinerler/Create -> boş form
    public IActionResult Create()
    {
        KlinikListesiniHazirla();
        return View();
    }

    // POST: /Veterinerler/Create
    // eposta ve sifre modelde yok, formdan ayrı parametre olarak gelir
    // (Veteriner tablosuna değil, Identity hesabına gidecekler).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,AdSoyad,Uzmanlik,Telefon,KlinikId")] Veteriner veteriner,
        string eposta, string sifre)
    {
        // Elle yaptığımız sunucu doğrulaması: e-posta ve şifre boş olmasın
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
                // 2) Hesabı "Veteriner" rolüne ekle
                await _userManager.AddToRoleAsync(kullanici, IdentityTohumu.VeterinerRolu);

                // 3) Veterinerle hesabı bağla (KullaniciId = hesabın Id'si)
                veteriner.KullaniciId = kullanici.Id;
                _context.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // Hesap oluşmadıysa (örn. e-posta zaten kayıtlı) Identity'nin hatalarını forma ekle
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("eposta", hata.Description);
            }
        }

        // Hata varsa formu tekrar göster, yazılanlar kaybolmasın
        ViewData["Eposta"] = eposta;
        KlinikListesiniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    // GET: /Veterinerler/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null)
        {
            return NotFound();
        }
        KlinikListesiniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    // POST: /Veterinerler/Edit/5
    // Not: KullaniciId formdan alınmaz. Alınsaydı kötü niyetli biri formu
    // değiştirip veterineri başka bir hesaba bağlayabilirdi. Bu yüzden
    // kaydı veritabanından çekip sadece izin verilen alanları güncelliyoruz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,Uzmanlik,Telefon,KlinikId")] Veteriner veteriner)
    {
        if (id != veteriner.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var mevcut = await _context.Veterinerler.FindAsync(id);
            if (mevcut == null)
            {
                return NotFound();
            }

            mevcut.AdSoyad = veteriner.AdSoyad;
            mevcut.Uzmanlik = veteriner.Uzmanlik;
            mevcut.Telefon = veteriner.Telefon;
            mevcut.KlinikId = veteriner.KlinikId;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        KlinikListesiniHazirla(veteriner.KlinikId);
        return View(veteriner);
    }

    // GET: /Veterinerler/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    // POST: /Veterinerler/Delete/5 -> veterineri ve giriş hesabını siler
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner != null)
        {
            try
            {
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();

                // Veteriner silindiyse giriş hesabı da silinsin
                if (!string.IsNullOrEmpty(veteriner.KullaniciId))
                {
                    var kullanici = await _userManager.FindByIdAsync(veteriner.KullaniciId);
                    if (kullanici != null)
                    {
                        await _userManager.DeleteAsync(kullanici);
                    }
                }
            }
            catch (DbUpdateException)
            {
                // Veterinerin randevuları varsa silinemez (DeleteBehavior.Restrict).
                TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }
        }
        return RedirectToAction(nameof(Index));
    }
}