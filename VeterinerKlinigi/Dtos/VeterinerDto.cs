namespace VeterinerKlinigi.Dtos
{
    // GET /api/veterinerler sonucu: veterinerin dışarıya gösterilen bilgisi
    // (KullaniciId, telefon gibi iç bilgiler bilerek yok)
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = "";
        public string Uzmanlik { get; set; } = "";
        public string KlinikAdi { get; set; } = "";
    }

    // GET /api/veterinerler/{id}/uygun-saatler sonucu: o gün boş olan başlangıç saatleri
    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public string Tarih { get; set; } = "";
        public List<string> Saatler { get; set; } = new();
    }
}