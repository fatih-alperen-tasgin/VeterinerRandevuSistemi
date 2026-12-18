using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public interface IRandevuServisi
{
    Task<List<Randevu>> KullaniciyaGoreGetirAsync(string kullaniciId, bool yoneticiMi = false, bool veterinerMi = false);
    Task<List<Randevu>> KullaniciyaGoreGetirAsync(
        string kullaniciId,
        bool yoneticiMi,
        bool veterinerMi,
        string? durum,
        int? klinikId,
        int? veterinerHekimId);
    Task<Randevu?> IdIleGetirAsync(int id, string kullaniciId, bool yoneticiMi = false, bool veterinerMi = false);
    Task<List<UygunSaatBilgisi>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<ServisSonucu<Randevu>> OlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerHekimId,
        DateTime randevuTarihi,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> BekleyenRandevuDuzenleAsync(
        int randevuId,
        int evcilHayvanId,
        int hizmetId,
        int veterinerHekimId,
        DateTime randevuTarihi,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> DegisiklikTalebiOlusturAsync(
        int randevuId,
        int talepEdilenHizmetId,
        int talepEdilenVeterinerHekimId,
        DateTime talepEdilenBaslangicZamani,
        string degisiklikTalepAciklamasi,
        string kullaniciId);
    Task<ServisSonucu<Randevu>> DegisiklikTalebiniOnaylaAsync(
        int randevuId,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> DegisiklikTalebiniReddetAsync(
        int randevuId,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> DurumGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> UyeRandevuIptalEtAsync(
        int randevuId,
        string kullaniciId);
    Task<ServisSonucu<Randevu>> MuayeneNotuGuncelleAsync(
        int randevuId,
        string muayeneNotu,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu<Randevu>> DurumVeMuayeneNotuGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string? muayeneNotu,
        string kullaniciId,
        bool yoneticiMi = false);
    Task<ServisSonucu> SilAsync(int randevuId, string kullaniciId, bool yoneticiMi = false);
}
