using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    // RandevuSonucu: bir işlemin sonucunu taşır (başarılı mı, hata metni, oluşan randevu).
    // "record": sadece veri taşıyan kısa sınıf tanımı.
    public record RandevuSonucu(bool Basarili, string? Hata, Randevu? Randevu);

    // RandevuServisi: randevu iş kurallarının TEK yeri (servis katmanı).
    // MVC controller'ları, REST API ve MCP sunucusu hepsi bu sınıfı kullanır,
    // böylece kurallar (çakışma, müsaitlik) her yerde aynı çalışır.
    public class RandevuServisi
    {
        private readonly ApplicationDbContext _context;

        public RandevuServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        // Çakışma hesabında sayılan randevu durumları (iptal/reddedilen yer tutmaz)
        private static readonly RandevuDurumu[] AktifDurumlar =
            { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

        // Uygun saatler 15 dakikalık adımlarla önerilir
        private const int AdimDakika = 15;

        // Verilen zaman için randevu geçerli mi? Geçerliyse null, değilse hata metni döner.
        // haricRandevuId: bir randevuyu güncellerken kendisiyle çakışmasın diye hariç tutulur.
        public async Task<string?> ZamanDogrulaAsync(int veterinerId, int hizmetId,
            DateTime baslangic, int? haricRandevuId = null)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            var veteriner = await _context.Veterinerler.FindAsync(veterinerId);
            if (hizmet == null) return "Hizmet bulunamadı.";
            if (veteriner == null) return "Veteriner bulunamadı.";

            // Hizmet ve veteriner aynı klinikte olmalı
            if (hizmet.KlinikId != veteriner.KlinikId)
                return "Seçilen hizmet bu veterinerin kliniğinde verilmiyor.";

            if (baslangic <= DateTime.Now)
                return "Randevu zamanı geçmişte olamaz.";

            // Bitiş = başlangıç + hizmet süresi (çakışma kontrolü hizmet süresini hesaba katar)
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            if (bitis.Date != baslangic.Date)
                return "Randevu gece yarısını geçemez.";

            // 1) Veteriner o gün ve saat aralığında çalışıyor mu?
            var baslangicSaati = TimeOnly.FromDateTime(baslangic);
            var bitisSaati = TimeOnly.FromDateTime(bitis);
            bool musait = await _context.VeterinerMusaitlikleri.AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == baslangic.DayOfWeek &&
                m.BaslangicSaati <= baslangicSaati &&
                m.BitisSaati >= bitisSaati);
            if (!musait)
                return "Veteriner bu gün ve saat aralığında müsait değil.";

            // 2) Başka bir randevuyla çakışıyor mu?
            // İki aralık çakışır eğer: yeniBaşlangıç < eskiBitiş VE yeniBitiş > eskiBaşlangıç
            bool cakisma = await _context.Randevular.AnyAsync(r =>
                r.VeterinerId == veterinerId &&
                r.Id != haricRandevuId &&
                AktifDurumlar.Contains(r.Durum) &&
                baslangic < r.BitisZamani &&
                bitis > r.BaslangicZamani);
            if (cakisma)
                return "Bu saatte veterinerin başka bir randevusu var.";

            return null;
        }

        // Bir veteriner için, verilen gün ve hizmetin süresine göre boş başlangıç saatlerini döner.
        public async Task<List<DateTime>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih)
        {
            var sonuc = new List<DateTime>();
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return sonuc;

            // O günün müsaitlik aralıkları
            var araliklar = await _context.VeterinerMusaitlikleri
                .Where(m => m.VeterinerId == veterinerId && m.Gun == tarih.DayOfWeek)
                .ToListAsync();

            // O günün mevcut (aktif) randevuları
            var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
            var gunBitis = gunBaslangic.AddDays(1);
            var randevular = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId &&
                            AktifDurumlar.Contains(r.Durum) &&
                            r.BaslangicZamani < gunBitis &&
                            r.BitisZamani > gunBaslangic)
                .ToListAsync();

            foreach (var aralik in araliklar)
            {
                var t = tarih.ToDateTime(aralik.BaslangicSaati);
                var aralikBitis = tarih.ToDateTime(aralik.BitisSaati);

                // Hizmet bitişi müsaitlik bitişini aşmayacak şekilde adım adım ilerle
                while (t.AddMinutes(hizmet.SureDakika) <= aralikBitis)
                {
                    var bitis = t.AddMinutes(hizmet.SureDakika);
                    bool dolu = randevular.Any(r => t < r.BitisZamani && bitis > r.BaslangicZamani);
                    if (t > DateTime.Now && !dolu)
                    {
                        sonuc.Add(t);
                    }
                    t = t.AddMinutes(AdimDakika);
                }
            }
            return sonuc.OrderBy(x => x).ToList();
        }

        // Randevu oluşturur. Kurallar sağlanmazsa hata metniyle döner.
        public async Task<RandevuSonucu> OlusturAsync(int hayvanId, int veterinerId, int hizmetId,
            DateTime baslangic, string? sikayet)
        {
            if (!await _context.Hayvanlar.AnyAsync(h => h.Id == hayvanId))
                return new RandevuSonucu(false, "Hayvan bulunamadı.", null);

            var hata = await ZamanDogrulaAsync(veterinerId, hizmetId, baslangic);
            if (hata != null)
                return new RandevuSonucu(false, hata, null);

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            var randevu = new Randevu
            {
                HayvanId = hayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicZamani = baslangic,
                BitisZamani = baslangic.AddMinutes(hizmet!.SureDakika),
                Durum = RandevuDurumu.Bekliyor, // Admin/Veteriner onaylayana kadar "Bekliyor"
                Sikayet = sikayet
            };
            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();
            return new RandevuSonucu(true, null, randevu);
        }

        // Bir hayvanın bundan sonraki aşı tarihlerini döner (aşı takvimi).
        public async Task<List<AsiKaydi>> AsiTakvimiAsync(int hayvanId)
        {
            return await _context.AsiKayitlari
                .Where(a => a.HayvanId == hayvanId &&
                            a.SonrakiAsiTarihi != null &&
                            a.SonrakiAsiTarihi >= DateTime.Today)
                .OrderBy(a => a.SonrakiAsiTarihi)
                .ToListAsync();
        }
    }
}