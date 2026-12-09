using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    // APPLICATION DB CONTEXT: Uygulamanın veritabanıyla konuşan ana sınıfı.
    // IdentityDbContext'ten türediği için üyelik tabloları (kullanıcılar, roller) hazır gelir.
    // Biz buraya kendi tablolarımızı (DbSet) ekliyoruz. Migration komutu bu sınıfa bakarak
    // veritabanı tablolarını oluşturur (Code First).
    // Denetleyiciler ve servisler veriye bu sınıf üzerinden ulaşır.
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        // Her DbSet = veritabanında bir tablo. Adı tablonun adı olur.
        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri { get; set; }
        public DbSet<HayvanSahibi> HayvanSahipleri { get; set; }
        public DbSet<Hayvan> Hayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }

        // Tablo ilişkilerinin ayrıntılı kuralları burada yazılır.
        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarının kendi ayarlarının çalışması için önce üst sınıfı çağırmak şart.
            base.OnModelCreating(builder);

            // Randevu; Hayvan, Veteriner ve Hizmet tablolarına bağlı. Varsayılan "cascade delete"
            // (üst kayıt silinince bağlı kayıtlar da silinir) kalsaydı hem SQL Server "birden fazla
            // silme yolu" hatası verirdi hem de bir veteriner silindiğinde geçmiş randevular yok olurdu.
            // Restrict = bağlı randevusu olan kayıt silinemez, önce randevular ele alınmalı.
            builder.Entity<Randevu>()
                .HasOne(r => r.Hayvan).WithMany().HasForeignKey(r => r.HayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner).WithMany().HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet).WithMany().HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}