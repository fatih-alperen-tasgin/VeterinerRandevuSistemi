using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Servisler;

public class KayitErisimSonucu<T>
{
    public bool BulunduMu { get; init; }

    public bool YetkiliMi { get; init; }

    public T? Veri { get; init; }

    public static KayitErisimSonucu<T> Bulunamadi()
    {
        return new KayitErisimSonucu<T>
        {
            BulunduMu = false,
            YetkiliMi = false,
            Veri = default
        };
    }

    public static KayitErisimSonucu<T> Yetkisiz()
    {
        return new KayitErisimSonucu<T>
        {
            BulunduMu = true,
            YetkiliMi = false,
            Veri = default
        };
    }

    public static KayitErisimSonucu<T> Basarili(T veri)
    {
        return new KayitErisimSonucu<T>
        {
            BulunduMu = true,
            YetkiliMi = true,
            Veri = veri
        };
    }
}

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

    Task<HizmetDto?> HizmetGetirAsync(
        int id,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<VeterinerHekimDto>> VeterinerHekimleriGetirAsync(
        SayfalamaParametreDto? sayfalama = null,
        int? klinikId = null,
        CancellationToken iptalBelirteci = default);

    Task<VeterinerHekimDto?> VeterinerHekimGetirAsync(
        int id,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<EvcilHayvanDto>> EvcilHayvanlariGetirAsync(
        SayfalamaParametreDto? sayfalama,
        string? sahipKullaniciId,
        bool tumKayitlaraYetkiliMi,
        CancellationToken iptalBelirteci = default);

    Task<KayitErisimSonucu<EvcilHayvanDto>> EvcilHayvanGetirAsync(
        int id,
        string? sahipKullaniciId,
        bool adminMi,
        CancellationToken iptalBelirteci = default);

    Task<SayfaliSonucDto<AsiKaydiDto>> AsiKayitlariniGetirAsync(
        SayfalamaParametreDto? sayfalama,
        int? evcilHayvanId,
        string? sahipKullaniciId,
        bool tumKayitlaraYetkiliMi,
        CancellationToken iptalBelirteci = default);

    Task<KayitErisimSonucu<AsiKaydiDto>> AsiKaydiGetirAsync(
        int id,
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

    Task<SayfaliSonucDto<RandevuDto>> RandevulariGetirAsync(
        SayfalamaParametreDto? sayfalama,
        RaporFiltreDto? filtre,
        string? durum,
        string? kullaniciId,
        bool tumKayitlaraYetkiliMi,
        bool veterinerMi = false,
        CancellationToken iptalBelirteci = default);

    Task<KayitErisimSonucu<RandevuDto>> RandevuGetirAsync(
        int id,
        string? kullaniciId,
        bool adminMi,
        bool veterinerMi,
        CancellationToken iptalBelirteci = default);

    Task<int?> KullaniciyaGoreHekimIdGetirAsync(
        string kullaniciId,
        CancellationToken iptalBelirteci = default);

    Task<List<KlinikRandevuYogunlukDto>> KlinikRandevuYogunluguGetirAsync(
        RaporFiltreDto? filtre = null,
        CancellationToken iptalBelirteci = default);

    Task<List<HekimPerformansDto>> HekimPerformansRaporuGetirAsync(
        RaporFiltreDto? filtre = null,
        string? kullaniciId = null,
        bool adminMi = false,
        CancellationToken iptalBelirteci = default);

    Task<List<RandevuDurumDagilimDto>> RandevuDurumDagilimiGetirAsync(
        RaporFiltreDto? filtre = null,
        string? kullaniciId = null,
        bool adminMi = false,
        bool veterinerMi = false,
        CancellationToken iptalBelirteci = default);

    Task<List<HizmetDagilimDto>> HizmetDagilimRaporuGetirAsync(
        RaporFiltreDto? filtre = null,
        CancellationToken iptalBelirteci = default);

    Task<List<AsiDurumRaporDto>> AsiDurumRaporuGetirAsync(
        int yaklasanGunSayisi = 30,
        string? sahipKullaniciId = null,
        bool tumKayitlaraYetkiliMi = false,
        string? durumFiltresi = null,
        CancellationToken iptalBelirteci = default);
}
