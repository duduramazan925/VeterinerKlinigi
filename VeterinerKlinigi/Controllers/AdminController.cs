using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    // Admin paneli: sistemin özetini gösteren sayfa. Sadece Admin rolü girebilir.
    [Authorize(Roles = IdentityTohumu.AdminRolu)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin  -> sayaçlar ve onay bekleyen randevular
        public async Task<IActionResult> Index()
        {
            ViewData["KlinikSayisi"] = await _context.Klinikler.CountAsync();
            ViewData["HizmetSayisi"] = await _context.Hizmetler.CountAsync();
            ViewData["VeterinerSayisi"] = await _context.Veterinerler.CountAsync();
            ViewData["SahipSayisi"] = await _context.HayvanSahipleri.CountAsync();
            ViewData["HayvanSayisi"] = await _context.Hayvanlar.CountAsync();

            var bugun = DateTime.Today;
            ViewData["BugunRandevu"] = await _context.Randevular
                .CountAsync(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < bugun.AddDays(1)
                                 && r.Durum != RandevuDurumu.IptalEdildi);

            // Onay bekleyen randevular (Admin'in hızlıca görüp onaylaması için)
            var bekleyenler = await _context.Randevular
                .Include(r => r.Hayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.BaslangicZamani)
                .ToListAsync();

            return View(bekleyenler);
        }
    }
}