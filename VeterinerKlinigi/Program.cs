using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// IDENTITY AYARLARI: Üyelik sistemi (kayıt, giriş, roller).
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    // Kayıt olan kullanıcı e-posta onayı beklemeden giriş yapabilsin
    // (e-posta gönderen bir servisimiz yok).
    options.SignIn.RequireConfirmedAccount = false;

    // Ödevdeki Admin şifresi "sau" olduğu için varsayılan şifre kurallarını gevşetiyoruz.
    // (Varsayılan: en az 6 karakter, büyük harf, rakam ve özel karakter şartı vardı.)
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
    .AddRoles<IdentityRole>() // ROL DESTEĞİ: Admin / Veteriner / Uye rollerini kullanabilmek için şart.
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();
// RandevuServisi'ni tanıt (DI): controller, API ve MCP bu sınıfı otomatik alacak.
// AddScoped: her istek (request) için bir tane oluşturulur.
builder.Services.AddScoped<VeterinerKlinigi.Services.RandevuServisi>();
// MCP araçları isteği yapan kullanıcıyı öğrenmek için HttpContext'e erişir
builder.Services.AddHttpContextAccessor();

// /mcp için özel "Basic" giriş doğrulama (e-posta:şifre ile). Çerez girişini bozmaz.
builder.Services.AddAuthentication()
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions,
        VeterinerKlinigi.Mcp.BasicKimlikDogrulama>("Basic", null);

// MCP sunucusu: HTTP üzerinden çalışır, [McpServerToolType] işaretli sınıflardaki araçları otomatik bulur
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// Hazır Identity kayıt sayfasına gelen istekleri kendi kayıt sayfamıza (/Hesap/Kayit) yönlendirir.
// Neden: hazır sayfa sadece hesap açar, bizim sayfa ayrıca Hayvan sahibi kaydı oluşturur ve Uye rolü atar.
// app.Use: her isteğin geçtiği "ara katman" (middleware); path eşleşirse yönlendirir, yoksa isteği geçirir.
app.Use(async (context, next) =>
{
    if (context.Request.Path.Equals("/Identity/Account/Register", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/Hesap/Kayit");
        return;
    }
    await next();
});
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
// MCP adresi: /mcp. RequireAuthorization: giriş yapmayan 401 alır, "Basic" şemasıyla doğrulanır.
app.MapMcp("/mcp").RequireAuthorization(
    new Microsoft.AspNetCore.Authorization.AuthorizeAttribute { AuthenticationSchemes = "Basic" });
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// TOHUM VERİ: Uygulama başlarken rolleri ve Admin hesabını oluşturur (yoksa).
// "scope" = bu işlem için geçici bir servis kapsamı açıyoruz.
using (var scope = app.Services.CreateScope())
{
    await IdentityTohumu.BaslatAsync(scope.ServiceProvider);
}

app.Run();