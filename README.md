# VeterinerKlinigi

Web Programlama dersi dönem projesi: **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** (ASP.NET Core MVC, .NET 10)

- **Öğrenci No:** G231210453
- **Ad Soyad:** Ramazan Dudu
- **Ders Grubu:** 2. Öğretim A Grubu
- **GitHub:** https://github.com/duduramazan925/VeterinerKlinigi

## Proje Özeti

Klinik, hizmet, veteriner, hayvan sahibi, hayvan, aşı kaydı ve randevu yönetimi yapan bir web uygulamasıdır. Aynı iş mantığı (`RandevuServisi`) üç yerden kullanılır: MVC arayüzü, REST API ve MCP sunucusu.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First + Migrations), SQL Server LocalDB
- ASP.NET Core Identity (3 rol: Admin, Veteriner, Üye)
- Bootstrap 5, jQuery Validation (istemci tarafı doğrulama)
- REST API (DTO + LINQ filtreleri)
- MCP sunucusu (ModelContextProtocol.AspNetCore)

## Kurulum

1. Repoyu klonlayın ve `VeterinerKlinigi.sln` dosyasını Visual Studio'da açın.
2. LocalDB bağlantı dizesi `appsettings.json` içindedir (şifre içermez).
3. Paket Yöneticisi Konsolu'nda `Update-Database` çalıştırın.
4. Projeyi çalıştırın (`https://localhost:7090`). Roller ve Admin hesabı açılışta otomatik oluşur.

**Admin hesabı:** `g231210453@sakarya.edu.tr` / `sau`

## Roller ve Yetkilendirme

| Rol | Yapabilecekleri |
|---|---|
| Admin | Tüm kayıtlar üzerinde CRUD, Admin paneli, randevu onay/silme |
| Veteriner | Kendi randevularını görür; onaylar/reddeder/tamamlar, muayene notu yazar |
| Üye | Kendi hayvanlarını ve randevularını yönetir, randevu oluşturur/iptal eder |

Satır düzeyinde yetki: her rol yalnızca kendi verisini sorgular. Başkasının kaydına id değiştirerek erişilmeye çalışılırsa **404** döner.

### Yetkilendirme kanıtı (id ile kurcalamaya karşı koruma)

Üye `mehmet@mail.com` giriş yapmış durumda. Kendi randevu listesi boş (Pamuk adlı hayvan başka bir üyeye ait):

![Mehmet'in randevu listesi](docs/mehmet-randevu-listesi-bos.png)

Mehmet adres çubuğuna başkasının randevusunun id'sini (`/Randevular/Details/1`) yazınca sunucu **404** döner, kayıt varmış gibi 403 vermez:

![Başkasının randevusuna erişim: 404](docs/mehmet-randevu-404.png)

## Kayıt ve Randevu Akışı

Hayvan sahibi, kayıt sayfasından üye olur (ad soyad, telefon, adres, e-posta, şifre). Kayıt olan kullanıcı otomatik olarak "Üye" rolünü alır ve bir hayvan sahibi kaydı oluşturulur:

![Kayıt sayfası](docs/kayit-sayfasi.png)

Üye; hayvanını, veterineri, hizmeti ve tarihi seçer. Saat listesi, veterinerin o günkü müsaitliği, hizmet süresi ve mevcut randevulara göre sunucudan dolar. Uygun saat yoksa kullanıcı uyarılır. Randevu "Bekliyor" durumunda oluşur ve Admin veya ilgili veteriner onaylar ya da reddeder:

![Randevu alma formu](docs/randevu-alma-formu.png)

## Admin Paneli

Admin girişinde sayaçlar (klinik, hizmet, veteriner, hayvan sahibi, hayvan, bugünkü randevu) ve onay bekleyen randevular listelenir. "İncele / Onayla" bağlantısıyla randevu detayına gidilir.

![Admin paneli](docs/admin-paneli.png)

## Veri Modeli (ER Diyagramı)

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : calistirir
    Veteriner ||--o{ VeterinerMusaitlik : "musaitlik"
    HayvanSahibi ||--o{ Hayvan : sahiptir
    Hayvan ||--o{ AsiKaydi : "asi"
    Hayvan ||--o{ Randevu : alir
    Veteriner ||--o{ Randevu : yapar
    Hizmet ||--o{ Randevu : icerir
```

## Randevu Kuralları

- Bitiş zamanı = başlangıç + hizmet süresi (dakika).
- Veteriner o gün/saatte müsait olmalı ve geçmişe randevu verilemez.
- Aynı veterinerin onaylı/bekleyen randevusuyla çakışma kontrol edilir.
- Durumlar: Bekliyor → Onaylandı / Reddedildi → Tamamlandı; iptal edilebilir.

## REST API

Tüm uç noktalar kimlik doğrulama ister. Hata durumları: 400 (geçersiz veri), 401 (giriş yok), 404 (kayıt yok ya da yetkisiz).

| Yöntem | Adres | Rol | Açıklama |
|---|---|---|---|
| GET | `/api/randevular?durum=&veterinerId=&hayvanId=&baslangic=&bitis=` | Hepsi | Filtreli liste (200) |
| GET | `/api/randevular/{id}` | Hepsi | Tek randevu (200 / 404) |
| POST | `/api/randevular` | Admin, Üye | Randevu oluşturur (201 / 400 / 404) |
| PUT | `/api/randevular/{id}/durum` | Admin, Veteriner | Durum günceller (200 / 400 / 404) |
| DELETE | `/api/randevular/{id}` | Admin | Siler (204 / 404) |
| GET | `/api/veterinerler?uzmanlik=&klinikId=` | Hepsi | Veteriner listesi |
| GET | `/api/veterinerler/{id}/uygun-saatler?hizmetId=&tarih=` | Hepsi | Boş saatler |
| GET | `/api/hayvanlar/{id}/asi-takvimi` | Hepsi | Aşı takvimi (Üye yalnızca kendi hayvanı) |

**Örnek istek / yanıt:** `GET /api/veterinerler?uzmanlik=dahiliye`

```json
[
  {
    "id": 1,
    "adSoyad": "Ahmet Yılmaz",
    "uzmanlik": "Dahiliye",
    "klinikAdi": "Veteriner Kliniği"
  }
]
```

**Olmayan kayıt:** `GET /api/randevular/999` → `404 Not Found`

## MCP Sunucusu

Adres: `https://localhost:7090/mcp` (Streamable HTTP, yalnızca POST). Kimlik doğrulama: HTTP Basic ile mevcut Identity hesabı (e-posta:şifre). Girişsiz istek **401** döner. Araçlar REST ve MVC ile aynı `RandevuServisi`'ni kullanır.

| Araç | Açıklama | Veri yazar |
|---|---|---|
| `veterinerleri_listele` | Veteriner ve hizmet listesi (id, süre, fiyat) | Hayır |
| `hayvanlarim` | Giriş yapan kullanıcının hayvanları | Hayır |
| `uygun_saatler` | Veteriner/hizmet/tarih için boş saatler | Hayır |
| `asi_takvimi` | Bir hayvanın aşı takvimi | Hayır |
| `randevu_olustur` | Yeni randevu oluşturur (Admin/Üye) | **Evet** |

### MCP istemci ekran görüntüleri (MCP Inspector)

Araç listesi:

![MCP araç listesi](docs/mcp-arac-listesi.png)

`veterinerleri_listele`:

![veterinerleri_listele](docs/mcp-veterinerleri-listele.png)

`uygun_saatler`:

![uygun_saatler](docs/mcp-uygun-saatler.png)

`asi_takvimi` (Pamuk'un bir sonraki aşısı):

![asi_takvimi](docs/mcp-asi-takvimi.png)

`randevu_olustur` (veri yazan araç):

![randevu_olustur](docs/mcp-randevu-olustur.png)
