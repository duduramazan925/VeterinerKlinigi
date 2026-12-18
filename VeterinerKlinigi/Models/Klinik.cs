using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // KLİNİK: Veteriner kliniğinin bilgilerini tutan model sınıfı.
    // EF Core bu sınıftan veritabanında bir tablo oluşturur (Code First).
    // Sınıftaki her özellik (property), tablodaki bir sütundur.
    // İleride Veteriner ve Hizmet sınıfları bu kliniğe bağlanacak.
    public class Klinik
    {
        // Birincil anahtar (Primary Key): her klinik kaydının benzersiz numarası.
        // Adı "Id" olduğu için EF Core bunu otomatik anahtar yapar ve numarayı kendisi artırır.
        public int Id { get; set; }

        // Klinik adı. [Required] = boş bırakılamaz (hem sunucuda hem formda kontrol edilir).
        // [StringLength] = en fazla 100 karakter olabilir.
        // [Display] = formlarda ve tablolarda görünecek Türkçe etiket.
        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        // Klinik adresi. Zorunlu, en fazla 250 karakter.
        [Required(ErrorMessage = "Adres zorunludur.")]
        [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
        [Display(Name = "Adres")]
        public string Adres { get; set; } = string.Empty;

        // Telefon numarası. [Phone] = geçerli bir telefon formatı olmalı.
        [Required(ErrorMessage = "Telefon zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        // Kliniğin açılış saati. TimeOnly = sadece saat bilgisi tutar (tarih yok).
        // [DataType(Time)] = formda saat seçici olarak gösterilir.
        // Randevu ve müsaitlik ekranlarında kliniğin çalışma saatlerini göstermek için kullanılır.
        [Display(Name = "Açılış Saati")]
        [DataType(DataType.Time)]
        public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);

        // Kliniğin kapanış saati. Varsayılan 18:00.
        [Display(Name = "Kapanış Saati")]
        [DataType(DataType.Time)]
        public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);
    }
}