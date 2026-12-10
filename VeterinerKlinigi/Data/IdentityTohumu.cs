using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Data
{
    // IDENTITY TOHUMU (Seed): Uygulama her başladığında çalışır ve gerekli başlangıç verisini
    // hazırlar: 3 rolü (Admin, Veteriner, Uye) ve ödevde istenen Admin hesabını oluşturur.
    // "Tohum" = veritabanına ilk kez konan, uygulamanın çalışması için şart olan veri.
    // Zaten varsa tekrar eklemez, o yüzden her açılışta çalışması güvenlidir.
    // Program.cs bu sınıfı uygulama başlarken çağıracak.
    public static class IdentityTohumu
    {
        // Rol adları. Kodun başka yerlerinde yazım hatası olmasın diye sabit olarak tutuyoruz:
        // [Authorize(Roles = IdentityTohumu.AdminRolu)] gibi kullanacağız.
        public const string AdminRolu = "Admin";
        public const string VeterinerRolu = "Veteriner";
        public const string UyeRolu = "Uye";

        // Ödevde istenen Admin hesabı. Şifreyi kodda tutmak sadece ödev gereği; gerçek bir
        // projede şifre koda yazılmaz, gizli ayarlardan okunur.
        private const string AdminEposta = "g231210453@sakarya.edu.tr";
        private const string AdminSifre = "sau";

        // async/await: veritabanı işlemleri beklemeli olduğu için metot "asenkron" yazıldı;
        // beklerken uygulama donmaz.
        public static async Task BaslatAsync(IServiceProvider servisler)
        {
            // RoleManager rolleri, UserManager kullanıcıları yönetir. İkisi de Identity'nin hazır sınıfları.
            var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
            var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<IdentityUser>>();

            // 1) Roller yoksa oluştur.
            string[] roller = { AdminRolu, VeterinerRolu, UyeRolu };
            foreach (var rol in roller)
            {
                if (!await rolYoneticisi.RoleExistsAsync(rol))
                {
                    await rolYoneticisi.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2) Admin kullanıcısı yoksa oluştur ve Admin rolüne ata.
            var admin = await kullaniciYoneticisi.FindByEmailAsync(AdminEposta);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = AdminEposta,
                    Email = AdminEposta,
                    EmailConfirmed = true // e-posta doğrulaması beklemeden giriş yapabilsin
                };

                var sonuc = await kullaniciYoneticisi.CreateAsync(admin, AdminSifre);
                if (sonuc.Succeeded)
                {
                    await kullaniciYoneticisi.AddToRoleAsync(admin, AdminRolu);
                }
            }
        }
    }
}