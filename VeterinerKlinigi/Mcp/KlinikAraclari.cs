using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp
{
    // MCP araçları: yapay zekâ istemcilerinin (ör. Claude) çağırabildiği işlevler.
    // [McpServerToolType]: "bu sınıfın içinde MCP aracı var" işareti; WithToolsFromAssembly() bunu bulur.
    // RandevuServisi'ni MVC ve REST API ile AYNI şekilde kullanır, yani kurallar (çakışma, müsaitlik) aynı.
    [McpServerToolType]
    public class KlinikAraclari
    {
        private readonly RandevuServisi _servis;
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _http;
        private readonly UserManager<IdentityUser> _userManager;

        public KlinikAraclari(RandevuServisi servis, ApplicationDbContext context,
            IHttpContextAccessor http, UserManager<IdentityUser> userManager)
        {
            _servis = servis;
            _context = context;
            _http = http;
            _userManager = userManager;
        }

        private static readonly CultureInfo Tr = new("tr-TR");

        // MCP isteğini yapan kullanıcı (giriş bilgisiyle doğrulanmış kişi)
        private System.Security.Claims.ClaimsPrincipal? Kullanici => _http.HttpContext?.User;

        // Üye ise sadece kendi hayvanlarını görsün; Admin/Veteriner hepsini
        private IQueryable<Models.Hayvan> HayvanSorgusu()
        {
            var sorgu = _context.Hayvanlar.AsQueryable();
            if (Kullanici!.IsInRole(IdentityTohumu.UyeRolu))
            {
                var kullaniciId = _userManager.GetUserId(Kullanici);
                sorgu = sorgu.Where(h => h.HayvanSahibi.KullaniciId == kullaniciId);
            }
            return sorgu;
        }

        [McpServerTool(Name = "veterinerleri_listele"),
         Description("Kliniğin veterinerlerini ve verilen hizmetleri (id, süre, fiyat) listeler. Diğer araçlarda kullanılacak veteriner ve hizmet id'lerini bulmak için kullanılır.")]
        public async Task<string> VeterinerleriListele()
        {
            if (Kullanici?.Identity?.IsAuthenticated != true) return "Yetkisiz.";

            var veterinerler = await _context.Veterinerler.Include(v => v.Klinik).OrderBy(v => v.AdSoyad).ToListAsync();
            var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

            var satirlar = veterinerler.Select(v =>
            {
                var hizmetMetni = string.Join("; ", hizmetler.Where(h => h.KlinikId == v.KlinikId)
                    .Select(h => $"hizmetId={h.Id} {h.Ad} ({h.SureDakika} dk, {h.Fiyat.ToString("N2", Tr)} TL)"));
                return $"veterinerId={v.Id} {v.AdSoyad} ({v.Uzmanlik}), klinik: {v.Klinik.Ad}. Hizmetler: {hizmetMetni}";
            });
            return string.Join("\n", satirlar);
        }

        [McpServerTool(Name = "hayvanlarim"),
         Description("Giriş yapan kullanıcının görebildiği hayvanları (id, ad, tür) listeler. Üye sadece kendi hayvanlarını görür.")]
        public async Task<string> Hayvanlarim()
        {
            if (Kullanici?.Identity?.IsAuthenticated != true) return "Yetkisiz.";

            var liste = await HayvanSorgusu().OrderBy(h => h.Ad).Take(50).ToListAsync();
            if (liste.Count == 0) return "Hayvan bulunamadı.";
            return string.Join("\n", liste.Select(h => $"hayvanId={h.Id} {h.Ad} ({h.Tur})"));
        }

        [McpServerTool(Name = "uygun_saatler"),
         Description("Bir veteriner için, seçilen hizmetin süresine göre belirli bir gündeki boş randevu saatlerini döner.")]
        public async Task<string> UygunSaatler(
            [Description("Veteriner id'si")] int veterinerId,
            [Description("Hizmet id'si")] int hizmetId,
            [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-22")] string tarih)
        {
            if (Kullanici?.Identity?.IsAuthenticated != true) return "Yetkisiz.";
            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return "Tarih yyyy-MM-dd biçiminde olmalı. Örnek: 2026-12-22";
            if (!await _context.Veterinerler.AnyAsync(v => v.Id == veterinerId)) return "Veteriner bulunamadı.";
            if (!await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId)) return "Hizmet bulunamadı.";

            var saatler = await _servis.UygunSaatleriGetirAsync(veterinerId, hizmetId, gun);
            if (saatler.Count == 0) return $"{tarih} günü için boş saat yok.";
            return $"{tarih} günü boş saatler: " + string.Join(", ", saatler.Select(s => s.ToString("HH:mm")));
        }

        [McpServerTool(Name = "asi_takvimi"),
         Description("Bir hayvanın yaklaşan aşı tarihlerini (aşı takvimi) döner.")]
        public async Task<string> AsiTakvimi([Description("Hayvan id'si")] int hayvanId)
        {
            if (Kullanici?.Identity?.IsAuthenticated != true) return "Yetkisiz.";
            if (!await HayvanSorgusu().AnyAsync(h => h.Id == hayvanId)) return "Hayvan bulunamadı.";

            var kayitlar = await _servis.AsiTakvimiAsync(hayvanId);
            if (kayitlar.Count == 0) return "Yaklaşan aşı yok.";
            return string.Join("\n", kayitlar.Select(a =>
                $"{a.AsiAdi}: {a.SonrakiAsiTarihi:dd.MM.yyyy}"));
        }

        [McpServerTool(Name = "randevu_olustur"),
         Description("Yeni randevu oluşturur (veriyi DEĞİŞTİRİR). Randevu 'Bekliyor' durumunda açılır; çakışma ve veteriner müsaitliği kontrol edilir.")]
        public async Task<string> RandevuOlustur(
            [Description("Hayvan id'si")] int hayvanId,
            [Description("Veteriner id'si")] int veterinerId,
            [Description("Hizmet id'si")] int hizmetId,
            [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-22 10:30")] string baslangic,
            [Description("Şikayet (isteğe bağlı)")] string? sikayet = null)
        {
            if (Kullanici?.Identity?.IsAuthenticated != true) return "Yetkisiz.";

            // Veteriner randevu oluşturamaz (MVC ve REST ile aynı kural)
            if (!Kullanici.IsInRole(IdentityTohumu.AdminRolu) && !Kullanici.IsInRole(IdentityTohumu.UyeRolu))
                return "Bu işlem için yetkiniz yok.";

            if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var zaman))
                return "Başlangıç yyyy-MM-dd HH:mm biçiminde olmalı. Örnek: 2026-12-22 10:30";

            // Üye başkasının hayvanına randevu alamaz
            if (!await HayvanSorgusu().AnyAsync(h => h.Id == hayvanId)) return "Hayvan bulunamadı.";

            var sonuc = await _servis.OlusturAsync(hayvanId, veterinerId, hizmetId, zaman, sikayet);
            if (!sonuc.Basarili) return "Randevu oluşturulamadı: " + sonuc.Hata;

            var r = sonuc.Randevu!;
            return $"Randevu oluşturuldu (id={r.Id}), durum: {r.Durum}. " +
                   $"{r.BaslangicZamani:dd.MM.yyyy HH:mm} - {r.BitisZamani:HH:mm}";
        }
    }
}