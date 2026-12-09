using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // VETERİNER MÜSAİTLİK: Bir veterinerin hangi gün, hangi saat aralığında çalıştığını tutar.
    // Örnek: "Dr. Ayşe, Pazartesi 09:00 - 17:00". Bir veterinerin birden fazla kaydı olabilir
    // (her gün için ayrı satır). Randevu formunda ve MCP'deki uygun_saatler aracında,
    // boş randevu saatlerini hesaplarken bu kayıtlar kullanılacak.
    //
    // IValidatableObject: [Required] gibi etiketlerin yetmediği, birden fazla alanı birlikte
    // ilgilendiren kuralları (burada: bitiş saati başlangıçtan sonra olmalı) kendimiz yazmamızı sağlar.
    public class VeterinerMusaitlik : IValidatableObject
    {
        // Birincil anahtar: her müsaitlik kaydının benzersiz numarası.
        public int Id { get; set; }

        // YABANCI ANAHTAR: Bu müsaitlik hangi veterinere ait.
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // Haftanın günü. DayOfWeek hazır bir enum: Sunday=0, Monday=1 ... Saturday=6.
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        // Çalışmaya başlama saati. TimeOnly = sadece saat (tarih yok).
        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; }

        // Çalışmayı bitirme saati.
        [Required(ErrorMessage = "Bitiş saati zorunludur.")]
        [DataType(DataType.Time)]
        [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; }

        // Model doğrulanırken ASP.NET bu metodu otomatik çağırır.
        // Bitiş saati başlangıçtan önce ya da eşit girilirse hata mesajı döner;
        // ModelState.IsValid false olur ve form kaydedilmez.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BitisSaati <= BaslangicSaati)
            {
                yield return new ValidationResult(
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                    new[] { nameof(BitisSaati) });
            }
        }
    }
}