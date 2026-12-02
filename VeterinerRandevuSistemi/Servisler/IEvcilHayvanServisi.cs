using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public interface IEvcilHayvanServisi
{
    Task<List<EvcilHayvan>> KullaniciyaGoreGetirAsync(string kullaniciId, bool yoneticiMi = false);
    Task<EvcilHayvan?> IdIleGetirAsync(int id, string kullaniciId, bool yoneticiMi = false);
    Task<ServisSonucu<EvcilHayvan>> OlusturAsync(EvcilHayvan evcilHayvan, string kullaniciId);
    Task<ServisSonucu<EvcilHayvan>> GuncelleAsync(EvcilHayvan evcilHayvan, string kullaniciId, bool yoneticiMi = false);
    Task<ServisSonucu> SilAsync(int id, string kullaniciId, bool yoneticiMi = false);
}
