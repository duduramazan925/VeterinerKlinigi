using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // RANDEVU DURUMU: Bir randevunun hangi aşamada olduğunu gösteren sabit değerler (enum).
    // Üye randevu alınca "Bekliyor" olur; Admin veya Veteriner onaylayınca "Onaylandi" olur.
    // Veritabanında bu değerler sayı olarak saklanır (0, 1, 2...), kodda isimle kullanırız.
    public enum RandevuDurumu
    {
        Bekliyor,
        Onaylandi,
        Reddedildi,
        IptalEdildi,
        Tamamlandi
    }

    // RANDEVU: Bir hayvanın, bir veterinerden, bir hizmet için aldığı randevuyu temsil eder.
    // Projenin ana modeli: Hayvan, Veteriner ve Hizmet burada birbirine bağlanır.
    // Çakışma kontrolü (aynı veterinerin aynı saatte iki randevusu olmaması) bu tablo üzerinden yapılır.
    public class Randevu
    {
        // Birincil anahtar: her randevunun benzersiz numarası.
        public int Id { get; set; }

        // YABANCI ANAHTAR: Randevu hangi hayvan için alındı.
        [Display(Name = "Hayvan")]
        public int HayvanId { get; set; }
        public Hayvan? Hayvan { get; set; }

        // YABANCI ANAHTAR: Randevu hangi veterinerden alındı.
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // YABANCI ANAHTAR: Hangi hizmet için alındı (muayene, aşı...). Hizmetin süresi
        // randevunun ne kadar süreceğini belirler.
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        // Randevunun başlangıç zamanı (tarih + saat). [DataType(DateTime)] formda tarih-saat seçici çıkarır.
        [Required(ErrorMessage = "Randevu zamanı zorunludur.")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Randevu Zamanı")]
        public DateTime BaslangicZamani { get; set; }

        // Bitiş zamanı = başlangıç + hizmetin süresi. Formdan alınmaz, randevu oluşturulurken
        // kodda hesaplanıp kaydedilir. Çakışma sorgusunda "iki aralık örtüşüyor mu" diye
        // bakarken hazır kullanırız.
        [Display(Name = "Bitiş Zamanı")]
        public DateTime BitisZamani { get; set; }

        // Randevunun durumu. Yeni randevu otomatik "Bekliyor" olarak başlar.
        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        // Hayvan sahibinin yazdığı şikayet/not (örn. "iki gündür iştahsız"). Zorunlu değil.
        [StringLength(500, ErrorMessage = "Şikayet en fazla 500 karakter olabilir.")]
        [Display(Name = "Şikayet / Not")]
        public string? Sikayet { get; set; }

        // Veterinerin muayeneden sonra yazdığı not (ödevdeki "veteriner muayene notu").
        // Sadece Veteriner/Admin doldurur, bu yüzden formdan gelmez ve "?" ile boş olabilir.
        [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
        [Display(Name = "Muayene Notu")]
        public string? VeterinerNotu { get; set; }
    }
}