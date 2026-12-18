using System.Security.Claims;

namespace VeterinerRandevuSistemi.Servisler;

public interface IKullaniciGorunenAdServisi
{
    Task<string> GorunenAdGetirAsync(ClaimsPrincipal? kullanici);
}
