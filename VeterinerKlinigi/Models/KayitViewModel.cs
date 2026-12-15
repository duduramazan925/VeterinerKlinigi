using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // KayitViewModel: Kayıt formunun verisini taşır. Veritabanı tablosu DEĞİLDİR.
    // Kayıt formunda hem Identity hesabı (e-posta, şifre) hem de HayvanSahibi bilgileri
    // (ad, telefon, adres) birlikte alındığı için bu ikisini birleştiren bir ViewModel kullanırız.
    public class KayitViewModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        [StringLength(250)]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalı.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;

        // Compare: Şifre Tekrar alanı Şifre ile aynı olmalı
        [Required(ErrorMessage = "Şifre tekrar zorunludur.")]
        [DataType(DataType.Password)]
        [Compare("Sifre", ErrorMessage = "Şifreler aynı değil.")]
        [Display(Name = "Şifre Tekrar")]
        public string SifreTekrar { get; set; } = string.Empty;
    }
}