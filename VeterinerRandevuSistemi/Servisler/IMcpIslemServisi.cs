using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Servisler;

public interface IMcpIslemServisi
{
    Task<McpYanitDto<RandevuDto>> RandevuOlusturAsync(
        int evcilHayvanId,
        int klinikId,
        int hizmetId,
        int veterinerHekimId,
        string randevuTarihi,
        string? notlar = null,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<RandevuDto>> RandevuGuncelleAsync(
        int randevuId,
        int? klinikId = null,
        int? hizmetId = null,
        int? veterinerHekimId = null,
        string? yeniTarih = null,
        string? notlar = null,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<bool>> RandevuSilAsync(
        int randevuId,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<RandevuDto>> RandevuDurumVeNotGuncelleAsync(
        int randevuId,
        string yeniDurum,
        string? muayeneNotu = null,
        CancellationToken iptalBelirteci = default);
}
