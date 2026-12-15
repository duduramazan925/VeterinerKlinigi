using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

// Hayvanlar için CRUD. Admin hepsini yönetir; Üye sadece KENDİ hayvanlarını görür ve yönetir.
[Authorize(Roles = IdentityTohumu.AdminRolu + "," + IdentityTohumu.UyeRolu)]
public class HayvanlarController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    // IWebHostEnvironment: sitenin klasör yolunu verir (fotoğrafı wwwroot'a kaydetmek için)
    private readonly IWebHostEnvironment _env;

    // Fotoğraf için izin verilen uzantılar ve en büyük boyut (2 MB)
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long EnBuyukBoyut = 2 * 1024 * 1024;

    public HayvanlarController(ApplicationDbContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment env)
    {
        _context = context;
        _userManager = userManager;
        _env = env;
    }

    private bool AdminMi => User.IsInRole(IdentityTohumu.AdminRolu);

    // Giriş yapan Üye'nin HayvanSahibi kaydının Id'si (yoksa null).
    // _userManager.GetUserId(User): giriş yapan kullanıcının Identity Id'sini verir.
    private async Task<int?> GirisYapanSahipIdAsync()
    {
        var kullaniciId = _userManager.GetUserId(User);
        return await _context.HayvanSahipleri
            .Where(s => s.KullaniciId == kullaniciId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync();
    }

    // YETKİ FİLTRESİ: Admin tüm hayvanları, Üye sadece kendi hayvanlarını görür.
    // Tüm sayfalar bu sorgudan geçtiği için, adres çubuğuna başkasının id'sini
    // yazan Üye kaydı bulamaz (404). Bu, "id değiştirerek erişim" saldırısını engeller.
    private async Task<IQueryable<Hayvan>> HayvanSorgusuAsync()
    {
        var sorgu = _context.Hayvanlar.Include(h => h.HayvanSahibi).AsQueryable();
        if (AdminMi)
        {
            return sorgu;
        }
        var sahipId = await GirisYapanSahipIdAsync();
        return sorgu.Where(h => h.HayvanSahibiId == sahipId);
    }

    // Admin için "Hayvan sahibi" açılır listesini doldurur.
    private void SahipListesiniHazirla(int? seciliId = null)
    {
        ViewData["HayvanSahibiId"] = new SelectList(_context.HayvanSahipleri, "Id", "AdSoyad", seciliId);
    }

    // Yüklenen fotoğrafı kontrol eder ve wwwroot/uploads/hayvanlar içine kaydeder.
    // Geriye tarayıcıdan erişilecek yolu döner. Hata varsa ModelState'e ekler, null döner.
    private async Task<string?> FotografKaydetAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0)
        {
            return null;
        }

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            ModelState.AddModelError("fotograf", "Sadece .jpg, .jpeg, .png veya .webp yüklenebilir.");
            return null;
        }
        if (dosya.Length > EnBuyukBoyut)
        {
            ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            return null;
        }

        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        // Dosya adını rastgele (Guid) yaparız: aynı isimli dosyalar çakışmasın,
        // kötü niyetli dosya adları kullanılamasın.
        var dosyaAdi = Guid.NewGuid().ToString("N") + uzanti;
        using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
        {
            await dosya.CopyToAsync(akis);
        }
        return "/uploads/hayvanlar/" + dosyaAdi;
    }

    // Eski fotoğraf dosyasını diskten siler
    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tamYol = Path.Combine(_env.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol))
        {
            System.IO.File.Delete(tamYol);
        }
    }

    // GET: /Hayvanlar -> liste
    public async Task<IActionResult> Index()
    {
        var sorgu = await HayvanSorgusuAsync();
        return View(await sorgu.ToListAsync());
    }

    // GET: /Hayvanlar/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sorgu = await HayvanSorgusuAsync();
        var hayvan = await sorgu.FirstOrDefaultAsync(m => m.Id == id);
        if (hayvan == null)
        {
            return NotFound();
        }

        return View(hayvan);
    }

    // GET: /Hayvanlar/Create
    public IActionResult Create()
    {
        if (AdminMi)
        {
            SahipListesiniHazirla();
        }
        return View();
    }

    // POST: /Hayvanlar/Create
    // fotograf: formdaki dosya yükleme kutusundan gelen dosya (isteğe bağlı)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,Ad,Tur,Cins,DogumTarihi,AgirlikKg,HayvanSahibiId")] Hayvan hayvan,
        IFormFile? fotograf)
    {
        // Üye ise sahibi formdan ALMAYIZ, giriş yapan kişinin kendi kaydını atarız.
        // (Formu değiştirip başkası adına hayvan eklemeyi engeller.)
        if (!AdminMi)
        {
            var sahipId = await GirisYapanSahipIdAsync();
            if (sahipId == null)
            {
                ModelState.AddModelError("", "Hayvan sahibi kaydınız bulunamadı.");
            }
            else
            {
                hayvan.HayvanSahibiId = sahipId.Value;
                ModelState.Remove(nameof(Hayvan.HayvanSahibiId));
            }
        }

        // Elle yapılan doğrulama: doğum tarihi gelecekte olamaz
        if (hayvan.DogumTarihi > DateTime.Today)
        {
            ModelState.AddModelError(nameof(Hayvan.DogumTarihi), "Doğum tarihi bugünden sonra olamaz.");
        }

        var fotoYolu = await FotografKaydetAsync(fotograf);

        if (ModelState.IsValid)
        {
            hayvan.FotografYolu = fotoYolu;
            _context.Add(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // Hata varsa az önce kaydedilen fotoğraf boşuna kalmasın
        FotografSil(fotoYolu);
        if (AdminMi)
        {
            SahipListesiniHazirla(hayvan.HayvanSahibiId);
        }
        return View(hayvan);
    }

    // GET: /Hayvanlar/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sorgu = await HayvanSorgusuAsync();
        var hayvan = await sorgu.FirstOrDefaultAsync(m => m.Id == id);
        if (hayvan == null)
        {
            return NotFound();
        }
        if (AdminMi)
        {
            SahipListesiniHazirla(hayvan.HayvanSahibiId);
        }
        return View(hayvan);
    }

    // POST: /Hayvanlar/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Ad,Tur,Cins,DogumTarihi,AgirlikKg,HayvanSahibiId")] Hayvan hayvan,
        IFormFile? fotograf)
    {
        if (id != hayvan.Id)
        {
            return NotFound();
        }

        // Kaydı yetki filtresinden geçirerek çekiyoruz: Üye başkasının hayvanını düzenleyemez
        var sorgu = await HayvanSorgusuAsync();
        var mevcut = await sorgu.FirstOrDefaultAsync(m => m.Id == id);
        if (mevcut == null)
        {
            return NotFound();
        }

        // Üye için sahip alanı formdan gelmez; mevcut sahip korunur
        if (!AdminMi)
        {
            hayvan.HayvanSahibiId = mevcut.HayvanSahibiId;
            ModelState.Remove(nameof(Hayvan.HayvanSahibiId));
        }

        if (hayvan.DogumTarihi > DateTime.Today)
        {
            ModelState.AddModelError(nameof(Hayvan.DogumTarihi), "Doğum tarihi bugünden sonra olamaz.");
        }

        var yeniFoto = await FotografKaydetAsync(fotograf);

        if (ModelState.IsValid)
        {
            mevcut.Ad = hayvan.Ad;
            mevcut.Tur = hayvan.Tur;
            mevcut.Cins = hayvan.Cins;
            mevcut.DogumTarihi = hayvan.DogumTarihi;
            mevcut.AgirlikKg = hayvan.AgirlikKg;
            if (AdminMi)
            {
                mevcut.HayvanSahibiId = hayvan.HayvanSahibiId;
            }
            if (yeniFoto != null)
            {
                FotografSil(mevcut.FotografYolu); // eski fotoğrafı sil
                mevcut.FotografYolu = yeniFoto;
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        FotografSil(yeniFoto);
        hayvan.FotografYolu = mevcut.FotografYolu;
        if (AdminMi)
        {
            SahipListesiniHazirla(hayvan.HayvanSahibiId);
        }
        return View(hayvan);
    }

    // GET: /Hayvanlar/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sorgu = await HayvanSorgusuAsync();
        var hayvan = await sorgu.FirstOrDefaultAsync(m => m.Id == id);
        if (hayvan == null)
        {
            return NotFound();
        }

        return View(hayvan);
    }

    // POST: /Hayvanlar/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sorgu = await HayvanSorgusuAsync();
        var hayvan = await sorgu.FirstOrDefaultAsync(m => m.Id == id);
        if (hayvan != null)
        {
            try
            {
                _context.Hayvanlar.Remove(hayvan);
                await _context.SaveChangesAsync();
                FotografSil(hayvan.FotografYolu);
            }
            catch (DbUpdateException)
            {
                // Randevusu olan hayvan silinemez (DeleteBehavior.Restrict)
                TempData["Hata"] = "Bu hayvana ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }
        }
        return RedirectToAction(nameof(Index));
    }
}