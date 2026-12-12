using System.Security.Claims;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Servisler;

public class McpKimlikBaglami : IMcpKimlikBaglami
{
    private readonly IHttpContextAccessor _httpBaglamErisicisi;

    public McpKimlikBaglami(IHttpContextAccessor httpBaglamErisicisi)
    {
        _httpBaglamErisicisi = httpBaglamErisicisi
            ?? throw new ArgumentNullException(nameof(httpBaglamErisicisi));
    }

    public ClaimsPrincipal? Kullanici => _httpBaglamErisicisi.HttpContext?.User;

    public bool KimlikDogrulandiMi =>
        Kullanici?.Identity?.IsAuthenticated == true &&
        !string.IsNullOrWhiteSpace(KullaniciId);

    public string? KullaniciId
    {
        get
        {
            string? kullaniciId = Kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
            return string.IsNullOrWhiteSpace(kullaniciId) ? null : kullaniciId.Trim();
        }
    }

    public string? Eposta
    {
        get
        {
            string? eposta = Kullanici?.FindFirstValue(ClaimTypes.Email)
                ?? Kullanici?.Identity?.Name;
            return string.IsNullOrWhiteSpace(eposta) ? null : eposta.Trim();
        }
    }

    public IReadOnlyList<string> Roller
    {
        get
        {
            ClaimsPrincipal? kullanici = Kullanici;
            if (kullanici == null)
            {
                return Array.Empty<string>();
            }

            List<string> roller = kullanici
                .FindAll(ClaimTypes.Role)
                .Select(talep => talep.Value?.Trim())
                .Where(deger => !string.IsNullOrWhiteSpace(deger))
                .Select(deger => deger!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return roller.Count == 0 ? Array.Empty<string>() : roller;
        }
    }

    public bool AdminMi => RoldeMi(VeriBaslatici.RolAdmin);

    public bool VeterinerMi => RoldeMi(VeriBaslatici.RolVeteriner);

    public bool UyeMi => RoldeMi(VeriBaslatici.RolUye);

    public bool RoldeMi(string rolAdi)
    {
        if (!KimlikDogrulandiMi || string.IsNullOrWhiteSpace(rolAdi))
        {
            return false;
        }

        string temizRolAdi = rolAdi.Trim();
        return Roller.Contains(temizRolAdi, StringComparer.OrdinalIgnoreCase)
            || Kullanici?.IsInRole(temizRolAdi) == true;
    }

    public McpYanitDto<McpKullaniciOzetDto> OzetGetir()
    {
        if (!KimlikDogrulandiMi)
        {
            return McpYanitDto<McpKullaniciOzetDto>.Hata(
                McpHataKodu.KimlikEksik,
                "MCP istegi icin gecerli bir kullanici oturumu gereklidir.");
        }

        McpKullaniciOzetDto ozet = new McpKullaniciOzetDto
        {
            KullaniciId = KullaniciId ?? string.Empty,
            Eposta = Eposta ?? string.Empty,
            Roller = Roller
        };

        return McpYanitDto<McpKullaniciOzetDto>.Basari(ozet, "Aktif kullanici bilgileri getirildi.");
    }

    public McpYanitDto<T>? KimlikVeyaRolHatasiGetir<T>(params string[] izinliRoller)
    {
        if (!KimlikDogrulandiMi)
        {
            return McpYanitDto<T>.Hata(
                McpHataKodu.KimlikEksik,
                "MCP istegi icin gecerli bir kullanici oturumu gereklidir.");
        }

        if (izinliRoller == null || izinliRoller.Length == 0)
        {
            return null;
        }

        bool yetkiliMi = izinliRoller
            .Where(rol => !string.IsNullOrWhiteSpace(rol))
            .Select(rol => rol.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Any(RoldeMi);

        if (!yetkiliMi)
        {
            return McpYanitDto<T>.Hata(
                McpHataKodu.YetkisizErisim,
                "Bu MCP araci icin gerekli rol yetkiniz bulunmamaktadir.");
        }

        return null;
    }
}
