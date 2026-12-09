using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // AŞI KAYDI: Bir hayvana yapılan aşının kaydını tutar (kuduz, karma aşı vb.).
    // Hayvan sahibi hayvanının aşı geçmişini görür; sonraki aşı tarihi sayesinde
    // "aşı takvimi" çıkarılır (MCP sunucusundaki asi_takvimi aracı da bunu kullanacak).
    public class AsiKaydi
    {
        // Birincil anahtar: her aşı kaydının benzersiz numarası.
        public int Id { get; set; }

        // YABANCI ANAHTAR: Aşı hangi hayvana yapıldı.
        [Display(Name = "Hayvan")]
        public int HayvanId { get; set; }
        public Hayvan? Hayvan { get; set; }

        // Aşının adı (örn. "Kuduz", "Karma Aşı"). Zorunlu, en fazla 100 karakter.
        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        // Aşının yapıldığı tarih.
        [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}", ApplyFormatInEditMode = true)]
        [Display(Name = "Uygulama Tarihi")]
        public DateTime UygulamaTarihi { get; set; }

        // Bir sonraki aşının tarihi. "DateTime?" = boş olabilir (tek seferlik aşılarda tarih yoktur).
        // Aşı takvimi ve hatırlatmalar bu alana bakar.
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}", ApplyFormatInEditMode = true)]
        [Display(Name = "Sonraki Aşı Tarihi")]
        public DateTime? SonrakiAsiTarihi { get; set; }

        // Aşıyı yapan veteriner. "int?" = zorunlu değil (örn. eski kayıtlarda bilinmeyebilir).
        [Display(Name = "Veteriner")]
        public int? VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // Ek not (örn. "hafif ateş görüldü"). Zorunlu değil.
        [StringLength(300, ErrorMessage = "Not en fazla 300 karakter olabilir.")]
        [Display(Name = "Not")]
        public string? Not { get; set; }
    }
}