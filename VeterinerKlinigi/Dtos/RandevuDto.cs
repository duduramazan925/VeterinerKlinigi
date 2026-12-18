using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Dtos
{
    // DTO (Data Transfer Object): API'nin dışarıya verdiği/dışarıdan aldığı veri şekli.
    // Veritabanı sınıfı (Randevu) yerine bunu kullanırız; böylece sadece
    // göstermek istediğimiz alanlar çıkar (iç ilişkiler, KullaniciId gibi şeyler sızmaz).

    // GET isteklerinde dönen randevu bilgisi
    public class RandevuDto
    {
        public int Id { get; set; }
        public int HayvanId { get; set; }
        public string HayvanAdi { get; set; } = "";
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = "";
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = "";
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public string Durum { get; set; } = "";
        public string? Sikayet { get; set; }
        public string? VeterinerNotu { get; set; }
    }

    // POST /api/randevular ile randevu oluştururken gönderilen veri
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hayvan seçin.")]
        public int HayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçin.")]
        public int VeterinerId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçin.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
        public DateTime BaslangicZamani { get; set; }

        [StringLength(500, ErrorMessage = "Şikayet en fazla 500 karakter olabilir.")]
        public string? Sikayet { get; set; }
    }

    // PUT /api/randevular/{id}/durum ile durum değiştirirken gönderilen veri
    public class RandevuDurumDto
    {
        [Required(ErrorMessage = "Durum zorunludur.")]
        public RandevuDurumu Durum { get; set; }

        [StringLength(1000, ErrorMessage = "Not en fazla 1000 karakter olabilir.")]
        public string? VeterinerNotu { get; set; }
    }

    // GET /api/hayvanlar/{id}/asi-takvimi sonucu
    public class AsiTakvimiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = "";
        public DateTime UygulamaTarihi { get; set; }
        public DateTime? SonrakiAsiTarihi { get; set; }
    }
}