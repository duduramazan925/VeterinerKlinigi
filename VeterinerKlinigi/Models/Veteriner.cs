using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // VETERİNER: Klinikte çalışan veteriner hekimi temsil eder.
    // Randevular bir veterinere atanır; veterinerin uzmanlık alanı randevu alırken gösterilir.
    // Müsaitlik saatleri ayrı bir model olacak (sonraki adımlarda), çünkü bir veterinerin
    // birden fazla gün/saat aralığı olabilir.
    public class Veteriner
    {
        // Birincil anahtar: her veterinerin benzersiz numarası.
        public int Id { get; set; }

        // Veterinerin adı soyadı. Zorunlu, en fazla 100 karakter.
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        // Uzmanlık alanı (örn. "Cerrahi", "Kedi-Köpek", "Egzotik Hayvanlar").
        // Randevu ekranında ve veteriner listesinde gösterilecek.
        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100, ErrorMessage = "Uzmanlık alanı en fazla 100 karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string Uzmanlik { get; set; } = string.Empty;

        // Telefon numarası. [Phone] = geçerli telefon formatı olmalı.
        [Required(ErrorMessage = "Telefon zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        // Identity kullanıcısıyla eşleşme: "Veteriner" rolündeki bir kullanıcı giriş yaptığında
        // hangi veteriner kaydı olduğunu buradan buluruz. Böylece veteriner sadece KENDİ
        // randevularını görür (ödevdeki yetkilendirme şartı). Zorunlu değil: "?" boş olabilir.
        public string? KullaniciId { get; set; }

        // YABANCI ANAHTAR: Veterinerin çalıştığı klinik.
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        // NAVİGASYON ÖZELLİĞİ: Veterinerden kliniğe kodda ulaşmak için (veteriner.Klinik.Ad).
        public Klinik? Klinik { get; set; }
    }
}