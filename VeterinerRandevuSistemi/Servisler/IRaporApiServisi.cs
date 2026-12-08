using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Servisler;

public interface IRaporApiServisi
{
    Task<SayfaliSonucDto<KlinikDto>> KlinikleriGetirAsync(
        SayfalamaParametreDto? sayfalama = null,
        string? arama = null,
        CancellationToken iptalBelirteci = default);

    Task<KlinikDto?> KlinikGetirAsync(
        int id,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<HizmetDto>> HizmetleriGetirAsync(
        SayfalamaParametreDto? sayfalama = null,
        string? arama = null,
        int? klinikId = null,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<VeterinerHekimDto>> VeterinerHekimleriGetirAsync(
        SayfalamaParametreDto? sayfalama = null,
        int? klinikId = null,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<EvcilHayvanDto>> EvcilHayvanlariGetirAsync(
        SayfalamaParametreDto? sayfalama,
        string? sahipKullaniciId,
        bool tumKayitlaraYetkiliMi,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<AsiKaydiDto>> AsiKayitlariniGetirAsync(
        SayfalamaParametreDto? sayfalama,
        int? evcilHayvanId,
        string? sahipKullaniciId,
        bool tumKayitlaraYetkiliMi,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<RandevuDto>> RandevulariGetirAsync(
        SayfalamaParametreDto? sayfalama,
        RaporFiltreDto? filtre,
        string? kullaniciId,
        bool tumKayitlaraYetkiliMi,
        bool veterinerMi = false,
        CancellationToken iptalBelirteci = default);

    Task<List<KlinikRandevuYogunlukDto>> KlinikRandevuYogunluguGetirAsync(
        RaporFiltreDto? filtre = null,
        CancellationToken iptalBelirteci = default);

    Task<List<HekimPerformansDto>> HekimPerformansRaporuGetirAsync(
        RaporFiltreDto? filtre = null,
        CancellationToken iptalBelirteci = default);

    Task<List<HizmetDagilimDto>> HizmetDagilimRaporuGetirAsync(
        RaporFiltreDto? filtre = null,
        CancellationToken iptalBelirteci = default);

    Task<List<AsiDurumRaporDto>> AsiDurumRaporuGetirAsync(
        int yaklasanGunSayisi = 30,
        string? sahipKullaniciId = null,
        bool tumKayitlaraYetkiliMi = false,
        CancellationToken iptalBelirteci = default);
}
