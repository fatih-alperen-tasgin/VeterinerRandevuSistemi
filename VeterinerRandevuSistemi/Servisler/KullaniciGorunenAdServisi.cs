using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public class KullaniciGorunenAdServisi : IKullaniciGorunenAdServisi
{
    private const string OnbellekAnahtari = "VrsGorunenAd";

    private readonly UserManager<UygulamaKullanicisi> _kullaniciYoneticisi;
    private readonly IVeterinerHekimServisi _hekimServisi;
    private readonly IHttpContextAccessor _httpBaglamErisicisi;

    public KullaniciGorunenAdServisi(
        UserManager<UygulamaKullanicisi> kullaniciYoneticisi,
        IVeterinerHekimServisi hekimServisi,
        IHttpContextAccessor httpBaglamErisicisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi ?? throw new ArgumentNullException(nameof(kullaniciYoneticisi));
        _hekimServisi = hekimServisi ?? throw new ArgumentNullException(nameof(hekimServisi));
        _httpBaglamErisicisi = httpBaglamErisicisi ?? throw new ArgumentNullException(nameof(httpBaglamErisicisi));
    }

    public async Task<string> GorunenAdGetirAsync(ClaimsPrincipal? kullanici)
    {
        if (kullanici?.Identity?.IsAuthenticated != true)
        {
            return "Kullanıcı";
        }

        HttpContext? httpBaglam = _httpBaglamErisicisi.HttpContext;
        if (httpBaglam != null &&
            httpBaglam.Items.TryGetValue(OnbellekAnahtari, out object? onbellekDegeri) &&
            onbellekDegeri is string hazirAd &&
            !string.IsNullOrWhiteSpace(hazirAd))
        {
            return hazirAd;
        }

        string? kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        bool veterinerMi = kullanici.IsInRole(VeriBaslatici.RolVeteriner);
        bool yoneticiMi = kullanici.IsInRole(VeriBaslatici.RolAdmin);
        bool uyeMi = kullanici.IsInRole(VeriBaslatici.RolUye);

        string gorunenAd = string.Empty;
        UygulamaKullanicisi? kayit = null;

        // Veteriner oturumunda hekim profilindeki AdSoyad onceliklendirilir.
        if (veterinerMi && !string.IsNullOrWhiteSpace(kullaniciId))
        {
            VeterinerHekim? hekim = await _hekimServisi.KullaniciIdIleGetirAsync(kullaniciId);
            if (!string.IsNullOrWhiteSpace(hekim?.AdSoyad))
            {
                gorunenAd = hekim.AdSoyad.Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(gorunenAd) && !string.IsNullOrWhiteSpace(kullaniciId))
        {
            kayit = await _kullaniciYoneticisi.FindByIdAsync(kullaniciId);
            if (!string.IsNullOrWhiteSpace(kayit?.AdSoyad))
            {
                gorunenAd = kayit.AdSoyad.Trim();
            }
        }

        // AdSoyad bos eski hesaplarda rol adi tekrarina dusmemek icin e-posta on eki okunabilir ada cevrilir.
        if (string.IsNullOrWhiteSpace(gorunenAd))
        {
            string? yedekEposta = !string.IsNullOrWhiteSpace(kayit?.Email)
                ? kayit.Email
                : !string.IsNullOrWhiteSpace(kayit?.UserName)
                    ? kayit.UserName
                    : !string.IsNullOrWhiteSpace(kullanici.FindFirstValue(ClaimTypes.Email))
                        ? kullanici.FindFirstValue(ClaimTypes.Email)
                        : kullanici.Identity?.Name;

            gorunenAd = EpostadanGorunenAdUret(yedekEposta);
        }

        if (string.IsNullOrWhiteSpace(gorunenAd))
        {
            gorunenAd = yoneticiMi
                ? "Yönetici"
                : veterinerMi
                    ? "Veteriner Hekim"
                    : uyeMi
                        ? "Üye"
                        : "Kullanıcı";
        }

        if (httpBaglam != null)
        {
            httpBaglam.Items[OnbellekAnahtari] = gorunenAd;
        }

        return gorunenAd;
    }

    private static string EpostadanGorunenAdUret(string? eposta)
    {
        if (string.IsNullOrWhiteSpace(eposta))
        {
            return string.Empty;
        }

        string temiz = eposta.Trim();
        int atIndeksi = temiz.IndexOf('@');
        if (atIndeksi == 0)
        {
            return string.Empty;
        }

        string yerelBolum = atIndeksi > 0 ? temiz[..atIndeksi] : temiz;
        yerelBolum = yerelBolum.Replace('.', ' ').Replace('_', ' ').Replace('-', ' ');

        string[] parcalar = yerelBolum.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length == 0)
        {
            return string.Empty;
        }

        CultureInfo turkceKultur = CultureInfo.GetCultureInfo("tr-TR");
        for (int i = 0; i < parcalar.Length; i++)
        {
            string parca = parcalar[i].ToLower(turkceKultur);
            string ilkHarf = parca[..1].ToUpper(turkceKultur);
            parcalar[i] = parca.Length > 1 ? ilkHarf + parca[1..] : ilkHarf;
        }

        string sonuc = string.Join(' ', parcalar).Trim();
        return sonuc.Length > 80 ? sonuc[..80].TrimEnd() : sonuc;
    }
}
