using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public interface IAsiKaydiServisi
{
    Task<List<AsiKaydi>> HayvanaGoreGetirAsync(int evcilHayvanId, string kullaniciId, bool yoneticiVeyaVeterinerMi = false);
    Task<List<AsiKaydi>> HayvanAdiIleTakvimGetirAsync(string hayvanAdi, string kullaniciId, bool yoneticiVeyaVeterinerMi = false);
    Task<AsiKaydi?> IdIleGetirAsync(int id, string kullaniciId, bool yoneticiVeyaVeterinerMi = false);
    Task<ServisSonucu<AsiKaydi>> OlusturAsync(AsiKaydi asiKaydi, string kullaniciId, bool yoneticiVeyaVeterinerMi = false);
    Task<ServisSonucu<AsiKaydi>> GuncelleAsync(AsiKaydi asiKaydi, string kullaniciId, bool yoneticiVeyaVeterinerMi = false);
    Task<ServisSonucu> SilAsync(int id, string kullaniciId, bool yoneticiVeyaVeterinerMi = false);
}
