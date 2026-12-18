using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    // [Authorize(Roles = "Admin")]: Bu controller'daki TÜM sayfalara sadece
    // "Admin" rolündeki giriş yapmış kullanıcı girebilir.
    // Giriş yapmayan Login sayfasına, rolü olmayan "erişim engellendi"ye gider.
    // Neden: Klinik ekleme/silme sadece yöneticinin işi (ödev: doğru yetkilendirme).
    [Authorize(Roles = IdentityTohumu.AdminRolu)]
    public class KliniklerController : Controller
    {
        // _context: Veritabanıyla konuşan nesne (ApplicationDbContext).
        // Program.cs'teki AddDbContext sayesinde ASP.NET bunu bize
        // otomatik verir (buna "dependency injection" denir).
        private readonly ApplicationDbContext _context;

        public KliniklerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Klinikler  -> Tüm kliniklerin listesi (Index.cshtml'e gönderilir)
        public async Task<IActionResult> Index()
        {
            // ToListAsync: tabloyu okuyup liste yapar. async: veritabanını
            // beklerken sunucu başka isteklere bakabilsin diye.
            return View(await _context.Klinikler.ToListAsync());
        }

        // GET: /Klinikler/Details/5  -> Tek kliniğin detayı
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound(); // id verilmemişse 404

            var klinik = await _context.Klinikler
                .FirstOrDefaultAsync(m => m.Id == id);
            if (klinik == null) return NotFound(); // böyle klinik yoksa 404

            return View(klinik);
        }

        // GET: /Klinikler/Create  -> Boş ekleme formunu gösterir
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Klinikler/Create  -> Formdaki "Create" düğmesine basılınca çalışır
        // [Bind]: Formdan sadece bu alanları al (başka alan gönderip
        // veri bozmayı engeller, "overposting" korumasıdır).
        // AcilisSaati ve KapanisSaati: kliniğin çalışma saatleri (formdan gelir).
        // [ValidateAntiForgeryToken]: Formun gerçekten bizim siteden
        // geldiğini doğrular (CSRF saldırısına karşı).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            // ModelState.IsValid: Modeldeki [Required], [StringLength]
            // gibi kurallar sağlandı mı? (sunucu tarafı doğrulama)
            if (ModelState.IsValid)
            {
                _context.Add(klinik);          // belleğe ekle
                await _context.SaveChangesAsync(); // veritabanına yaz
                return RedirectToAction(nameof(Index)); // listeye dön
            }
            return View(klinik); // hata varsa formu hatalarla tekrar göster
        }

        // GET: /Klinikler/Edit/5  -> Dolu düzenleme formu
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        // POST: /Klinikler/Edit/5  -> Değişiklikleri kaydeder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            // Adres çubuğundaki id ile formdaki id uyuşmazsa reddet
            // (başkasının kaydını değiştirmeye çalışmaya karşı kontrol).
            if (id != klinik.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(klinik);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Biz düzenlerken kayıt silindiyse 404, başka hataysa fırlat
                    if (!KlinikVarMi(klinik.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(klinik);
        }

        // GET: /Klinikler/Delete/5  -> "Silmek istediğine emin misin?" sayfası
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var klinik = await _context.Klinikler
                .FirstOrDefaultAsync(m => m.Id == id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        // POST: /Klinikler/Delete/5  -> Onaylanınca gerçekten siler
        // ActionName("Delete"): Adres yine /Delete ama GET'ten ayırmak
        // için C# metodunun adı DeleteConfirmed.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik != null)
            {
                _context.Klinikler.Remove(klinik);
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // Yardımcı metot: Bu id'li klinik veritabanında var mı?
        private bool KlinikVarMi(int id)
        {
            return _context.Klinikler.Any(e => e.Id == id);
        }
    }
}