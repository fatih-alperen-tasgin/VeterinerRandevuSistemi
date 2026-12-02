using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public interface IHizmetServisi
{
    Task<List<Hizmet>> TumunuGetirAsync(int? klinikId = null);
    Task<Hizmet?> IdIleGetirAsync(int id);
    Task<ServisSonucu<Hizmet>> OlusturAsync(Hizmet hizmet);
    Task<ServisSonucu<Hizmet>> GuncelleAsync(Hizmet hizmet);
    Task<ServisSonucu> SilAsync(int id);
}
