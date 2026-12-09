using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models
{
    // HİZMET: Klinikte verilen işlemleri temsil eder (muayene, aşı, kuduz testi, tırnak kesimi...).
    // Her hizmetin bir süresi ve fiyatı vardır.
    // Randevu alınırken çakışma kontrolü, hizmetin süresine bakılarak yapılacak.
    public class Hizmet
    {
        // Birincil anahtar: her hizmet kaydının benzersiz numarası.
        public int Id { get; set; }

        // Hizmet adı (örn. "Genel Muayene"). Zorunlu, en fazla 100 karakter.
        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        // Açıklama zorunlu değil. Metnin sonundaki "?" bu alanın boş (null) olabileceğini söyler.
        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        // Hizmetin süresi, DAKİKA cinsinden. Çakışma kontrolünde randevunun bitiş saatini
        // hesaplamak için kullanacağız. [Range] = değer 5 ile 480 arasında olmalı.
        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        // Hizmetin fiyatı (TL). Para için decimal kullanılır, double gibi yuvarlama hatası yapmaz.
        // [Column] = veritabanında 18 basamaklı, virgülden sonra 2 basamaklı sütun olsun.
        [Range(0.01, 100000, ErrorMessage = "Fiyat 0,01 ile 100.000 arasında olmalıdır.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Fiyat (TL)")]
        public decimal Fiyat { get; set; }

        // YABANCI ANAHTAR (Foreign Key): Bu hizmetin hangi kliniğe ait olduğunu tutan sütun.
        // Adı "Klinik" + "Id" olduğu için EF Core bunu aşağıdaki Klinik özelliğiyle otomatik eşleştirir.
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        // NAVİGASYON ÖZELLİĞİ: Hizmetten kliniğe kod içinde kolayca ulaşmamızı sağlar
        // (örn. hizmet.Klinik.Ad). Veritabanında ayrı bir sütun olmaz.
        public Klinik? Klinik { get; set; }
    }
}