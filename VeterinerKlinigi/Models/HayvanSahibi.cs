using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // HAYVAN SAHİBİ: Klinikte hayvanı olan kişiyi (müşteriyi) temsil eder.
    // "Üye" rolündeki kullanıcı kayıt olunca onun için bir HayvanSahibi kaydı tutulur.
    // Hayvanlar (sonraki adımda yazacağımız Hayvan modeli) bu sahibe bağlanacak.
    // Randevu alırken üye, sadece KENDİ hayvanları arasından seçim yapabilecek.
    public class HayvanSahibi
    {
        // Birincil anahtar: her sahip kaydının benzersiz numarası.
        public int Id { get; set; }

        // Sahibin adı soyadı. Zorunlu, en fazla 100 karakter.
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        // Telefon numarası. Klinik, hayvan sahibine ulaşmak için kullanır.
        [Required(ErrorMessage = "Telefon zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        // Adres zorunlu değil ("?" = boş olabilir), en fazla 250 karakter.
        [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }

        // Identity kullanıcısıyla eşleşme: giriş yapan üyenin hangi sahip kaydı olduğunu bulmak için.
        // Üye yalnızca kendi kaydına ve hayvanlarına ulaşabilir; adres çubuğunda id değiştirerek
        // başkasının verisini göremez (ödevdeki yetkilendirme şartı).
        // Burada "?" bilerek var: bu değer formdan gelmez, kodda biz atarız. Eğer "?" olmasaydı
        // ASP.NET formu "bu alan zorunlu" diye geçersiz sayardı.
        public string? KullaniciId { get; set; }
    }
}