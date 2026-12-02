using VeterinerRandevuSistemi.Models;

namespace VeterinerRandevuSistemi.Servisler;

public interface IVeterinerHekimServisi
{
    Task<List<VeterinerHekim>> TumunuGetirAsync(int? klinikId = null, string? uzmanlikFiltresi = null);
    Task<VeterinerHekim?> IdIleGetirAsync(int id);
    Task<VeterinerHekim?> KullaniciIdIleGetirAsync(string kullaniciId);
    Task<ServisSonucu<VeterinerHekim>> OlusturAsync(VeterinerHekim hekim);
    Task<ServisSonucu<VeterinerHekim>> GuncelleAsync(VeterinerHekim hekim);
    Task<ServisSonucu> SilAsync(int id);
}
