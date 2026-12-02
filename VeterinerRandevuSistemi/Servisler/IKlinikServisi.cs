using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public interface IKlinikServisi
{
    Task<List<Klinik>> TumunuGetirAsync();
    Task<Klinik?> IdIleGetirAsync(int id);
    Task<ServisSonucu<Klinik>> OlusturAsync(Klinik klinik);
    Task<ServisSonucu<Klinik>> GuncelleAsync(Klinik klinik);
    Task<ServisSonucu> SilAsync(int id);
}
