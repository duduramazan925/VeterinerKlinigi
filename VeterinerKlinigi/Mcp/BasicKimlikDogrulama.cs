using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace VeterinerKlinigi.Mcp
{
    // MCP uç noktasını (/mcp) korur: istemci "Authorization: Basic base64(eposta:sifre)" başlığı göndermeli.
    // Bilgiler mevcut Identity hesaplarıyla kontrol edilir; rol bilgisi de (Admin/Veteriner/Uye) buradan gelir.
    // Çerez (cookie) giriş sistemini etkilemez; sadece bu özel "Basic" şeması /mcp için kullanılır.
    public class BasicKimlikDogrulama : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public BasicKimlikDogrulama(IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger, UrlEncoder encoder,
            UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // Her istekte çalışır: başlığı okur, e-posta/şifreyi doğrular, kullanıcıyı (rolleriyle) tanır
        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            // Başlık yoksa "kimse giriş yapmadı" demek (sonra 401 döner)
            if (!Request.Headers.TryGetValue("Authorization", out var baslik))
                return AuthenticateResult.NoResult();
            if (!AuthenticationHeaderValue.TryParse(baslik, out var deger) ||
                deger.Scheme != "Basic" || string.IsNullOrEmpty(deger.Parameter))
                return AuthenticateResult.NoResult();

            string eposta, sifre;
            try
            {
                // "eposta:sifre" metni base64 olarak gelir, geri çözülür
                var cozulmus = Encoding.UTF8.GetString(Convert.FromBase64String(deger.Parameter));
                var ayrac = cozulmus.IndexOf(':');
                if (ayrac < 0) return AuthenticateResult.Fail("Geçersiz başlık.");
                eposta = cozulmus[..ayrac];
                sifre = cozulmus[(ayrac + 1)..];
            }
            catch (FormatException)
            {
                return AuthenticateResult.Fail("Geçersiz başlık.");
            }

            var kullanici = await _userManager.FindByEmailAsync(eposta);
            if (kullanici == null || !await _userManager.CheckPasswordAsync(kullanici, sifre))
                return AuthenticateResult.Fail("E-posta veya şifre hatalı.");

            // Kullanıcının kimlik bilgisi + rolleri (Claim'ler) hazırlanır
            var principal = await _signInManager.CreateUserPrincipalAsync(kullanici);
            return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
        }

        // Giriş yoksa: 401 Unauthorized + "Basic ile giriş yapın" bilgisi döner (sayfaya yönlendirmez)
        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.WWWAuthenticate = "Basic realm=\"VeterinerKlinigi MCP\"";
            return Task.CompletedTask;
        }
    }
}