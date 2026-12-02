using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public interface IRandevuServisi
{
    Task<List<Randevu>> KullaniciyaGoreGetirAsync(string kullaniciId, bool yoneticiMi = false, bool veterinerMi = false);
    Task<Randevu?> IdIleGetirAsync(int id, string kullaniciId, bool yoneticiMi = false, bool veterinerMi = false);
    Task<List<UygunSaatBilgisi>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<ServisSonucu<Randevu>> OlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerHekimId,
        DateTime randevuTarihi,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> DurumGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> MuayeneNotuGuncelleAsync(
        int randevuId,
        string muayeneNotu,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu> SilAsync(int randevuId, string kullaniciId, bool yoneticiMi = false);
}
