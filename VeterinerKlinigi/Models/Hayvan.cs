using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models
{
    // HAYVAN: Klinikte tedavi edilen evcil hayvanı temsil eder (kedi, köpek, kuş...).
    // Her hayvan bir HayvanSahibi'ne aittir. Randevular hayvan için alınır.
    // Aşı kayıtları (sonraki adımlarda) da hayvana bağlanacak.
    public class Hayvan
    {
        // Birincil anahtar: her hayvanın benzersiz numarası.
        public int Id { get; set; }

        // Hayvanın adı (örn. "Pamuk"). Zorunlu, en fazla 50 karakter.
        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50, ErrorMessage = "Hayvan adı en fazla 50 karakter olabilir.")]
        [Display(Name = "Hayvan Adı")]
        public string Ad { get; set; } = string.Empty;

        // Tür (örn. "Kedi", "Köpek", "Kuş"). Formda seçim listesiyle doldurulacak.
        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        // Cins/ırk (örn. "Golden Retriever", "British Shorthair"). Zorunlu değil.
        [StringLength(50, ErrorMessage = "Cins en fazla 50 karakter olabilir.")]
        [Display(Name = "Cins")]
        public string? Cins { get; set; }

        // Doğum tarihi. [DataType(Date)] formda takvim seçici gösterir (saat gerekmez).
        // [DisplayFormat] = tarihi gün.ay.yıl biçiminde göster.
        // Gelecek bir tarih olmamasını denetleyicide (controller) ayrıca kontrol edeceğiz.
        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}", ApplyFormatInEditMode = true)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime DogumTarihi { get; set; }

        // Ağırlık, kilogram cinsinden. Küsuratlı olabileceği için decimal kullanıyoruz.
        // [Range] = 0,1 kg ile 150 kg arasında olmalı. [Column] = veritabanında 2 basamaklı ondalık.
        [Range(0.1, 150, ErrorMessage = "Ağırlık 0,1 ile 150 kg arasında olmalıdır.")]
        [Column(TypeName = "decimal(6,2)")]
        [Display(Name = "Ağırlık (kg)")]
        public decimal AgirlikKg { get; set; }

        // Fotoğraf isteğe bağlı: yüklenen dosyanın yolunu (örn. "/uploads/pamuk.jpg") tutarız.
        // Dosyanın kendisi veritabanına değil, sunucudaki wwwroot klasörüne kaydedilir.
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        // YABANCI ANAHTAR: Bu hayvanın sahibi.
        [Display(Name = "Hayvan Sahibi")]
        public int HayvanSahibiId { get; set; }

        // NAVİGASYON ÖZELLİĞİ: Hayvandan sahibine kodda ulaşmak için (hayvan.HayvanSahibi.AdSoyad).
        public HayvanSahibi? HayvanSahibi { get; set; }
    }
}