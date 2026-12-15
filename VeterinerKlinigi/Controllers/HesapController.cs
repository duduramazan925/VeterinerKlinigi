using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

// HesapController: Dışarıdan gelen ziyaretçilerin üye olduğu kayıt sayfası.
// [Authorize] yok, çünkü kayıt olacak kişi henüz giriş yapmış değil.
public class HesapController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    // SignInManager: kullanıcıyı giriş yapmış hale getirir (kayıttan sonra otomatik giriş için)
    private readonly SignInManager<IdentityUser> _signInManager;

    public HesapController(ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager)
    {
        _context = context;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // GET: /Hesap/Kayit -> boş kayıt formu
    [HttpGet]
    public IActionResult Kayit()
    {
        // Zaten giriş yapmış biri kayıt sayfasına gelmesin
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View();
    }

    // POST: /Hesap/Kayit -> form gönderilince çalışır
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // 1) Giriş hesabını oluştur
        var kullanici = new IdentityUser
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            EmailConfirmed = true
        };
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);

        if (!sonuc.Succeeded)
        {
            // Örn. e-posta zaten kayıtlı: Identity'nin hata mesajlarını forma ekle
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("Eposta", hata.Description);
            }
            return View(model);
        }

        // 2) Yeni üyeyi "Uye" rolüne ekle (kendini Admin yapamaz, rol burada sabit)
        await _userManager.AddToRoleAsync(kullanici, IdentityTohumu.UyeRolu);

        // 3) Hayvan sahibi kaydını oluştur ve hesaba bağla
        var sahip = new HayvanSahibi
        {
            AdSoyad = model.AdSoyad,
            Telefon = model.Telefon,
            Adres = model.Adres,
            KullaniciId = kullanici.Id
        };

        try
        {
            _context.HayvanSahipleri.Add(sahip);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hayvan sahibi kaydı oluşmadıysa yarım kalmış hesabı da sil
            await _userManager.DeleteAsync(kullanici);
            ModelState.AddModelError("", "Kayıt sırasında bir hata oluştu, lütfen tekrar deneyin.");
            return View(model);
        }

        // 4) Kullanıcıyı otomatik giriş yaptır ve ana sayfaya gönder
        await _signInManager.SignInAsync(kullanici, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }
}