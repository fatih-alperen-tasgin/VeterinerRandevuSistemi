using System.Security.Claims;
using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Servisler;

public interface IMcpKimlikBaglami
{
    ClaimsPrincipal? Kullanici { get; }

    bool KimlikDogrulandiMi { get; }

    string? KullaniciId { get; }

    string? Eposta { get; }

    IReadOnlyList<string> Roller { get; }

    bool AdminMi { get; }

    bool VeterinerMi { get; }

    bool UyeMi { get; }

    bool RoldeMi(string rolAdi);

    McpYanitDto<McpKullaniciOzetDto> OzetGetir();

    McpYanitDto<T>? KimlikVeyaRolHatasiGetir<T>(params string[] izinliRoller);
}
