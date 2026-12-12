using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Servisler;

public interface IMcpSorguServisi
{
    McpYanitDto<McpKullaniciOzetDto> OturumBilgisiGetir();

    Task<McpYanitDto<SayfaliSonucDto<KlinikDto>>> KlinikleriListeleAsync(
        int sayfa = 1,
        int sayfaBoyutu = 20,
        string? arama = null,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<SayfaliSonucDto<HizmetDto>>> HizmetleriListeleAsync(
        int sayfa = 1,
        int sayfaBoyutu = 20,
        string? arama = null,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<SayfaliSonucDto<VeterinerHekimDto>>> HekimleriListeleAsync(
        int? klinikId = null,
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<SayfaliSonucDto<EvcilHayvanDto>>> EvcilHayvanlariListeleAsync(
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<EvcilHayvanDto>> EvcilHayvanGetirAsync(
        int evcilHayvanId,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<SayfaliSonucDto<AsiKaydiDto>>> AsiKayitlariniListeleAsync(
        int? evcilHayvanId = null,
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<SayfaliSonucDto<RandevuDto>>> RandevulariListeleAsync(
        string? durum = null,
        string? baslangicTarihi = null,
        string? bitisTarihi = null,
        int sayfa = 1,
        int sayfaBoyutu = 20,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<RandevuDto>> RandevuGetirAsync(
        int randevuId,
        CancellationToken iptalBelirteci = default);

    Task<McpYanitDto<RaporOzetiDto>> RaporOzetiGetirAsync(
        string? baslangicTarihi = null,
        string? bitisTarihi = null,
        CancellationToken iptalBelirteci = default);
}
